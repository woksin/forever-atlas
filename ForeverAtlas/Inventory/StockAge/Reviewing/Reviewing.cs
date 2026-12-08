using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;

using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Selling.PriceBands;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.StockAge.Reviewing;

/// <summary>One value-ranked page of last-observed stock in the workspace.</summary>
[ReadModel]
public record StockAgeOverview(WorkspaceId WorkspaceId, bool IsDemo, int Offset, int Total, StockAgeRow[] Rows)
{
    const int PageSize = 50;

    public static ISubject<IEnumerable<StockAgeOverview>> StockAgeForWorkspace(WorkspaceId workspaceId, int offset, IReadModels models, TimeProvider clock) =>
        (workspaceId is null || workspaceId == WorkspaceId.NotSet
            ? Observable.Return<IEnumerable<StockAgeOverview>>([])
            : models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId && !workspace.IsDeleted)
                .Select(workspaces => workspaces.FirstOrDefault()).DistinctUntilChanged(workspace => workspace?.IsDemo)
                .Select(workspace => workspace is null ? Observable.Return<IEnumerable<StockAgeOverview>>([])
                    : ObserveStock(workspace, Math.Max(0, offset) / PageSize * PageSize, models, clock)).Switch())
            .AsLiveQuery();

    static IObservable<IEnumerable<StockAgeOverview>> ObserveStock(WorkspaceContents workspace, int offset, IReadModels models, TimeProvider clock)
    {
        var id = workspace.Id;
        var roster = models.Observe<CharacterDetail>(row => row.WorkspaceId == id && row.IsDemo == workspace.IsDemo)
            .Select(characters => characters.ToArray());
        return roster.Publish(characters => Observable.CombineLatest(
            characters,
            models.Observe<StockAgeHistory>(row => row.WorkspaceId == id),
            models.Observe<CharacterOutgoingMail>(row => row.WorkspaceId == id),
            workspace.IsDemo ? Observable.Return(Array.Empty<ItemPrice>()) : characters.Select(MarketItems)
                .DistinctUntilChanged(EqualityComparer<(MarketKey Market, int ItemId)[]>.Create((previous, next) => previous.SequenceEqual(next)))
                .Select(items => ObservePrices(items, models)).Switch(),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (members, history, outgoing, prices, _) => Page(workspace, offset,
                StockAgeRows.From(members, history, outgoing, prices, clock.GetUtcNow()))));
    }

    static (MarketKey Market, int ItemId)[] MarketItems(CharacterDetail[] roster) => [.. LinkedObservations.Active(roster)
        .SelectMany(character => OwnAuction.MarketOf(character) is { } market
            ? StockAgeRows.PriceableItems(character).Select(itemId => (Market: market, ItemId: itemId)) : [])
        .Distinct().OrderBy(key => key.Market.Value, StringComparer.Ordinal).ThenBy(key => key.ItemId)];

    static IObservable<ItemPrice[]> ObservePrices((MarketKey Market, int ItemId)[] items, IReadModels models) => items.Length == 0
        ? Observable.Return(Array.Empty<ItemPrice>())
        : Observable.CombineLatest(items.GroupBy(item => item.Market).Select(group =>
        {
            var market = group.Key;
            var ids = group.Select(item => item.ItemId).ToArray();
            return models.Observe<ItemPrice>(price => price.MarketKey == market && ids.Contains(price.ItemId) && !price.IsFixture)
                .OrUnavailable().Select(rows => rows ?? []);
        })).Select(houses => houses.SelectMany(prices => prices).ToArray());

    static IEnumerable<StockAgeOverview> Page(WorkspaceContents workspace, int offset, StockAgeRow[] rows)
    {
        var lastPage = Math.Max(0, rows.Length - 1) / PageSize * PageSize;
        offset = Math.Min(offset, lastPage);
        return [new(workspace.Id, workspace.IsDemo, offset, rows.Length, [.. rows.Skip(offset).Take(PageSize)])];
    }
}

public record StockAgeRow(CharacterId CharacterId, string CharacterName, int ItemId, string? ItemName, string Location,
    long Quantity, string Knowledge, bool IsPartial, string? Source, DateTimeOffset? ObservedAt, long? UnchangedHours, StockAgeValue? Estimate);

public record StockAgeValue(long TotalCopper, long UnitCopper, long PricedQuantity, string Market, string Provider, DateTimeOffset ObservedAt);

/// <summary>A recent slice of actually seen buyouts for one character and item; disappearing is not a sale.</summary>
[ReadModel]
public record StockAgeListings(WorkspaceId WorkspaceId, CharacterId CharacterId, int ItemId, SeenListing[] Listings)
{
    public static ISubject<IEnumerable<StockAgeListings>> StockAgeListingsForItem(
        WorkspaceId workspaceId, CharacterId characterId, ItemKey itemId, IReadModels models, TimeProvider clock) =>
        (workspaceId is null || workspaceId == WorkspaceId.NotSet || characterId is null || itemId is null or { Value: <= 0 }
            ? Observable.Return<IEnumerable<StockAgeListings>>([])
            : models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted && !row.IsDemo)
                .Select(workspaces => workspaces.Any()).DistinctUntilChanged()
                .Select(active => active ? ObserveListings(workspaceId, characterId, itemId.Value, models, clock)
                    : Observable.Return<IEnumerable<StockAgeListings>>([])).Switch())
            .AsLiveQuery();

    static IObservable<IEnumerable<StockAgeListings>> ObserveListings(WorkspaceId workspaceId, CharacterId characterId, int itemId,
        IReadModels models, TimeProvider clock) => models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && !row.IsDemo &&
            (row.Id == characterId || row.LinkedInto == characterId))
        .Select(roster =>
        {
            var rows = roster.ToArray();
            return rows.Any(row => row.Id == characterId && row.RetiredAt == null) ? LinkedObservations.Members(characterId, rows) : [];
        })
        .DistinctUntilChanged(EqualityComparer<CharacterId[]>.Create((previous, next) => previous.SequenceEqual(next)))
        .Select(ids => ids.Length == 0 ? Observable.Return<IEnumerable<StockAgeListings>>([])
            : models.Observe<ObservedListingLog>(log => log.WorkspaceId == workspaceId && !log.IsSample && ids.Contains(log.Id))
                .Select(logs => Recent(workspaceId, characterId, itemId, logs, clock.GetUtcNow()))).Switch();

    static IEnumerable<StockAgeListings> Recent(WorkspaceId workspaceId, CharacterId characterId, int itemId,
        IEnumerable<ObservedListingLog> logs, DateTimeOffset now) =>
        [new(workspaceId, characterId, itemId, [.. logs.SelectMany(log => log.Listings)
            .Where(listing => listing.ItemId == itemId && listing.LastSeenAt <= now)
            .OrderByDescending(listing => listing.LastSeenAt).ThenBy(listing => listing.AuctionId)
            .DistinctBy(listing => listing.AuctionId).Take(10)])];
}
