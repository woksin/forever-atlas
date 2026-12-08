using System.Reactive.Linq;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Sources;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Prices.SourceComparison;

/// <summary>Each row is one quote basis, not necessarily comparable to other evidence for the item.</summary>
[ReadModel]
public record PriceSourceQuote(
    string Source, string Basis, decimal? UnitCopper, DateTimeOffset? ObservedAt, double? AgeSeconds, string Confidence,
    string FactType, string? ProviderMarketKey, string? SchemaVersion, DateTimeOffset? RetrievedAt, bool IsFixture, bool IsMarketMinimum)
{
    public PriceHistoryDepth? HistoryDepth { get; init; }

    public static ISubject<IEnumerable<PriceSourceQuote>> SourcesForItem(MarketKey marketKey, ItemKey itemId, WorkspaceId? workspaceId, IReadModels rm, TimeProvider clock)
    {
        var itemNumber = itemId?.Value ?? 0;
        var id = MarketItemId.For(marketKey, itemNumber);
        return Observable.CombineLatest(
            rm.Observe<ItemSourceObservations>(row => row.Id == id && row.MarketKey == marketKey),
            WorkspacePriceEvidence.Observe(workspaceId, marketKey, itemNumber, rm),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (rows, personal, _) => Build(rows.SelectMany(row => row.Sources), personal, clock.GetUtcNow()))
            .AsLiveQuery();
    }

    static IEnumerable<PriceSourceQuote> Build(IEnumerable<AuctionSourceObservation> sources, WorkspacePriceEvidence personal, DateTimeOffset now)
    {
        foreach (var source in sources.OrderBy(source => source.IsFixture).ThenBy(source => source.ProviderId.Value, StringComparer.Ordinal))
        {
            var minimum = From(source, AuctionSourceObservation.MinimumAsk, source.MinAskCopper, now) with
            {
                IsMarketMinimum = !source.IsFixture && source.ObservedAt <= now &&
                    source.FactType is FactTypes.Observed or FactTypes.Official or FactTypes.Community
            };
            yield return minimum;
            if (source.MedianAskCopper is { } median)
            {
                yield return From(source, AuctionSourceObservation.SnapshotMedian, median, now);
            }

            var depth = source.HistoryDepth();
            var reference = source.LatestReference();
            if (depth.IsWarmingUp || reference is not null)
            {
                yield return From(source, ItemPrice.MedianOfWindow, reference, now) with { HistoryDepth = depth };
            }
        }

        var own = personal.PricedListings(now).ToArray();
        if (own.Length > 0)
        {
            var latestAt = own.Max(listing => listing.ObservedAt);
            var ask = own.Where(listing => listing.ObservedAt == latestAt).Min(listing => listing.UnitBuyoutCopper);
            yield return new(WorkspacePriceEvidence.OwnListings, "Own minimum unit buyout", ask, latestAt, Age(latestAt, now), ConfidenceClasses.Low,
                FactTypes.Observed, null, null, null, false, false);
        }

        foreach (var floor in personal.Floors)
        {
            var quote = floor.Quote;
            yield return new(quote.Source, "NPC sell value", quote.UnitCopper, quote.ObservedAt, Age(quote.ObservedAt, now), ConfidenceClasses.Low,
                FactTypes.Observed, null, null, null, quote.IsFixture, false);
        }
    }

    static PriceSourceQuote From(AuctionSourceObservation source, string basis, long? price, DateTimeOffset now) => new(
        source.ProviderId.Value, basis, price, source.ObservedAt, Age(source.ObservedAt, now), source.Confidence(price), source.FactType,
        source.ProviderMarketKey, source.SchemaVersion, source.RetrievedAt, source.IsFixture, false);

    static double? Age(DateTimeOffset? observedAt, DateTimeOffset now) =>
        observedAt is { } at ? Math.Max(0, (now - at).TotalSeconds) : null;
}
