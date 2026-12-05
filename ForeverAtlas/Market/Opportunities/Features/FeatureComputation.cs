using ForeverAtlas.Market.Opportunities.Demand;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Opportunities.Features;

internal sealed record CalculatedFeature(MarketFeatureSnapshot Snapshot, DateTimeOffset RegimeAt);

internal static class FeatureComputation
{
    internal static CalculatedFeature? Calculate(WorkspaceId workspace, MarketKey market, MarketItemId item,
        IReadOnlyList<OrderBookObservation> observations, DateTimeOffset asOf, FeatureParameters parameters, IEnumerable<DemandWindow>? windows = null)
    {
        var isFixture = market == FixtureMarketProvider.HordeMarketKey || market == FixtureMarketProvider.AllianceMarketKey;
        var bookSeries = Series(observations, market, item, asOf, isFixture);
        if (bookSeries.Length == 0) return null;

        var current = bookSeries[^1];
        var expired = current.Observation.Evidence.ValidUntil <= asOf;
        var regime = expired ? new ResetAssessment(MarketRegime.SourceOutage, "ObservationExpired") : Assess(bookSeries, parameters);
        var baseline = regime.Episode?.Baseline ?? ReferencePrice.Calculate(bookSeries, current, parameters);
        (long? Ask, decimal? Discount) prices = expired ? default : CurrentPrices(current, baseline);
        var refill = EstimateRefill(bookSeries, regime, baseline, parameters);

        var lineage = new FeatureLineage(Array.AsReadOnly(new[] { current.Observation.Evidence.Source }),
            Array.AsReadOnly(bookSeries.Select(book => book.Observation.Evidence.SnapshotId).Distinct(StringComparer.Ordinal).ToArray()),
            bookSeries[0].At, current.At);
        var snapshot = new MarketFeatureSnapshot(workspace, market, item, asOf, baseline.UnitCopper, baseline.Observations, baseline.DistinctDays,
            baseline.WarmingUp, regime.Regime, prices.Ask, prices.Discount, refill, regime.Reason, lineage)
        {
            DemandWindows = DemandEvidence(windows, bookSeries, asOf, isFixture)
        };
        return new(snapshot, expired ? current.Observation.Evidence.ValidUntil : regime.Episode?.StartedAt ?? current.At);
    }

    static IReadOnlyList<DemandWindow> DemandEvidence(IEnumerable<DemandWindow>? windows, FeatureBook[] series, DateTimeOffset asOf, bool isFixture) =>
        isFixture || windows is null || series[^1].Observation.Evidence.ValidUntil <= asOf ? [] : AnnouncementMovement.Attach(windows, series, asOf);

    static (long? Ask, decimal? Discount) CurrentPrices(FeatureBook current, ReferenceBaseline baseline)
    {
        var ask = current.Ask;
        // Do not compare a summary median baseline to a summary minimum.
        var comparableAsk = current.Summary.Median is { } median ? median : ask;
        var discount = comparableAsk is { } lowest && baseline.UnitCopper is { } reference ? (reference - lowest) / reference * 100 : (decimal?)null;
        // The normalized lot price may not be an integer copper amount. Do not publish a rounded executable ask.
        long? wholeAsk = ask is { } value && value == decimal.Truncate(value) ? (long)value : null;
        return (wholeAsk, discount);
    }

    static decimal? EstimateRefill(FeatureBook[] series, ResetAssessment regime, ReferenceBaseline baseline, FeatureParameters parameters)
    {
        var current = series[^1];
        if (regime.Regime == MarketRegime.SourceOutage || !current.CanMeasureCompetition || baseline.UnitCopper is not { } copper)
            return null;
        var window = series.Where(book => book.At >= current.At.AddDays(-parameters.BaselineDays)).ToArray();
        return RefillModelV1.Estimate(window, parameters.Band(copper), parameters);
    }

    static FeatureBook[] Series(IReadOnlyList<OrderBookObservation> observations, MarketKey market, MarketItemId item,
        DateTimeOffset asOf, bool isFixture)
    {
        var ordered = observations.Where(book => book.Market == market && book.Item == item &&
                book.Evidence.ObservedAt <= asOf && book.Evidence.RetrievedAt <= asOf && CanDerive(book.Evidence.Source, isFixture))
            .OrderByDescending(book => book.Evidence.ObservedAt).ThenByDescending(book => book.Evidence.RetrievedAt)
            .ThenBy(book => book.Evidence.SnapshotId, StringComparer.Ordinal).ToArray();
        if (ordered.Length == 0) return [];

        // An interleaved source is not another scan of the same series. Do not bridge a build transition.
        var latest = ordered[0].Evidence;
        return ordered.Where(book => book.Evidence.Source == latest.Source).TakeWhile(book => book.Evidence.GameBuild == latest.GameBuild)
            .DistinctBy(book => book.Evidence.SnapshotId).DistinctBy(book => book.Evidence.ObservedAt)
            .Reverse().Select(book => new FeatureBook(book)).ToArray();
    }

    static bool CanDerive(ProviderId source, bool isFixture) =>
        SourceRights.CanPersist(source, SourceCapabilities.DerivedPersistence) &&
        (isFixture ? source.Value == FixtureMarketProvider.Id : source.Value is not (FixtureMarketProvider.Id or "market-reset-fixture"));

    static ResetAssessment Assess(FeatureBook[] books, FeatureParameters parameters)
    {
        if (books[^1].IsSummary) return new(MarketRegime.Unknown, "DepthUnavailable");
        var windowStart = books[^1].At.AddDays(-parameters.BaselineDays);
        var regime = new ResetAssessment(MarketRegime.Unknown, "InsufficientEvidence");
        for (var index = 1; index < books.Length; index++)
        {
            var current = books[index];
            if (current.At < windowStart) continue;
            regime = ResetDetector.Compare(books[index - 1], current,
                () => ReferencePrice.Calculate(books, current, parameters), regime.Episode, parameters);
        }
        return regime;
    }
}
