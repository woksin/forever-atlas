using ForeverAtlas.Professions.Recipes.Observing;

namespace ForeverAtlas.Professions.Catalog;

public interface IRecipeLookup
{
    CatalogRecipe? Find(int recipeId);

    IEnumerable<CatalogRecipe> Producing(int itemId);
}

/// <summary>
/// Workspace recipe union. One observation supplies the facts; other owners supply provenance, not replacement fields.
/// </summary>
internal sealed class RecipeLookup : IRecipeLookup
{
    internal static readonly RecipeLookup Fixtures = new([], new HashSet<string>(StringComparer.Ordinal));

    readonly Dictionary<int, CatalogRecipe> _byId;
    readonly ILookup<int, CatalogRecipe> _byOutput;

    internal RecipeLookup(IEnumerable<KnownRecipeObservation> observations, IReadOnlySet<string> cooldownGroups)
    {
        var observed = ObservedRecipeCatalog.Union(observations)
            .Select(entry => From(entry, cooldownGroups))
            .GroupBy(recipe => recipe.RecipeId)
            // Never resolve an ambiguous Int32 planner id to an arbitrary recipe.
            .Where(group => group.Count() == 1)
            .Select(group => group.Single())
            .ToArray();
        var byProfessionAndOutput = observed.Where(recipe => recipe.Output.ItemId > 0)
            .ToLookup(recipe => (recipe.ProfessionKey, recipe.Output.ItemId));
        var aliases = SyntheticCatalog.Recipes
            .Select(fixture => (Fixture: fixture, Matches: byProfessionAndOutput[(fixture.ProfessionKey, fixture.Output.ItemId)]))
            .Where(entry => entry.Matches.Count() == 1)
            .ToDictionary(entry => entry.Fixture.RecipeId, entry => entry.Matches.Single());
        Recipes = [.. observed, .. SyntheticCatalog.Recipes.Where(recipe => !aliases.ContainsKey(recipe.RecipeId))];
        _byId = Recipes.ToDictionary(recipe => recipe.RecipeId);
        foreach (var (id, recipe) in aliases)
        {
            _byId.Add(id, recipe);
        }

        _byOutput = Recipes.Where(recipe => recipe.Output is { ItemId: > 0, Quantity: > 0 }).ToLookup(recipe => recipe.Output.ItemId);
    }

    internal IReadOnlyList<CatalogRecipe> Recipes { get; }

    internal IEnumerable<int> ObservedItems => Recipes.Where(recipe => recipe.IsObserved)
        .SelectMany(recipe => recipe.Reagents.Select(reagent => reagent.ItemId).Append(recipe.Output.ItemId)).Where(id => id > 0);

    public CatalogRecipe? Find(int recipeId) => _byId.GetValueOrDefault(recipeId);

    public IEnumerable<CatalogRecipe> Producing(int itemId) => _byOutput[itemId];

    static CatalogRecipe From(ObservedRecipeCatalog entry, IReadOnlySet<string> cooldownGroups)
    {
        var latest = entry.Latest;
        var recipe = latest.Recipe;
        var id = ObservedRecipeIdentity.CatalogId(latest.ProfessionKey, recipe);
        var group = ObservedRecipeIdentity.CooldownGroup(id);
        return new CatalogRecipe(
            id, recipe.Name ?? $"Recipe #{recipe.RecipeId}", latest.ProfessionKey, 0, 0, 0, 0,
            [.. (recipe.Reagents ?? []).Where(reagent => reagent is { ItemId: > 0, Count: > 0 })
                .GroupBy(reagent => reagent.ItemId!.Value)
                .Select(rows => new RecipeQuantity(rows.Key, rows.Sum(reagent => reagent.Count!.Value))
                {
                    Name = rows.FirstOrDefault(reagent => reagent.Name is not null)?.Name
                })],
            new(recipe.OutputItemId ?? 0, recipe.MinMade ?? 0),
            CooldownGroup: cooldownGroups.Contains(group) ? group : null)
        {
            Observations = entry.Observations
        };
    }
}
