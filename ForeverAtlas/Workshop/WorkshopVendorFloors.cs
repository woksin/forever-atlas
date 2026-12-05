using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workshop;

internal static class WorkshopVendorFloors
{
    internal static async Task<IReadOnlyDictionary<int, VendorFloorQuote>> Load(
        WorkspaceId workspaceId, IEnumerable<int> itemIds, IReadModels models, IVendorPriceLookup vendorPrices)
    {
        if (workspaceId is null || await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false } workspace)
        {
            return new Dictionary<int, VendorFloorQuote>();
        }

        return workspace.IsDemo
            ? FixturesFor(itemIds)
            : await vendorPrices.GetQuotes(workspaceId, itemIds);
    }

    internal static IReadOnlyDictionary<int, VendorFloorQuote> FixturesFor(IEnumerable<int> itemIds) =>
        itemIds.Distinct().Select(FixtureFor).OfType<VendorFloorQuote>().ToDictionary(quote => quote.ItemId);

    internal static VendorFloorQuote? FixtureFor(int itemId) => SyntheticCatalog.Item(itemId)?.VendorSellCopper is { } copper
        ? new(itemId, copper, null, SyntheticCatalog.Version, IsFixture: true)
        : null;
}
