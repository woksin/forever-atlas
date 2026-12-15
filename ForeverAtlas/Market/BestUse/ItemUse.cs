namespace ForeverAtlas.Market.BestUse;

/// <summary>
/// One way to use a held item. <see cref="UnitCopper"/> is integer copper per unit of the held item, or null when the use has no
/// observed data source (or no copper value, as for a goal); <see cref="Unavailable"/> then says why. <see cref="Basis"/> is a
/// one-line account of what the value rests on. Nothing is estimated where nothing was observed.
/// </summary>
/// <param name="Kind">One of <see cref="ItemUseKinds"/>.</param>
/// <param name="RecipeId">The recipe a craft use runs, otherwise null.</param>
/// <param name="OutputItemId">The item a craft use makes, otherwise null.</param>
public record ItemUse(
    string Kind, long? UnitCopper, long? TotalCopper, string Basis, string? Unavailable, bool IsFixture,
    int? RecipeId = null, string? RecipeName = null, int? OutputItemId = null);

public static class ItemUseKinds
{
    public const string Sell = "sell";
    public const string Vendor = "vendor";
    public const string Craft = "craft";
    public const string Goal = "goal";
}
