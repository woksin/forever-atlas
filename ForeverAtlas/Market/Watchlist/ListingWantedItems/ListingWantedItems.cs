using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Auctions.Monitoring;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist.ListingWantedItems;

public record WantedItem(CharacterId OwnerId, int ItemId, long? TargetCopper, string? Note)
{
    internal bool Matches(CharacterId ownerId, int itemId) => OwnerId == ownerId && ItemId == itemId;
}

/// <summary>Player intent only. Price and holdings evidence are read separately and never stored in a wanted entry.</summary>
[ReadModel]
public record WantedList(WorkspaceId Id, WantedItem[] Items)
{
    internal const int MaximumItems = 500;
    internal const int MaximumNoteLength = 160;
    internal const long MaximumTargetCopper = 9_007_199_254_740_991;

    internal bool IsFullFor(CharacterId ownerId, int itemId) =>
        Items.Length >= MaximumItems && !Items.Any(item => item.Matches(ownerId, itemId));

    public static WantedList Reduce(WantedItemSet set, WantedList? current, EventContext context)
    {
        var list = current ?? new WantedList(new(Guid.Parse(context.EventSourceId.Value)), []);
        return list with
        {
            Items = [.. list.Items.Where(item => !item.Matches(set.OwnerId, set.ItemId)), new(set.OwnerId, set.ItemId, set.TargetCopper, set.Note)]
        };
    }

    public static WantedList? Reduce(WantedItemRemoved removed, WantedList? current) => current is null ? null : current with
    {
        Items = [.. current.Items.Where(item => !item.Matches(removed.OwnerId, removed.ItemId))]
    };

    public static WantedList? Reduce(WorkspaceDeleted deleted, WantedList? current) => null;
}

[ReadModel]
public record WantedItemStatus(
    string Id, WorkspaceId WorkspaceId, WantedItem Wanted, string? OwnerName, bool OwnerIsActive, MarketKey? OwnerMarket,
    bool HeldObserved, DateTimeOffset? HeldObservedAt)
{
    public static ISubject<IEnumerable<WantedItemStatus>> WantedItemsInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
                models.Observe<WantedList>(list => list.Id == workspaceId),
                models.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
                (lists, roster) => Evaluate(workspaceId, lists.FirstOrDefault()?.Items ?? [], roster, clock.GetUtcNow()))
            .AsLiveQuery();

    static IEnumerable<WantedItemStatus> Evaluate(WorkspaceId workspaceId, WantedItem[] wanted, IEnumerable<CharacterDetail> roster, DateTimeOffset now)
    {
        var owners = roster.ToDictionary(character => character.Id);
        return [.. wanted.GroupBy(item => item.OwnerId).SelectMany(group => ForOwner(workspaceId, group, owners.GetValueOrDefault(group.Key), now))
            .OrderBy(row => row.OwnerName, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Wanted.ItemId).ThenBy(row => row.Id, StringComparer.Ordinal)];
    }

    static IEnumerable<WantedItemStatus> ForOwner(WorkspaceId workspaceId, IEnumerable<WantedItem> items, CharacterDetail? owner, DateTimeOffset now)
    {
        var active = owner is { RetiredAt: null } ? owner : null;
        var market = active is null ? null : OwnAuction.MarketOf(active);
        var held = active is null ? null : AccountSnapshot.HoldingsOf(active, now, cashOnDelivery: false)
            .Where(holding => holding.Location is InventoryLocation.Bags or InventoryLocation.Bank or InventoryLocation.Equipped)
            .ToLookup(holding => holding.ItemId, holding => holding.ObservedAt);
        return items.Select(item => new WantedItemStatus($"{item.OwnerId.Value:N}:{item.ItemId}", workspaceId, item,
            owner?.Name.Value, active is not null, market, held?.Contains(item.ItemId) == true, held?[item.ItemId].Max()));
    }
}
