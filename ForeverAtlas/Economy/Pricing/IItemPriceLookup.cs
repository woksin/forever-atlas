using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Economy.Pricing;

public interface IItemPriceLookup
{
    Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetQuotes(string marketKey, IEnumerable<int> itemIds);

    /// <summary>Looks up prices for a workspace-aware consumer. Providers without a workspace policy retain their current behavior.</summary>
    Task<IReadOnlyDictionary<int, ItemPriceQuote>> GetQuotes(string marketKey, IEnumerable<int> itemIds, WorkspaceId workspaceId) =>
        GetQuotes(marketKey, itemIds);
}
