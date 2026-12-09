namespace ForeverAtlas.Market;

/// <summary>
/// Item categories the screener groups by. A provider category outside this set is recorded as <see cref="Other"/>.
/// </summary>
public static class ItemCategories
{
    public const string Material = "material";
    public const string Consumable = "consumable";
    public const string Gear = "gear";
    public const string Recipe = "recipe";
    public const string Other = "other";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Material, Consumable, Gear, Recipe, Other };

    public static string Normalize(string? category) =>
        category is not null && All.Contains(category.Trim().ToLowerInvariant()) ? category.Trim().ToLowerInvariant() : Other;
}
