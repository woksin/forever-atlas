using System.Reactive.Linq;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Market.ScanCoach.Checklist;

/// <summary>One page of the passive rescan checklist for a workspace and auction house.</summary>
[ReadModel]
public record ScanChecklistPage(WorkspaceId WorkspaceId, MarketKey MarketKey, int CadenceHours, int PageIndex, int PageCount,
    bool IsFixture, DateTimeOffset AsOf, ScanChecklistItem[] Rows)
{
    const int PageSize = 25;

    [NotAnExport("Live rescan checklist for the market screen, not a portable export.")]
    public static ISubject<IEnumerable<ScanChecklistPage>> ScanChecklistInMarket(
        WorkspaceId workspaceId, MarketKey marketKey, int cadenceHours, int pageIndex, IReadModels models, TimeProvider clock) =>
        (workspaceId is null || workspaceId == WorkspaceId.NotSet || marketKey is not { Value.Length: > 0 } || cadenceHours is < 1 or > 720
            ? Observable.Return<IEnumerable<ScanChecklistPage>>([])
            : models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted)
                .Select(rows => rows.SingleOrDefault()?.IsDemo).DistinctUntilChanged()
                .Select(demo => demo is { } isDemo && (isDemo || !AlertRules.IsFixtureMarket(marketKey))
                    ? Observe(workspaceId, marketKey, isDemo, cadenceHours, pageIndex, models, clock)
                    : Observable.Return<IEnumerable<ScanChecklistPage>>([])).Switch())
            .AsLiveQuery();

    static IObservable<IEnumerable<ScanChecklistPage>> Observe(WorkspaceId workspace, MarketKey market, bool isDemo,
        int cadenceHours, int pageIndex, IReadModels models, TimeProvider clock)
    {
        var fixture = AlertRules.IsFixtureMarket(market);
        var scans = fixture
            ? models.Observe<ItemSourceObservations>(row => row.MarketKey == market)
                .Select(rows => rows.ToDictionary(row => row.ItemId, row => row.Sources))
            : models.Observe<WorkspaceItemScan>(row => row.WorkspaceId == workspace && row.MarketKey == market)
                .Select(rows => rows.ToDictionary(row => row.ItemId, row => row.Sources));
        var stock = models.Observe<CharacterDetail>(row => row.WorkspaceId == workspace && row.IsDemo == isDemo)
            .CombineLatest(models.Observe<CharacterOutgoingMail>(row => row.WorkspaceId == workspace),
                (roster, sends) => new ChecklistStock(market, roster, sends));
        var watched = models.Observe<WatchlistEntry>(row => row.WorkspaceId == workspace && row.MarketKey == market)
            .Select(rows => rows.Select(row => row.ItemId).ToHashSet());

        // Time passing can make an item due without any new events. This only recomputes the open view.
        return Observable.CombineLatest(scans, stock, watched, Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (history, holdings, watchlist, _) =>
            {
                var now = clock.GetUtcNow();
                var rows = new ChecklistRows(history, holdings, watchlist).Due(now, TimeSpan.FromHours(cadenceHours), fixture);
                var pages = (rows.Length + PageSize - 1) / PageSize;
                var index = Math.Clamp(pageIndex, 0, Math.Max(0, pages - 1));
                return (IEnumerable<ScanChecklistPage>)[new(workspace, market, cadenceHours, index, pages,
                    fixture, now, [.. rows.Skip(index * PageSize).Take(PageSize)])];
            });
    }
}

public record ScanChecklistItem(int ItemId, bool IsWatched, bool IsStocked, DateTimeOffset? LastScanAt, string? ScanProvider, bool IsScanDay,
    PriceHistoryDepth HistoryDepth, long? PricedQuantity, DateTimeOffset? StockObservedAt, long? ValueAtStakeCopper);
