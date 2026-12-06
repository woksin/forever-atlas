using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Prices.Current;

namespace ForeverAtlas.Market.Prices.SourceObservations;

/// <summary>Independent source histories on the existing item/market stream. Never changes the legacy blended view.</summary>
[ReadModel]
public record ItemSourceObservations(MarketItemId Id, MarketKey MarketKey, int ItemId, AuctionSourceObservation[] Sources)
{
    public static ItemSourceObservations? Reduce(MarketSnapshotsObserved observed, ItemSourceObservations? current, EventContext context)
    {
        var sources = AuctionSourceObservation.Merge(observed, current?.Sources ?? []);
        return sources is null ? current : new(new(Guid.Parse(context.EventSourceId.Value)), observed.MarketKey, observed.ItemId, sources);
    }
}

public record AuctionSourceObservation(
    ProviderId ProviderId, bool IsFixture, string ProviderMarketKey, string SchemaVersion, string FactType,
    DateTimeOffset RetrievedAt, DateTimeOffset OldestObservedAt, DateTimeOffset ObservedAt,
    long? MinAskCopper, long? MedianAskCopper, long? Quantity, PricePoint[] Window)
{
    public long? MinimumAskStackQuantity { get; init; }

    internal const string MinimumAsk = "Minimum ask";
    internal const string SnapshotMedian = "Snapshot median ask";

    internal static AuctionSourceObservation[]? Merge(MarketSnapshotsObserved observed, AuctionSourceObservation[] sources)
    {
        var incoming = observed.Snapshots.OrderBy(snapshot => snapshot.ObservedAt).ToArray();
        if (incoming.Length == 0)
        {
            return null;
        }

        var prior = sources.SingleOrDefault(source => source.ProviderId == observed.ProviderId && source.IsFixture == observed.IsFixture);
        return [.. sources.Where(source => source != prior), Update(observed, incoming, prior)];
    }

    static AuctionSourceObservation Update(MarketSnapshotsObserved observed, ObservedSnapshot[] incoming, AuctionSourceObservation? prior)
    {
        var latest = incoming[^1];
        var earliest = incoming[0].ObservedAt;
        if (prior is not null && prior.OldestObservedAt < earliest)
        {
            earliest = prior.OldestObservedAt;
        }

        // An inferred date can be shown, but cannot support a dated rolling reference.
        var points = PriceSeries.Merge(prior?.Window ?? [], incoming.Select(snapshot => new PricePoint(
            snapshot.ObservedAt, snapshot.MinAskCopper, observed.FactType == FactTypes.Inferred ? null : snapshot.MedianAskCopper ?? snapshot.MinAskCopper)),
            point => point.ObservedAt);
        var cutoff = points[^1].ObservedAt - ItemPrice.Horizon;
        var window = points.Where(point => point.ObservedAt >= cutoff).ToArray();

        return prior is not null && prior.ObservedAt > latest.ObservedAt
            ? prior with { OldestObservedAt = earliest, Window = window }
            : new(observed.ProviderId, observed.IsFixture, observed.ProviderMarketKey, observed.SchemaVersion, observed.FactType,
                observed.RetrievedAt, earliest, latest.ObservedAt, latest.MinAskCopper, latest.MedianAskCopper, latest.Quantity, window)
            {
                MinimumAskStackQuantity = latest.MinimumAskStackQuantity
            };
    }

    internal PriceHistoryDepth HistoryDepth() => PriceHistoryDepth.From((Window ?? [])
        .Where(point => point.MedianCopper is > 0).Select(point => point.ObservedAt));

    long? Reference() => HistoryDepth().IsWarmingUp ? null : RobustStatistics.Median(
        Window.Select(point => point.MedianCopper).OfType<long>().Where(copper => copper > 0), RobustStatistics.MinimumSamplesForReference);

    // A new observation with no mark may not make an older reference fresh again.
    internal long? LatestReference() => Window.LastOrDefault(point => point.MedianCopper is > 0)?.ObservedAt == ObservedAt
        ? Reference() : null;

    internal string Confidence(long? price) => ItemPrice.ConfidenceOf(price, Window.Count(point => point.MedianCopper.HasValue), Quantity);

    internal ItemPriceQuote? FreshQuote(int itemId, DateTimeOffset now, TimeSpan maxAge)
    {
        if (!IsFresh(now, maxAge))
        {
            return null;
        }

        var reference = LatestReference();
        var ask = MinAskCopper is > 0 && Quantity is null or > 0 ? MinAskCopper : null;
        return ask is not null || reference is not null ? ToQuote(itemId, ask, reference) : null;
    }

    bool IsFresh(DateTimeOffset now, TimeSpan maxAge) =>
        FactType != FactTypes.Inferred && ObservedAt <= now && now - ObservedAt <= maxAge;

    ItemPriceQuote ToQuote(int itemId, long? ask, long? reference) => new(itemId, ask, reference, Quantity, ObservedAt, ProviderId.Value, IsFixture)
    {
        HistoryDepth = HistoryDepth(),
        ReferenceBasis = ItemPrice.MedianOfWindow,
        SourceEvidence = $"{ProviderMarketKey} · {SchemaVersion} · {FactType} · {Confidence(ask ?? reference)} confidence"
    };
}
