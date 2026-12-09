using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Auctions.Monitoring;

/// <summary>A last-seen imported stack. Unit buyout is the stack buyout divided by quantity.</summary>
public record OwnListing(
    string Key,
    string CharacterName,
    string? AuctionId,
    MarketKey? MarketKey,
    int ItemId,
    int Quantity,
    long? StackBuyoutCopper,
    decimal? UnitBuyoutCopper,
    DateTimeOffset? ObservedAt,
    DateTimeOffset? ExpiresAt,
    bool IsDemo,
    CharacterId CharacterId);

/// <summary>The latest retained snapshot for the same item and market, even if it is not comparable.</summary>
public record RetainedAsk(string ItemName, long? UnitCopper, DateTimeOffset ObservedAt, ProviderId ProviderId, string FactType, bool IsFixture)
{
    public PriceHistoryDepth? HistoryDepth { get; init; }
    internal string? Confidence { get; init; }
    internal int? Listings { get; init; }
    internal long? AvailableQuantity { get; init; }
}

[ReadModel]
public record OwnAuction(OwnListing Listing, RetainedAsk? Ask, AuctionComparison Comparison)
{
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);

    public static ISubject<IEnumerable<OwnAuction>> AuctionsInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        ObserveComparedListings(workspaceId, rm, clock, includeEnded: false)
            .Select(snapshot => snapshot.Auctions.AsEnumerable())
            .AsLiveQuery();

    internal static IObservable<(OwnAuction[] Auctions, DateTimeOffset Now)> ObserveComparedListings(
        WorkspaceId workspaceId, IReadModels rm, TimeProvider clock, bool includeEnded, bool allowSharedMarket = true) =>
        LinkedObservations.Observe(workspaceId, rm)
            .Select(characters => characters.OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase)
                .ThenBy(character => character.Id.Value)
                .SelectMany(ListingsOf).ToArray())
            .Publish(listings => Observable.CombineLatest(
                listings,
                listings.Select(MarketsOf)
                    .DistinctUntilChanged(EqualityComparer<MarketKey[]>.Create((previous, next) => previous.SequenceEqual(next)))
                    .Select(markets => ObserveAsks(allowSharedMarket ? markets : [], rm)).Switch(),
                Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
                (own, asks, _) =>
                {
                    var now = clock.GetUtcNow();
                    var retained = own.Where(listing => includeEnded || listing.ExpiresAt is null || listing.ExpiresAt > now);
                    return (retained.Select(listing => WithAsk(listing, asks, now)).ToArray(), now);
                }));

    static MarketKey[] MarketsOf(OwnListing[] listings) => listings.Select(listing => listing.MarketKey)
        .OfType<MarketKey>().Distinct().OrderBy(key => key.Value, StringComparer.Ordinal).ToArray();

    static IObservable<Dictionary<(MarketKey, int), RetainedAsk>> ObserveAsks(MarketKey[] markets, IReadModels rm)
    {
        if (markets.Length == 0) return Observable.Return(new Dictionary<(MarketKey, int), RetainedAsk>());

        return Observable.CombineLatest<IEnumerable<ItemPrice>>(markets.Select(market => ItemPrice.ObservePricesInMarket(market, rm)))
            .Select(houses => houses.SelectMany(prices => prices).ToDictionary(
                price => (price.MarketKey, price.ItemId),
                price => new RetainedAsk(price.ItemName, price.AskCopper, price.ObservedAt, price.ProviderId, price.FactType, price.IsFixture)
                {
                    HistoryDepth = price.HistoryDepth(), Confidence = price.Confidence,
                    Listings = price.Listings, AvailableQuantity = price.AvailableQuantity
                }));
    }

    static OwnAuction WithAsk(OwnListing listing, IReadOnlyDictionary<(MarketKey, int), RetainedAsk> asks, DateTimeOffset now)
    {
        var ask = listing.MarketKey is { } market ? asks.GetValueOrDefault((market, listing.ItemId)) : null;
        return new(listing, ask, AuctionComparisonRules.Evaluate(listing, ask, now));
    }

    internal static IEnumerable<OwnListing> ListingsOf(CharacterDetail character)
    {
        if (character.Auctions is not { Listings: not null } section || section.Completeness == SectionCompleteness.Unknown)
        {
            return [];
        }

        var market = MarketOf(character);
        // Keep each stack separate, including duplicate-looking rows from clients that provide no auction ID.
        return section.Listings.Select((listing, index) => (listing, index)).Where(row => row.listing.Quantity > 0)
            .Select(row => new OwnListing(
                $"{character.Id.Value}:{row.listing.AuctionId}:{row.index}", character.Name.Value, row.listing.AuctionId?.ToString(CultureInfo.InvariantCulture),
                market, row.listing.ItemId, row.listing.Quantity, row.listing.BuyoutCopper,
                (decimal?)row.listing.BuyoutCopper / row.listing.Quantity, section.ObservedAt, row.listing.ExpiresAt, character.IsDemo, character.Id));
    }

    internal static MarketKey? MarketOf(CharacterDetail character) =>
        character.Faction is { } house && IsKnown(house) && IsKnown(character.Region.Value) && IsKnown(character.Ruleset.Value)
            ? MarketKey.For(character.Region.Value, character.Ruleset.Value, house)
            : null;

    static bool IsKnown(string part) => !string.IsNullOrWhiteSpace(part) &&
        !string.Equals(part.Trim(), "Unknown", StringComparison.OrdinalIgnoreCase);
}
