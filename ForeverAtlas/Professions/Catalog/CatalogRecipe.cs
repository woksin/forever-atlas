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
    int? CooldownHours = null);

public record RecipeQuantity(int ItemId, int Quantity);
