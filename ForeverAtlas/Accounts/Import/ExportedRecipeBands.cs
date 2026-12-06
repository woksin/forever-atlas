using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// Partial difficulty readings from the character's open profession window, not measured skill-up probabilities.
/// </summary>
public record ExportedRecipeBands(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    RecipeBandScan[] Scans)
{
    public const int CurrentVersion = 1;

    internal bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        Scans is { Length: > 0 and <= ExportedRecipes.MaximumBooks } && Scans.All(scan => scan is not null && scan.IsValid());
}

public record RecipeBandScan(string ProfessionKey, int Skill, DateTimeOffset ObservedAt, string? Build, RecipeBandReading[] Readings)
{
    internal bool IsValid() => RecipeExportText.IsValid(ProfessionKey, 112) && Skill >= 0 && ObservedAt != default &&
        RecipeExportText.IsOptional(Build, 67) && Readings is { Length: > 0 and <= ExportedRecipes.MaximumRecipes } &&
        Readings.All(reading => reading is not null && reading.IsValid());
}

public record RecipeBandReading(int? RecipeId, string? Name, string Color)
{
    internal string Key => ObservedRecipe.KeyOf(RecipeId, Name);

    internal bool IsValid() => RecipeId is null or > 0 && (RecipeId.HasValue || Name is not null) &&
        RecipeExportText.IsOptional(Name, 192) && Color is "orange" or "yellow" or "green" or "grey";
}
