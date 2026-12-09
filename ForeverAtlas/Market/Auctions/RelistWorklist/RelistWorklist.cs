using ForeverAtlas.Market.Analytics;
using System.Reactive.Linq;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Selling.PriceBands;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Auctions.RelistWorklist;

/// <summary>A retained listing to verify by hand. A passed end time is not an observed auction outcome.</summary>
public record RelistEntry(
    OwnListing Listing, RetainedAsk? Ask, string Reason, bool ListingIsRecent, bool AskIsComparable,
    decimal? ValueAtRiskCopper, string? PriceBand, PriceBandOutcomes? Outcomes)
{
    public PostingSuggestion? Posting { get; init; }
}

/// <summary>Own auction chores ranked by gross stack value at a recent ask, not by expected proceeds.</summary>
[ReadModel]
public record RelistWorklist(RelistEntry[] Rows, int EndingSoonHours, int SellThroughWindowDays, int MinimumOutcomes)
{
    const int EndingSoonHoursThreshold = 4;
    internal const string ScheduledEndPassed = "scheduledEndPassed";
    const string Undercut = "undercut";
    const string EndingSoon = "endingSoon";
    static readonly TimeSpan _bandReadTimeout = TimeSpan.FromSeconds(15);

    public static ISubject<RelistWorklist> RelistWorklistInWorkspace(
        WorkspaceId workspaceId, IReadModels models, TimeProvider clock, MarketAnalyticsStore analytics) =>
        workspaceId is null || workspaceId == WorkspaceId.NotSet
            ? new BehaviorSubject<RelistWorklist>(Result([]))
            : OwnAuction.ObserveComparedListings(workspaceId, models, clock, includeEnded: true)
                .CombineLatest(AuctionOutcomeHistory.Evidence(workspaceId, models),
                    SellPreferences.SellPreferencesForWorkspace(workspaceId, models), (snapshot, evidence, preferences) =>
                    ReadBands(workspaceId, Rank(snapshot.Auctions, snapshot.Now),
                        () => AuctionOutcomeHistory.Select(evidence, new(null, null), snapshot.Now), models, analytics)
                    .SelectMany(result => Observable.FromAsync(async () => result with
                    {
                        Rows = await RelistPosting.Add(new(workspaceId, preferences.SingleOrDefault(), clock, snapshot.Now), result.Rows, models)
                    })))
                .Switch()
                .AsLiveQuery();

    static RelistWorklist Result(RelistEntry[] rows) =>
        new(rows, EndingSoonHoursThreshold, AuctionOutcomeHistory.Days, AuctionOutcomeHistory.Minimum);

    static RelistEntry[] Rank(IEnumerable<OwnAuction> auctions, DateTimeOffset now) =>
        [.. auctions.Select(auction => Candidate(auction, now)).OfType<RelistEntry>()
            .OrderByDescending(row => row.ValueAtRiskCopper)
            .ThenByDescending(row => row.ListingIsRecent)
            .ThenBy(row => row.Listing.ExpiresAt ?? DateTimeOffset.MaxValue)
            .ThenBy(row => row.Listing.CharacterName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.Listing.Key, StringComparer.Ordinal)];

    static RelistEntry? Candidate(OwnAuction auction, DateTimeOffset now)
    {
        var reason = ReasonFor(auction, now);
        if (reason is null) return null;

        var (listing, ask, _) = auction;
        var recent = listing.ObservedAt is { } at && AuctionComparisonRules.IsRecent(at, now);
        var unitAsk = ComparableAsk(ask, now);
        var canRank = recent && !listing.IsDemo && unitAsk is not null;
        var band = canRank && ask?.HistoryDepth is { IsWarmingUp: false } && listing.UnitBuyoutCopper is > 0
            ? ItemPriceBandHistory.BandOf(listing.UnitBuyoutCopper.Value, unitAsk)
            : null;
        return new(listing, ask, reason, recent, unitAsk is not null, canRank ? (decimal?)unitAsk * listing.Quantity : null, band, null);
    }

    static long? ComparableAsk(RetainedAsk? ask, DateTimeOffset now) =>
        ask is { UnitCopper: > 0 } && AuctionComparisonRules.IsReal(ask) && AuctionComparisonRules.IsRecent(ask.ObservedAt, now)
            ? ask.UnitCopper : null;

    internal static string? ReasonFor(OwnAuction auction, DateTimeOffset now) => auction.Listing.ExpiresAt switch
    {
        { } end when end <= now => ScheduledEndPassed,
        _ when auction.Comparison == AuctionComparison.Undercut => Undercut,
        { } end when end - now <= TimeSpan.FromHours(EndingSoonHoursThreshold) => EndingSoon,
        _ => null
    };

    static IObservable<RelistWorklist> ReadBands(
        WorkspaceId workspaceId, RelistEntry[] rows, Func<AuctionOutcomeHistory.OutcomeSelection> selectOutcomes, IReadModels models,
        MarketAnalyticsStore analytics)
    {
        if (!rows.Any(row => row.PriceBand is not null)) return Observable.Return(Result(rows));

        return Observable.FromAsync(() => WithBands(workspaceId, rows, selectOutcomes(), models, analytics))
            .Timeout(_bandReadTimeout)
            .Catch<RelistWorklist, TimeoutException>(_ => Observable.Return(Result(rows)));
    }

    static async Task<RelistWorklist> WithBands(
        WorkspaceId workspaceId, RelistEntry[] rows, AuctionOutcomeHistory.OutcomeSelection selection, IReadModels models,
        MarketAnalyticsStore analytics)
    {
        var counts = selection.Outcomes.ToLookup(outcome => outcome.Item.Id);
        var items = rows.Where(row => row.PriceBand is not null).Select(row => row.Listing.ItemId).Distinct()
            .Where(id => counts[id].Count() >= AuctionOutcomeHistory.Minimum).ToHashSet();
        var bands = await ItemPriceBandHistory.ForItems(workspaceId, items, selection, models, analytics);
        return Result([.. rows.Select(row => row.PriceBand is not null && bands.TryGetValue(row.Listing.ItemId, out var history)
            ? row with { Outcomes = history.FirstOrDefault(band => band.Band == row.PriceBand) }
            : row)]);
    }
}
