namespace ForeverAtlas.Market.Prices.History;

/// <summary>
/// The observed price series of one item in one market scope, with the latest ask book and what each provider covered.
/// A gap in <see cref="Points"/> is a gap in the evidence: nothing is interpolated or filled with zero.
/// </summary>
[ReadModel]
public record ItemPriceHistory(
    MarketItemId Id,
    MarketKey MarketKey,
    int ItemId,
    string ItemName,
    string Category,
    bool IsFixture,
    IEnumerable<HistoryPoint> Points,
    IEnumerable<DepthStep>? Depth,
    DateTimeOffset? DepthObservedAt,
    IEnumerable<ProviderCoverage> Coverage)
{
    /// <summary>The series is capped: older points are dropped once it grows past this many observations.</summary>
    public const int MaximumPoints = 1500;

    public static async Task<ItemPriceHistory?> HistoryForItem(MarketKey marketKey, int itemId, IReadModels rm) =>
        await rm.GetInstanceById<ItemPriceHistory>(MarketItemId.For(marketKey, itemId).Value);

    public static ItemPriceHistory? Reduce(MarketSnapshotsObserved observed, ItemPriceHistory? current, EventContext context)
    {
        // Synthetic data never mixes with a real source: a real observation replaces it, and it never overwrites a real one.
        if (current is { IsFixture: false } && observed.IsFixture)
        {
            return current;
        }

        if (current is { IsFixture: true } && !observed.IsFixture)
        {
            current = null;
        }

        var incoming = observed.Snapshots.OrderBy(snapshot => snapshot.ObservedAt).ToArray();
        if (incoming.Length == 0)
        {
            return current;
        }

        var merged = PriceSeries.Merge(
            current?.Points ?? Enumerable.Empty<HistoryPoint>(),
            incoming.Select(snapshot => new HistoryPoint(
                snapshot.ObservedAt, snapshot.MinAskCopper, snapshot.MedianAskCopper, snapshot.Listings, snapshot.Quantity, observed.ProviderId)),
            point => point.ObservedAt);
        var points = merged.Length > MaximumPoints ? merged[^MaximumPoints..] : merged;

        // The book is replaced only by a newer observed book; a snapshot without a book leaves the last one, with its own timestamp.
        var book = incoming.LastOrDefault(snapshot => snapshot.Depth is not null);
        var replaceBook = book is not null && (current?.DepthObservedAt is null || book.ObservedAt >= current.DepthObservedAt);

        return new(
            new(Guid.Parse(context.EventSourceId.Value)),
            observed.MarketKey,
            observed.ItemId,
            observed.ItemName,
            ItemCategories.Normalize(observed.Category),
            observed.IsFixture,
            points,
            replaceBook ? Steps(book!.Depth!) : current?.Depth,
            replaceBook ? book!.ObservedAt : current?.DepthObservedAt,
            CoverageOf(points, current?.Coverage ?? Enumerable.Empty<ProviderCoverage>(), observed));
    }

    // Cumulative quantity and cost per price level: what buying that many units would cost, cheapest first.
    static DepthStep[] Steps(IEnumerable<DepthLevel> levels)
    {
        var steps = new List<DepthStep>();
        var quantity = 0L;
        var cost = 0L;
        foreach (var level in levels.Where(level => level.Quantity > 0 && level.UnitPriceCopper > 0).OrderBy(level => level.UnitPriceCopper))
        {
            checked
            {
                quantity += level.Quantity;
                cost += level.Quantity * level.UnitPriceCopper;
            }

            steps.Add(new(level.UnitPriceCopper, level.Quantity, level.Listings, quantity, cost));
        }

        return [.. steps];
    }

    static ProviderCoverage[] CoverageOf(HistoryPoint[] points, IEnumerable<ProviderCoverage> previous, MarketSnapshotsObserved observed)
    {
        var known = previous.ToDictionary(coverage => coverage.ProviderId);
        return
        [
            .. points.GroupBy(point => point.ProviderId).Select(group =>
            {
                var isObserved = group.Key == observed.ProviderId;
                known.TryGetValue(group.Key, out var before);
                return new ProviderCoverage(
                    group.Key,
                    group.Min(point => point.ObservedAt),
                    group.Max(point => point.ObservedAt),
                    group.Count(),
                    group.Count(point => point.MinAskCopper is null),
                    isObserved ? observed.RetrievedAt : before?.LastRetrievedAt,
                    isObserved ? observed.SchemaVersion : before?.SchemaVersion ?? string.Empty,
                    isObserved ? observed.FactType : before?.FactType ?? string.Empty,
                    isObserved ? observed.IsFixture : before?.IsFixture ?? false);
            })
        ];
    }
}

/// <summary>
/// One observation. Null means the value was not listed or not reported at that instant.
/// </summary>
public record HistoryPoint(DateTimeOffset ObservedAt, long? MinAskCopper, long? MedianAskCopper, int? Listings, long? Quantity, ProviderId ProviderId);

/// <summary>
/// One price level of the ask book with the running totals up to and including it.
/// </summary>
public record DepthStep(long UnitPriceCopper, long Quantity, int Listings, long CumulativeQuantity, long CumulativeCostCopper);

/// <summary>
/// What one provider contributed to the series of this item.
/// </summary>
public record ProviderCoverage(
    ProviderId ProviderId,
    DateTimeOffset FirstObservedAt,
    DateTimeOffset LastObservedAt,
    int SnapshotCount,
    int SnapshotsWithoutAsk,
    DateTimeOffset? LastRetrievedAt,
    string SchemaVersion,
    string FactType,
    bool IsFixture);
