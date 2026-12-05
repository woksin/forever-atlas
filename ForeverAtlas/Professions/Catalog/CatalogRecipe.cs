using ForeverAtlas.Professions.Recipes.Observing;

namespace ForeverAtlas.Professions.Catalog;

/// <summary>
/// A recipe as a hyperedge from reagent quantities to one output. Skill thresholds mark where the recipe
/// turns yellow, green and grey; below <paramref name="YellowAt"/> it is orange.
/// </summary>
public record CatalogRecipe(
    int RecipeId,
    string Name,
    string ProfessionKey,
    int RequiredSkill,
    int YellowAt,
    int GreenAt,
    int GreyAt,
    IReadOnlyList<RecipeQuantity> Reagents,
    RecipeQuantity Output,
    long? TrainingCostCopper = null,
    string? CooldownGroup = null,
    int? CooldownHours = null)
{
    internal IReadOnlyList<KnownRecipeObservation> Observations { get; init; } = [];
    internal KnownRecipeObservation? LatestObservation => Observations.FirstOrDefault();
    internal bool IsObserved => Observations.Count > 0;
    internal bool HasKnownReagents => !IsObserved ||
        LatestObservation?.Recipe.Reagents is { } reagents && reagents.All(reagent => reagent is { ItemId: > 0, Count: > 0 });
}

public record RecipeQuantity(int ItemId, int Quantity)
{
    internal string? Name { get; init; }
}
