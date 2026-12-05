using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Prices.History;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Selling.PriceBands;

/// <summary>One own listing with an auction ID and a buyout for the whole stack, and when imports first and last saw it.</summary>
public record SeenListing(long AuctionId, int ItemId, int Quantity, long BuyoutCopper, DateTimeOffset FirstSeenAt, DateTimeOffset LastSeenAt);

/// <summary>
/// The own listings a character's imports have shown, kept after they leave the auction house.
/// First seen is not the posting time, and a listing that is no longer seen has no known outcome.
/// </summary>
[ReadModel]
public record ObservedListingLog(CharacterId Id, WorkspaceId WorkspaceId, bool IsSample, SeenListing[] Listings)
{
    public const int MaximumListings = 400;
    static readonly TimeSpan _retention = TimeSpan.FromDays(40);

    public static ObservedListingLog? Reduce(WorkspaceItemRemoved removed, ObservedListingLog? current) => null;

    public static ObservedListingLog Reduce(CharacterObserved observed, ObservedListingLog? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.IsDemo, []);

    public static ObservedListingLog? Reduce(AuctionListingsObserved observed, ObservedListingLog? current)
    {
        if (current is null || observed.ObservedAt is not { } at) return current;

        var seen = current.Listings.ToDictionary(listing => (listing.AuctionId, listing.ItemId));
        foreach (var listing in observed.Listings)
        {
            // Without an auction ID a row cannot be followed between snapshots; without a buyout it has no price.
            if (listing is not { AuctionId: { } auctionId, BuyoutCopper: { } buyout and > 0, Quantity: > 0 }) continue;
            var key = (auctionId, listing.ItemId);
            seen[key] = seen.TryGetValue(key, out var known) && known.Quantity == listing.Quantity && known.BuyoutCopper == buyout
                ? known with { FirstSeenAt = known.FirstSeenAt < at ? known.FirstSeenAt : at, LastSeenAt = known.LastSeenAt > at ? known.LastSeenAt : at }
                : new(auctionId, listing.ItemId, listing.Quantity, buyout, at, at);
        }

        if (seen.Count == 0) return current;
        var newest = seen.Values.Max(listing => listing.LastSeenAt);
        return current with
        {
            Listings = [.. seen.Values.Where(listing => newest - listing.LastSeenAt <= _retention)
                .OrderByDescending(listing => listing.LastSeenAt).ThenBy(listing => listing.AuctionId).Take(MaximumListings)]
        };
    }
}

/// <summary>Outcomes whose listing price fell in one band. The rate is null below the minimum sample.</summary>
public record PriceBandOutcomes(string Band, int Sold, int Expired, int Cancelled, int SampleSize, decimal? SellThrough);

