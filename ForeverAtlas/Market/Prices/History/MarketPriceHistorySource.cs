using System.Globalization;
using System.Runtime.CompilerServices;
using ForeverAtlas.Forecasting;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForecastMarketKey = ForeverAtlas.Forecasting.MarketKey;

namespace ForeverAtlas.Market.Prices.History;

/// <summary>
/// Reads retained minimum asks, not sale prices. One forecast series belongs to exactly one market scope and provider.
/// Observations come from the analytical store: raw inside the source's raw window, hourly or daily buckets beyond it (ADR 0201).
/// </summary>
internal sealed class MarketPriceHistorySource(IReadModels readModels, MarketProviderRegistry providers, MarketAnalyticsStore analytics) : IPriceHistorySource
{
    const string ItemPrefix = "item:";

    /// <inheritdoc/>
    public async Task<IReadOnlyList<PriceSeriesDescriptor>> ListSeries(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var histories = await readModels.GetInstances<ItemPriceHistory>();
        cancellationToken.ThrowIfCancellationRequested();
        return
        [
            .. histories.SelectMany(SeriesOf)
                .OrderBy(series => series.MarketName, StringComparer.Ordinal)
                .ThenBy(series => series.ItemName, StringComparer.Ordinal)
                .ThenBy(series => series.Item.Value, StringComparer.Ordinal)
        ];
    }

    /// <inheritdoc/>
    public async IAsyncEnumerable<PriceSeriesDescriptor> BrowseSeries([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        const int batchSize = 64;
        for (var skip = 0; ; skip += batchSize)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var histories = (await readModels.Materialized.GetInstances<ItemPriceHistory>(skip, batchSize)).ToArray();
            foreach (var history in histories)
            {
                cancellationToken.ThrowIfCancellationRequested();
                foreach (var series in SeriesOf(history).OrderBy(series => series.Market.Value, StringComparer.Ordinal))
                    yield return series;
            }

            if (histories.Length < batchSize) yield break;
        }
    }

    IEnumerable<PriceSeriesDescriptor> SeriesOf(ItemPriceHistory history) =>
        history.Coverage.Where(coverage => coverage.IsFixture == history.IsFixture && CanDerive(coverage))
            .Select(coverage => new PriceSeriesDescriptor(
                SeriesMarket(history.MarketKey, coverage), SourceName(history.MarketKey, coverage.ProviderId),
                ItemKey(history.ItemId), history.ItemName, history.IsFixture));

    /// <inheritdoc/>
    public async Task<PriceHistory?> GetHistory(PriceSeriesKey key, DateTimeOffset from, DateTimeOffset until, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var parts = key.Market?.Value?.Split(':', 4);
        if (parts is not { Length: 4 } || parts[0] != "market" || string.IsNullOrWhiteSpace(parts[3]) || !TryItemId(key.Item, out var itemId))
        {
            return null;
        }

        MarketKey market = parts[3];
        var history = await ItemPriceHistory.HistoryForItem(market, itemId, readModels);
        cancellationToken.ThrowIfCancellationRequested();
        if (history is null || history.MarketKey != market || history.ItemId != itemId)
        {
            return null;
        }

        var source = history.Coverage.FirstOrDefault(coverage => coverage.IsFixture == history.IsFixture && CanDerive(coverage) && SeriesMarket(market, coverage) == key.Market);
        if (source is null)
        {
            return null;
        }

        var label = $"{SourceName(market, source.ProviderId)} · minimum ask (not sales)";
        var stored = await analytics.Read(market, itemId, source.ProviderId, history.IsFixture, from, until, cancellationToken);
        if (stored.IsEmpty)
        {
            // Nothing projected for this series yet: the bounded read model still has its most recent observations.
            var recent = history.Points
                .Where(point => point.ProviderId == source.ProviderId && point.ObservedAt >= from && point.ObservedAt <= until)
                .OrderBy(point => point.ObservedAt)
                .Select(point => new PriceObservation(point.ObservedAt, point.MinAskCopper))
                .ToArray();
            return new(key, history.ItemName, recent, history.IsFixture, label);
        }

        // A bucket stands at its last observation, so a cutoff never sees a price observed after it.
        var observations = stored.Raw.Select(point => new PriceObservation(point.ObservedAt, point.MinAskCopper))
            .Concat(stored.Buckets.Select(Aggregated))
            .OrderBy(observation => observation.ObservedAt)
            .ToArray();
        return new(key, history.ItemName, observations, history.IsFixture, stored.Buckets.Length == 0
            ? label
            : $"{label} · {stored.Buckets.Length} older entries are hourly or daily medians of {stored.Buckets.Sum(bucket => (long)bucket.Samples)} pruned observations");
    }

    static bool CanDerive(ProviderCoverage source) =>
        SourceRights.CanPersist(source.ProviderId, SourceCapabilities.DerivedPersistence);

    static PriceObservation Aggregated(AnalyticalBucket bucket) => new(bucket.LastObservedAt, bucket.MedianCopper)
    {
        Aggregate = new((int)bucket.Resolution.TotalHours, bucket.Priced, bucket.LowCopper, bucket.HighCopper)
    };

    string SourceName(MarketKey market, ProviderId provider) => $"{market.Value} · {providers.Find(provider)?.Descriptor.Name ?? provider.Value}";

    static ForecastMarketKey SeriesMarket(MarketKey market, ProviderCoverage source) =>
        new($"market:{(source.IsFixture ? "fixture" : "observed")}:{Uri.EscapeDataString(source.ProviderId.Value)}:{market.Value}");

    static PriceItemKey ItemKey(int itemId) => new(ItemPrefix + itemId.ToString(CultureInfo.InvariantCulture));

    static bool TryItemId(PriceItemKey item, out int id)
    {
        id = 0;
        return item?.Value is { } value && value.StartsWith(ItemPrefix, StringComparison.Ordinal)
            && int.TryParse(value.AsSpan(ItemPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out id)
            && id > 0 && item == ItemKey(id);
    }
}
