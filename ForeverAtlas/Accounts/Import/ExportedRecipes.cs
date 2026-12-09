using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

public record ExportedRecipes(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    ExportedRecipeBook[] Books)
{
    public const int MaximumBooks = 8;
    public const int MaximumRecipes = 320;
    public const int MaximumReagents = 32;

    internal bool IsValid() => Version is 1 or 2 && Completeness == SectionCompleteness.Partial &&
        Books is { Length: <= MaximumBooks } && Books.All(book => book is not null && book.IsValid());
}

public record ExportedRecipeBook(
    string ProfessionKey, string? Name, DateTimeOffset ObservedAt, int? Rank, int? MaxRank, ObservedRecipe[] Recipes)
{
    internal bool IsValid() => RecipeExportText.IsValid(ProfessionKey, 112) && RecipeExportText.IsOptional(Name, 96) &&
        ObservedAt != default && Rank is null or >= 0 && MaxRank is null or > 0 &&
        Recipes is { Length: <= ExportedRecipes.MaximumRecipes } && Recipes.All(recipe => recipe is not null && recipe.IsValid(ObservedAt));
}

public record ObservedRecipe(
    int? RecipeId, string? Name, int? OutputItemId, int? MinMade, int? MaxMade, string? Difficulty,
    ObservedReagent[]? Reagents, DateTimeOffset? ReadyAt)
{
    internal string Key => KeyOf(RecipeId, Name);

    internal static string KeyOf(int? recipeId, string? name) =>
        recipeId is { } id ? FormattableString.Invariant($"id:{id}") : $"name:{name!.Trim().ToUpperInvariant()}";

    internal bool IsValid(DateTimeOffset observedAt) => RecipeId is null or > 0 && (RecipeId.HasValue || Name is not null) &&
        RecipeExportText.IsOptional(Name, 192) && HasValidOutput() && HasValidReagents() &&
        Difficulty is null or "orange" or "yellow" or "green" or "grey" && (ReadyAt is null || ReadyAt >= observedAt);

    bool HasValidOutput() => OutputItemId is null or > 0 && MinMade is null or > 0 and <= 1000 &&
        MaxMade is null or > 0 and <= 1000 && !(MaxMade < MinMade);

    bool HasValidReagents() => Reagents is null ||
        (Reagents.Length <= ExportedRecipes.MaximumReagents && Reagents.All(reagent => reagent is not null && reagent.IsValid()));
}

public record ObservedReagent(int? ItemId, int? Count, string? Name)
{
    internal bool IsValid() => ItemId is null or > 0 && Count is null or > 0 and <= 1000 && RecipeExportText.IsOptional(Name, 192);
}

static class RecipeExportText
{
    internal static bool IsValid(string? value, int max) => value is { Length: > 0 } && value.Length <= max &&
        !string.IsNullOrWhiteSpace(value) && !value.Contains('|') && !value.Any(char.IsControl);

    internal static bool IsOptional(string? value, int max) => value is null || IsValid(value, max);
}