/// <summary>
/// Sell-through of one item by listing price relative to the market value when the listing was observed.
/// An outcome without one unambiguous listing price, or without a market value then, is counted but stays out of the bands.
/// </summary>
[ReadModel]
public record ItemPriceBandHistory(
    int WindowDays, int MinimumOutcomes, int MatchWindowHours, int MarketValueMaxAgeHours, int LowerPercent, int UpperPercent,
    int Outcomes, int PriceUnknown, int NoMarketValue, PriceBandOutcomes[] Bands)
{
    public const string Below = "below";
    public const string Near = "near";
    public const string Above = "above";

    const int LowerBound = 90;
    const int UpperBound = 110;

    // The longest auction (48 hours) plus a day for the mail to be seen.
    static readonly TimeSpan _matchWindow = TimeSpan.FromHours(72);
    static readonly TimeSpan _marketValueMaxAge = TimeSpan.FromHours(24);
    static readonly TimeSpan _reevaluateEvery = TimeSpan.FromMinutes(1);
    static readonly string[] _bands = [Below, Near, Above];

    public static ISubject<ItemPriceBandHistory> PriceBandsForItem(WorkspaceId workspaceId, int itemId, IReadModels models, TimeProvider clock) =>
        workspaceId is null || workspaceId == WorkspaceId.NotSet || itemId <= 0
            ? new BehaviorSubject<ItemPriceBandHistory>(Result(0, 0, 0, []))
            : Observable.CombineLatest(
                AuctionOutcomeHistory.Evidence(workspaceId, models),
                models.Observe<ObservedListingLog>(log => log.WorkspaceId == workspaceId && !log.IsSample),
                models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                Histories(workspaceId, itemId, models),
                (evidence, logs, characters, histories) =>
                    Summarize(evidence, itemId, new(logs, characters, histories), clock.GetUtcNow()))
                .Scan((previous, current) => previous.Bands.SequenceEqual(current.Bands) &&
                    (previous.Outcomes, previous.PriceUnknown, previous.NoMarketValue) == (current.Outcomes, current.PriceUnknown, current.NoMarketValue)
                        ? previous : current)
                .DistinctUntilChanged()
                .AsLiveQuery();

    // Read by key for the roster's markets only, on every tick: observing the series would load every item's history.
    static IObservable<ItemPriceHistory[]> Histories(WorkspaceId workspaceId, int itemId, IReadModels models) => Observable.CombineLatest(
        models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
        Observable.Timer(TimeSpan.Zero, _reevaluateEvery),
        (characters, _) => characters.Select(OwnAuction.MarketOf).OfType<MarketKey>().Distinct().ToArray())
        .Select(markets => Observable.FromAsync(() => LoadHistories(markets, itemId, models)))
        .Switch();

    static async Task<ItemPriceHistory[]> LoadHistories(IEnumerable<MarketKey> markets, int itemId, IReadModels models)
    {
        var found = new List<ItemPriceHistory>();
        foreach (var market in markets)
        {
            if (await models.GetInstanceById<ItemPriceHistory>(MarketItemId.For(market, itemId).Value) is { IsFixture: false } history) found.Add(history);
        }
        return found.ToArray();
    }

    internal static async Task<Dictionary<int, PriceBandOutcomes[]>> ForItems(
        WorkspaceId workspaceId, IReadOnlySet<int> itemIds, AuctionOutcomeHistory.OutcomeSelection selection, IReadModels models)
    {
        var result = new Dictionary<int, PriceBandOutcomes[]>();
        if (itemIds.Count == 0) return result;

        var logs = await models.Current<ObservedListingLog>(log => log.WorkspaceId == workspaceId && !log.IsSample);
        var characters = await models.Current<CharacterDetail>(character => character.WorkspaceId == workspaceId && !character.IsDemo);
        var markets = characters.Select(OwnAuction.MarketOf).OfType<MarketKey>().Distinct().ToArray();
        var outcomes = selection.Outcomes.ToLookup(entry => entry.Item.Id);
        var postings = selection.Postings.ToLookup(posting => posting.ItemId);
        foreach (var itemId in itemIds)
        {
            var histories = await LoadHistories(markets, itemId, models);
            result[itemId] = Summarize(outcomes[itemId], postings[itemId], itemId, new(logs, characters, histories)).Bands;
        }
        return result;
    }

    static ItemPriceBandHistory Result(int outcomes, int priceUnknown, int noMarketValue, IEnumerable<Observation> banded)
    {
        var byBand = banded.ToLookup(row => row.Band);
        return new(AuctionOutcomeHistory.Days, AuctionOutcomeHistory.Minimum, (int)_matchWindow.TotalHours, (int)_marketValueMaxAge.TotalHours,
            LowerBound, UpperBound, outcomes, priceUnknown, noMarketValue, [.. _bands.Select(band => Count(band, byBand[band]))]);
    }

    static PriceBandOutcomes Count(string band, IEnumerable<Observation> rows)
    {
        var counts = rows.CountBy(row => row.Kind).ToDictionary(pair => pair.Key, pair => pair.Value);
        var sold = counts.GetValueOrDefault(AuctionMailKind.Sale);
        var expired = counts.GetValueOrDefault(AuctionMailKind.Expired);
        var cancelled = counts.GetValueOrDefault(AuctionMailKind.Cancelled);
        var sample = sold + expired + cancelled;
        return new(band, sold, expired, cancelled, sample, sample >= AuctionOutcomeHistory.Minimum ? (decimal)sold / sample : null);
    }

    static ItemPriceBandHistory Summarize(AuctionOutcomeHistory.OutcomeEvidence evidence, int itemId, ListingEvidence listed, DateTimeOffset now)
    {
        var selection = AuctionOutcomeHistory.Select(evidence, new(null, itemId), now);
        return Summarize(selection.Outcomes, selection.Postings, itemId, listed);
    }

    static ItemPriceBandHistory Summarize(
        IEnumerable<AuctionOutcomeHistory.IdentifiedOutcome> outcomes, IEnumerable<AuctionOutcomeHistory.LoggedPosting> postings,
        int itemId, ListingEvidence listed)
    {
        var listings = Listings(itemId, listed, postings).ToLookup(listing => (listing.CharacterId, listing.IsJournalator));
        var banded = new List<Observation>();
        var priceUnknown = 0;
        var noMarketValue = 0;

        // Listings and outcomes are compared within one character and one source, as the outcome counts are.
        foreach (var group in outcomes.Select(entry => entry.Row).GroupBy(row => (row.CharacterId, row.IsJournalator)))
        {
            var claims = group.Select(outcome => (Outcome: outcome, Candidates: listings[group.Key].Where(listing => Fits(listing, outcome)).ToArray()))
                .ToArray();
            var claimed = claims.Where(claim => claim.Candidates.Length > 0).ToArray();

            // More outcomes than observed listings means some came from listings that were never observed.
            var overClaimed = claimed.Length > claimed.SelectMany(claim => claim.Candidates).Select(listing => listing.Index).Distinct().Count();
            foreach (var (outcome, candidates) in claims)
            {
                var bands = candidates.Select(listing => listing.Band).Distinct().ToArray();
                if (overClaimed || bands.Length != 1) priceUnknown++;
                else if (bands[0] is not { } band) noMarketValue++;
                else banded.Add(new(outcome.Kind, band));
            }
        }

        return Result(banded.Count + priceUnknown + noMarketValue, priceUnknown, noMarketValue, banded);
    }

    static IEnumerable<Listing> Listings(int itemId, ListingEvidence listed, IEnumerable<AuctionOutcomeHistory.LoggedPosting> postings)
    {
        var markets = listed.Characters.GroupBy(character => character.Id).ToDictionary(group => group.Key, group => OwnAuction.MarketOf(group.First()));
        var series = listed.Histories.GroupBy(history => history.MarketKey)
            .ToDictionary(group => group.Key, group => group.SelectMany(history => history.Points).OrderBy(point => point.ObservedAt).ToArray());
        var seen = listed.Logs.SelectMany(log => log.Listings.Where(listing => listing.ItemId == itemId)
            .Select(listing => (log.Id, listing.Quantity, listing.BuyoutCopper, ListedAt: listing.FirstSeenAt, listing.LastSeenAt, IsJournalator: false)));
        var posted = postings.Where(posting => posting.ItemId == itemId)
            .Select(posting => (Id: posting.CharacterId, posting.Quantity, posting.BuyoutCopper, ListedAt: posting.At, LastSeenAt: posting.At, IsJournalator: true));
        return seen.Concat(posted).Select((row, index) => new Listing(
            index, row.Id, row.Quantity, row.BuyoutCopper, row.ListedAt, row.LastSeenAt, row.IsJournalator,
            markets.GetValueOrDefault(row.Id) is { } market && series.TryGetValue(market, out var points)
                ? BandOf((decimal)row.BuyoutCopper / row.Quantity, MarketValueAt(points, row.ListedAt))
                : null));
    }

    /// <summary>
    /// A listing can explain an outcome of the same character and item when it was listed before the outcome, was not seen
    /// after it, and was last seen within the match window. A reported stack size must be equal, and a sale must have realized the buyout.
    /// </summary>
    static bool Fits(Listing listing, AuctionOutcomeHistory.Observation outcome) =>
        listing.ListedAt <= outcome.At && listing.LastSeenAt <= outcome.At && outcome.At - listing.LastSeenAt <= _matchWindow &&
        (outcome.Quantity is null || outcome.Quantity == listing.Quantity) &&
        (outcome.Kind != AuctionMailKind.Sale || outcome.GrossCopper == listing.BuyoutCopper);

    // The latest observation at or before the listing decides. If it had no ask or is too old, there was no market value then.
    static long? MarketValueAt(HistoryPoint[] points, DateTimeOffset at) =>
        points.LastOrDefault(point => point.ObservedAt <= at) is { MinAskCopper: { } ask and > 0 } point && at - point.ObservedAt <= _marketValueMaxAge
            ? ask
            : null;

    internal static string? BandOf(decimal unitBuyout, long? marketValue) => marketValue is not { } value || value <= 0 ? null
        : unitBuyout * 100 <= (decimal)value * LowerBound ? Below
        : unitBuyout * 100 <= (decimal)value * UpperBound ? Near
        : Above;

    sealed record ListingEvidence(
        IEnumerable<ObservedListingLog> Logs, IEnumerable<CharacterDetail> Characters, IEnumerable<ItemPriceHistory> Histories);

    sealed record Listing(
        int Index, CharacterId CharacterId, int Quantity, long BuyoutCopper, DateTimeOffset ListedAt, DateTimeOffset LastSeenAt,
        bool IsJournalator, string? Band);

    sealed record Observation(AuctionMailKind Kind, string Band);
}
