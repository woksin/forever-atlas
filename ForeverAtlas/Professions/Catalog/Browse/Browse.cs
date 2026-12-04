namespace ForeverAtlas.Professions.Catalog.Browse;

/// <summary>
/// The recipe catalog as the screens show it, with its version and fixture notice.
/// </summary>
[ReadModel]
public record RecipeCatalog(
    string Version,
    bool IsFixture,
    string Notice,
    IEnumerable<CatalogRecipeRow> Recipes,
    IEnumerable<CatalogItemRow> Items)
{
    public static RecipeCatalog CurrentCatalog() => new(
        SyntheticCatalog.Version,
        true,
        SyntheticCatalog.Notice,
        [.. SyntheticCatalog.Recipes.Select(recipe => new CatalogRecipeRow(
            recipe.RecipeId, recipe.Name, recipe.ProfessionKey, recipe.RequiredSkill, recipe.YellowAt, recipe.GreenAt, recipe.GreyAt,
            [.. recipe.Reagents.Select(reagent => new CatalogQuantity(reagent.ItemId, SyntheticCatalog.ItemLabel(reagent.ItemId), reagent.Quantity))],
            recipe.Output.ItemId, SyntheticCatalog.ItemLabel(recipe.Output.ItemId), recipe.Output.Quantity,
            recipe.TrainingCostCopper, recipe.CooldownGroup, recipe.CooldownHours))],
        [.. SyntheticCatalog.Items.Select(item => new CatalogItemRow(
            item.ItemId, item.Name, item.VendorBuyCopper, item.VendorSellCopper, item.IsTradeable, item.IsDisenchantable,
            item.Disenchant?.RequiredEnchantingSkill,
            [.. (item.Disenchant?.Outcomes ?? []).Select(outcome => new CatalogDisenchantOutcome(
                outcome.ItemId, SyntheticCatalog.ItemLabel(outcome.ItemId), outcome.Probability, outcome.AverageQuantity))]))]);
}

public record CatalogRecipeRow(
    int RecipeId,
    string Name,
    string ProfessionKey,
    int RequiredSkill,
    int YellowAt,
    int GreenAt,
    int GreyAt,
    IEnumerable<CatalogQuantity> Reagents,
    int OutputItemId,
    string OutputName,
    int OutputQuantity,
    long? TrainingCostCopper,
    string? CooldownGroup,
    int? CooldownHours);

public record CatalogQuantity(int ItemId, string Name, int Quantity);

/// <summary>
/// A disenchantable item without outcomes has an unknown outcome distribution.
/// </summary>
public record CatalogItemRow(
    int ItemId,
    string Name,
    long? VendorBuyCopper,
    long? VendorSellCopper,
    bool IsTradeable,
    bool IsDisenchantable,
    int? RequiredEnchantingSkill,
    IEnumerable<CatalogDisenchantOutcome> DisenchantOutcomes);

public record CatalogDisenchantOutcome(int ItemId, string Name, decimal Probability, decimal AverageQuantity);
