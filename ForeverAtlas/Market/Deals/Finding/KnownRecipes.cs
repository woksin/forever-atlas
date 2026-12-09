using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;

namespace ForeverAtlas.Market.Deals.Finding;

/// <summary>
/// The recipes a character of the workspace is recorded as knowing. Outside a demo workspace a recipe also has to be
/// observed in a profession scan, so a synthetic catalog recipe never prices a real deal.
/// </summary>
internal sealed class KnownRecipes(RecipeLookup catalog, IReadOnlyList<EffectiveProfession> professions, bool demoWorkspace)
{
    internal IEnumerable<CatalogRecipe> All => catalog.Recipes.Where(recipe =>
        (demoWorkspace || recipe.IsObserved) && recipe.Output is { ItemId: > 0, Quantity: > 0 }
        && recipe.HasKnownReagents && recipe.Reagents.Count > 0 && professions.Any(profession => profession.Knows(recipe.RecipeId)));

    internal string[] KnownBy(CatalogRecipe recipe) =>
        [.. professions.Where(profession => profession.Knows(recipe.RecipeId)).Select(profession => profession.CharacterName).Distinct().Order(StringComparer.Ordinal)];
}
