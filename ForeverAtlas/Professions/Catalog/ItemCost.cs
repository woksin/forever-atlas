namespace ForeverAtlas.Professions.Catalog;

/// <summary>
/// The cheapest known unit cost of an item and how it is obtained. <see cref="ViaRecipeId"/> is set when crafting wins.
/// </summary>
public record ItemCost(decimal? UnitCopper, string Basis, int? ViaRecipeId = null)
{
    public static readonly ItemCost Unknown = new(null, PriceBasis.Unknown);
}
