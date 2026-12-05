using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;

namespace ForeverAtlas.Market.Deals.Finding;

/// <summary>
/// The recipes a character of the workspace is recorded as knowing. Outside a demo workspace a recipe also has to be
/// observed in a profession scan, so a synthetic catalog recipe never prices a real deal.
/// </summary>
internal sealed class KnownRecipes(RecipeLookup catalog, IReadOnlyList<EffectiveProfession> professions, bool demoWorkspace) : IRecipeLookup
{
    internal IEnumerable<CatalogRecipe> All => catalog.Recipes.Where(IsKnown);

    public CatalogRecipe? Find(int recipeId) => catalog.Find(recipeId) is { } recipe && IsKnown(recipe) ? recipe : null;

    public IEnumerable<CatalogRecipe> Producing(int itemId) => catalog.Producing(itemId).Where(IsKnown);

    internal string[] KnownBy(CatalogRecipe recipe) =>
        [.. professions.Where(profession => profession.Knows(recipe.RecipeId)).Select(profession => profession.CharacterName).Distinct().Order(StringComparer.Ordinal)];

    bool IsKnown(CatalogRecipe recipe) =>
        (demoWorkspace || recipe.IsObserved) && professions.Any(profession => profession.Knows(recipe.RecipeId));
}
