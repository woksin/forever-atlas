using System.Reactive.Linq;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Market.Prices.Current;

/// <summary>
/// The current price view of one item in one market scope: the latest ask, a robust reference and the evidence behind them.
/// Age is not stored: it depends on the clock and is derived from <see cref="ObservedAt"/> when read.
/// </summary>
[ReadModel]
public record ItemPrice(
    MarketItemId Id,
    MarketKey MarketKey,
    int ItemId,
    string ItemName,
    string Category,
    long? AskCopper,
    long? ReferenceCopper,
    string ReferenceMethod,
    long? DepthNearAskQuantity,
    int? Listings,
    long? AvailableQuantity,
    long? SpreadCopper,
    double? Change24hPercent,
    double? Change7dPercent,
    double? VolatilityPercent,
    int SampleCount,
    string Confidence,
    DateTimeOffset ObservedAt,
    DateTimeOffset RetrievedAt,
    ProviderId ProviderId,
    string FactType,
    bool IsFixture,
    IEnumerable<PricePoint> Window)
{
    public PriceHistoryDepth? ReferenceHistoryDepth { get; init; }
    public PriceHistoryDepth? AskHistoryDepth { get; init; }

    /// <summary>Method label of the reference price, shown beside it and kept with every quote.</summary>
    public const string MedianOfWindow = "median-of-7d-snapshot-medians-v1";

    /// <summary>The horizon the reference, changes and volatility are computed over.</summary>
    public static readonly TimeSpan Horizon = TimeSpan.FromDays(7);

    // Units priced within this share above the ask count as depth near the ask.
    const double NearAskBand = 0.05;

    // How far from the exact 24 hour or 7 day mark an earlier observation may be and still be compared.
    static readonly TimeSpan _dayTolerance = TimeSpan.FromHours(6);
    static readonly TimeSpan _weekTolerance = TimeSpan.FromHours(24);

    internal static ISubject<IEnumerable<ItemPrice>> ObservePricesInMarket(MarketKey marketKey, IReadModels rm) =>
        rm.Observe<ItemPrice>(price => price.MarketKey == marketKey).Select(WithoutThinReferences).AsLiveQuery();

    public static ISubject<IEnumerable<ItemPrice>> PriceForItem(MarketKey marketKey, ItemKey itemId, IReadModels rm)
    {
        var id = MarketItemId.For(marketKey, itemId?.Value ?? 0);
        return rm.Observe<ItemPrice>(price => price.Id == id).Select(WithoutThinReferences).AsLiveQuery();
    }

    internal PriceHistoryDepth HistoryDepth() => FactType == FactTypes.Inferred
        ? PriceHistoryDepth.Empty : DepthOf(Window ?? []);

    internal long? SupportedReference() => HistoryDepth().IsWarmingUp ? null : ReferenceCopper;

    static IEnumerable<ItemPrice> WithoutThinReferences(IEnumerable<ItemPrice> prices) => prices.Select(price =>
    {
        var reference = price.HistoryDepth();
        var ask = price.FactType == FactTypes.Inferred ? PriceHistoryDepth.Empty : PriceHistoryDepth.From((price.Window ?? [])
            .Where(point => !point.IsInferred && point.AskCopper is > 0).Select(point => point.ObservedAt));
        return price with
        {
            ReferenceCopper = reference.IsWarmingUp ? null : price.ReferenceCopper,
            ReferenceHistoryDepth = reference,
            AskHistoryDepth = ask
        };
    });

    static PriceHistoryDepth DepthOf(IEnumerable<PricePoint> window) =>
        PriceHistoryDepth.From(window.Where(point => !point.IsInferred && point.MedianCopper is > 0).Select(point => point.ObservedAt));

    public static ItemPrice? Reduce(MarketSnapshotsObserved observed, ItemPrice? current, EventContext context)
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
            current?.Window ?? Enumerable.Empty<PricePoint>(),
            incoming.Select(snapshot => new PricePoint(snapshot.ObservedAt, snapshot.MinAskCopper, snapshot.MedianAskCopper ?? snapshot.MinAskCopper)
            {
                IsInferred = observed.FactType == FactTypes.Inferred
            }),
            point => point.ObservedAt);
        var latestAt = merged[^1].ObservedAt;
        var window = merged.Where(point => point.ObservedAt >= latestAt - Horizon).ToArray();
        var latest = window[^1];
        var newest = incoming[^1];
        var newestIsLatest = newest.ObservedAt == latestAt;

        var marks = window.Where(point => point.MedianCopper is > 0).Select(point => point.MedianCopper!.Value).ToArray();
        var depthNearAsk = newestIsLatest ? NearAsk(newest) : current?.DepthNearAskQuantity;
        var listings = newestIsLatest ? newest.Listings : current?.Listings;
        var quantity = newestIsLatest ? newest.Quantity : current?.AvailableQuantity;

        return new(
            new(Guid.Parse(context.EventSourceId.Value)),
            observed.MarketKey,
            observed.ItemId,
            observed.ItemName,
            ItemCategories.Normalize(observed.Category),
            latest.AskCopper,
            DepthOf(window).IsWarmingUp ? null : RobustStatistics.Median(
                window.Where(point => !point.IsInferred && point.MedianCopper is > 0).Select(point => point.MedianCopper!.Value),
                RobustStatistics.MinimumSamplesForReference),
            MedianOfWindow,
            depthNearAsk,
            listings,
            quantity,
            latest.AskCopper is not null && latest.MedianCopper is not null ? latest.MedianCopper - latest.AskCopper : null,
            RobustStatistics.ChangePercent(Earlier(window, latestAt - TimeSpan.FromHours(24), _dayTolerance), latest.MedianCopper),
            RobustStatistics.ChangePercent(Earlier(window, latestAt - Horizon, _weekTolerance), latest.MedianCopper),
            RobustStatistics.VolatilityPercent(marks),
            marks.Length,
            ConfidenceOf(latest.AskCopper, marks.Length, quantity),
            latestAt,
            newestIsLatest ? observed.RetrievedAt : current?.RetrievedAt ?? observed.RetrievedAt,
            newestIsLatest ? observed.ProviderId : current?.ProviderId ?? observed.ProviderId,
            newestIsLatest ? observed.FactType : current?.FactType ?? observed.FactType,
            observed.IsFixture,
            window);
    }

    // The observed price nearest to the wanted instant, or null when nothing was observed close enough to it.
    static long? Earlier(PricePoint[] window, DateTimeOffset wanted, TimeSpan tolerance) =>
        window
            .Where(point => point.MedianCopper is not null && (point.ObservedAt - wanted).Duration() <= tolerance)
            .OrderBy(point => (point.ObservedAt - wanted).Duration())
            .FirstOrDefault()?.MedianCopper;

    static long? NearAsk(ObservedSnapshot snapshot)
    {
        if (snapshot.Depth is null || snapshot.MinAskCopper is not { } ask)
        {
            return null;
        }

        var ceiling = ask + (long)Math.Floor(ask * NearAskBand);
        return snapshot.Depth.Where(level => level.UnitPriceCopper <= ceiling).Sum(level => level.Quantity);
    }

    /// <summary>
    /// Evidence class of the current price. It rates how much was observed, not how fresh it is: staleness is judged at read time.
    /// </summary>
    internal static string ConfidenceOf(long? ask, int samples, long? quantity) => (ask, samples, quantity) switch
    {
        (null, _, _) => ConfidenceClasses.None,
        (_, >= 24, >= 5) => ConfidenceClasses.High,
        (_, >= 6, _) => ConfidenceClasses.Medium,
        _ => ConfidenceClasses.Low
    };
}

/// <summary>
/// One observation in the rolling window. <paramref name="MedianCopper"/> is the quantity-weighted median ask of that snapshot,
/// or the minimum ask when the provider reported no median. Null means nothing was listed or reported.
/// </summary>
public record PricePoint(DateTimeOffset ObservedAt, long? AskCopper, long? MedianCopper)
{
    public bool IsInferred { get; init; }
}
