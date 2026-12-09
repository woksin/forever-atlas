using System.Reactive.Linq;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.ItemCatalog.VendorFloor;

[ReadModel]
public record ObservedVendorFloor(string ItemName, VendorFloorQuote Quote)
{
    public static ISubject<IEnumerable<ObservedVendorFloor>> VendorFloorsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        Observe(workspaceId, models).AsLiveQuery();

    public static ISubject<IEnumerable<ObservedVendorFloor>> VendorFloorForItem(WorkspaceId workspaceId, ItemKey itemId, IReadModels models) =>
        ObserveItem(workspaceId, itemId?.Value ?? 0, models).AsLiveQuery();

    internal static IObservable<IEnumerable<ObservedVendorFloor>> ObserveItem(WorkspaceId workspaceId, int itemId, IReadModels models)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || itemId <= 0)
        {
            return Observable.Return<IEnumerable<ObservedVendorFloor>>([]);
        }

        var id = ItemInfoId.For(workspaceId, itemId);
        return models.Observe<ItemInfo>(item => item.WorkspaceId == workspaceId && item.Id == id)
            .Select(PricedItems);
    }

    internal static IObservable<IEnumerable<ObservedVendorFloor>> Observe(WorkspaceId workspaceId, IReadModels models) =>
        ItemInfo.ItemInfoInWorkspace(workspaceId, models).Select(PricedItems);

    internal static VendorFloorQuote? QuoteFor(ItemInfo? item) =>
        item?.Observation is { VendorSellCopper: { } copper } observation
            ? new(observation.ItemId, copper, observation.ObservedAt, "observed-item-catalog", IsFixture: false)
            : null;

    static IEnumerable<ObservedVendorFloor> PricedItems(IEnumerable<ItemInfo> items) =>
        [.. items.OrderBy(item => item.Observation.ItemId)
            .Select(item => QuoteFor(item) is { } quote ? new ObservedVendorFloor(item.Observation.Name, quote) : null)
            .OfType<ObservedVendorFloor>()];
}
