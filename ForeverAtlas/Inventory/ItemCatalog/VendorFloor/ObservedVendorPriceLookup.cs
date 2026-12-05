using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.ItemCatalog.VendorFloor;

public class ObservedVendorPriceLookup(IReadModels models) : IVendorPriceLookup
{
    public async Task<IReadOnlyDictionary<int, VendorFloorQuote>> GetQuotes(WorkspaceId workspaceId, IEnumerable<int> itemIds)
    {
        var quotes = new Dictionary<int, VendorFloorQuote>();
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
        {
            return quotes;
        }

        foreach (var itemId in itemIds.Where(id => id > 0).Distinct())
        {
            var item = await models.GetInstanceById<ItemInfo>(ItemInfoId.For(workspaceId, itemId).Value);
            if (item?.WorkspaceId == workspaceId && ObservedVendorFloor.QuoteFor(item) is { } quote && quote.ItemId == itemId)
            {
                quotes.Add(itemId, quote);
            }
        }

        return quotes;
    }
}
