using System.Globalization;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Features;

namespace ForeverAtlas.Market.ChangeFeed;

internal sealed record AskPoint(DateTimeOffset ObservedAt, long? Copper, string? SnapshotId = null)
{
    internal MarketChangeObservation Evidence => ObservationChanges.Observation(ObservedAt, Copper, SnapshotId);
}

internal static class ObservationChanges
{
    internal static MarketChangeObservation Observation(DateTimeOffset at, long? value, string? snapshotId = null) =>
        new(at, value?.ToString(CultureInfo.InvariantCulture), snapshotId);

    internal static IEnumerable<MarketChange> AskMovement(int item, ProviderId source, AskPoint[] series,
        DateTimeOffset from, FeatureParameters parameters)
    {
        var before = series.LastOrDefault(point => point.ObservedAt <= from);
        var start = from.AddDays(-parameters.BaselineDays);
        if (before is null || before.ObservedAt < start || before.Copper is not > 0) yield break;

        var baseline = series.Where(point => point.ObservedAt >= start && point.ObservedAt <= from && point.Copper is > 0).ToArray();
        if (baseline.Length < 2) yield break;
        var low = baseline.Min(point => point.Copper!.Value);
        var high = baseline.Max(point => point.Copper!.Value);
        var after = series.LastOrDefault(point => point.ObservedAt > from && point.Copper is > 0 && (point.Copper < low || point.Copper > high));
        if (after is null) yield break;

        yield return new("AskOutsideRange", item, source.Value, after.ObservedAt, before.Evidence, after.Evidence)
        {
            Range = new(low.ToString(CultureInfo.InvariantCulture), high.ToString(CultureInfo.InvariantCulture), baseline.Length, baseline[0].ObservedAt)
        };
    }

    internal static IEnumerable<MarketChange> BookChanges(int item, ProviderId source, IEnumerable<OrderBookObservation> observations,
        DateTimeOffset from, FeatureParameters parameters)
    {
        var series = observations.OrderByDescending(book => book.Evidence.ObservedAt).ThenByDescending(book => book.Evidence.RetrievedAt)
            .ThenBy(book => book.Evidence.SnapshotId, StringComparer.Ordinal).DistinctBy(book => book.Evidence.ObservedAt)
            .Reverse().Select(book => new FeatureBook(book)).ToArray();
        if (series.Length == 0) yield break;

        // Only compare asks in the same uninterrupted series as the opening's baseline.
        var anchor = Array.FindLastIndex(series, book => book.At <= from);
        if (anchor >= 0)
        {
            var before = series.Take(anchor + 1).Reverse().TakeWhile(book => book.SameSeries(series[anchor])).Reverse();
            var after = series.Skip(anchor + 1).TakeWhile(book => book.SameSeries(series[anchor]));
            var asks = before.Concat(after).Select(book => new AskPoint(book.At, WholeAsk(book), book.Observation.Evidence.SnapshotId)).ToArray();
            foreach (var change in AskMovement(item, source, asks, from, parameters)) yield return change;
        }

        foreach (var change in DepthChanges(item, source, series, from, parameters)) yield return change;
    }

    static IEnumerable<MarketChange> DepthChanges(int item, ProviderId source, FeatureBook[] series, DateTimeOffset from, FeatureParameters parameters)
    {
        ResetEpisode? active = null;
        var replayFrom = from.AddDays(-parameters.BaselineDays);
        for (var index = 1; index < series.Length; index++)
        {
            var previous = series[index - 1];
            var current = series[index];
            if (current.At < replayFrom) continue;
            var assessment = ResetDetector.Compare(previous, current, () => ReferencePrice.Calculate(series, current, parameters), active, parameters);
            active = assessment.Episode;
            if (current.At <= from || !current.IsConsecutiveWith(previous, parameters)) continue;

            if (active is { Regime: MarketRegime.ResetEpisode, Baseline.UnitCopper: { } reference } && active.StartedAt == current.At)
            {
                var band = parameters.Band(reference);
                yield return new("ResetEpisode", item, source.Value, current.At,
                    AtBook(previous, previous.DepthBelow(band)), AtBook(current, current.DepthBelow(band)))
                {
                    ResetReferenceCopper = reference.ToString(CultureInfo.InvariantCulture)
                };
            }
            if (current.TotalDepth < previous.TotalDepth)
                yield return new("DepthThinned", item, source.Value, current.At, AtBook(previous, previous.TotalDepth), AtBook(current, current.TotalDepth));
        }
    }

    internal static IEnumerable<MarketChange> SourceStaleness(ProviderId source, DateTimeOffset? lastData, DateTimeOffset? lastRetrieved,
        int hours, DateTimeOffset from, DateTimeOffset to)
    {
        if (lastData is not { } observed || lastRetrieved is not { } retrieved || retrieved > to || to - observed <= TimeSpan.FromHours(hours)) yield break;
        var threshold = observed.AddHours(hours);
        // A scan first seen already stale does not establish a transition from a previously observed fresh state.
        if (threshold < from || threshold < retrieved) yield break;

        var evidence = Observation(observed, null);
        yield return new("SourceStale", null, source.Value, threshold, evidence, evidence) { StaleAfterHours = hours };
    }

    static MarketChangeObservation AtBook(FeatureBook book, long? value) => Observation(book.At, value, book.Observation.Evidence.SnapshotId);

    // A partial book's lowest visible level is not necessarily the market minimum.
    static long? WholeAsk(FeatureBook book) =>
        (book.IsComplete || book.IsSummary) && book.Ask is { } ask && ask == decimal.Truncate(ask) ? (long)ask : null;
}
