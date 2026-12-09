using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;

namespace ForeverAtlas.Market.Prices.History;

/// <summary>Price evidence for the item page. Aggregated ranges are distinct from observed asks.</summary>
[ReadModel]
public record ChartHistory(
    bool IsFixture, HistoryPoint[] Points, ChartPriceBucket[] Buckets, IEnumerable<DepthStep>? Depth,
    DateTimeOffset? DepthObservedAt, IEnumerable<ProviderCoverage> Coverage)
{
    public static async Task<ChartHistory?> ChartHistoryForItem(
        MarketKey marketKey, int itemId, IReadModels models, MarketAnalyticsStore analytics, TimeProvider clock, CancellationToken cancellationToken)
    {
        var history = await ItemPriceHistory.HistoryForItem(marketKey, itemId, models);
        if (history is null) return null;

        var series = await analytics.ReadForChart(marketKey, itemId, history.IsFixture, clock.GetUtcNow(), ItemPriceHistory.MaximumPoints, cancellationToken);
        var buckets = series.Buckets.Where(bucket => CanDisplayHistory(bucket.ProviderId))
            .GroupBy(bucket => (bucket.ProviderId, bucket.Start.UtcDateTime.Date)).SelectMany(BestResolution)
            .OrderBy(bucket => bucket.LastObservedAt)
            .Select(bucket => new ChartPriceBucket(bucket.ProviderId, bucket.Start, bucket.End, bucket.LastObservedAt,
                (int)bucket.Resolution.TotalHours, bucket.LowCopper, bucket.HighCopper));
        var stored = series.Raw.Where(point => CanDisplayHistory(point.ProviderId))
            .Select(point => new HistoryPoint(point.ObservedAt, point.MinAskCopper, point.MedianAskCopper, null, null, point.ProviderId));
        // Keep the read model as a fallback for observations not projected yet, but never restore already-pruned history from it.
        var recent = history.Points.Where(point =>
            point.ObservedAt >= (series.PrunedThrough?.GetValueOrDefault(point.ProviderId) ?? DateTimeOffset.MinValue));
        var points = recent.Concat(stored).DistinctBy(point => (point.ProviderId, point.ObservedAt)).OrderByDescending(point => point.ObservedAt)
            .Take(ItemPriceHistory.MaximumPoints);
        return new(history.IsFixture, [.. points], [.. buckets], history.Depth, history.DepthObservedAt, history.Coverage);
    }

    // An interrupted hourly prune can leave only part of a day at hourly resolution. Use the full daily bucket instead.
    static IEnumerable<AnalyticalBucket> BestResolution(IEnumerable<AnalyticalBucket> day)
    {
        var daily = day.FirstOrDefault(bucket => bucket.Resolution == TimeSpan.FromDays(1));
        var hourly = day.Where(bucket => bucket.Resolution == TimeSpan.FromHours(1)).ToArray();
        return daily is not null && daily.Samples != hourly.Sum(bucket => bucket.Samples) ? [daily] : hourly;
    }

    static bool CanDisplayHistory(ProviderId provider) => SourceRights.CanPersist(provider, SourceCapabilities.DerivedPersistence);
}

/// <summary>The period, freshness and range of minimum asks represented by an aggregate marker.</summary>
public record ChartPriceBucket(
    ProviderId ProviderId, DateTimeOffset Start, DateTimeOffset End, DateTimeOffset LastObservedAt, int BucketHours, long? LowCopper, long? HighCopper);
