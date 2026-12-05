using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Economy.Pricing;

/// <summary>Observed NPC sell proceeds per unit, scoped by workspace, not by auction market.</summary>
public interface IVendorPriceLookup
{
    /// <summary>Items with no observed sell price are absent. This lookup never returns synthetic prices.</summary>
    Task<IReadOnlyDictionary<int, VendorFloorQuote>> GetQuotes(WorkspaceId workspaceId, IEnumerable<int> itemIds);
}
