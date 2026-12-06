using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Professions.Matrix;

namespace ForeverAtlas.Professions.Recipes.Bands;

internal static class ObservedSkillBands
{
    internal static RecipeBandScan? AtCurrentSkill(
        RecipeDifficultyBands? bands, EffectiveProfession profession, string? build, DateTimeOffset now) =>
        bands?.Scans.FirstOrDefault(scan => ProfessionKeys.ForRecipeCatalog(scan.ProfessionKey) == profession.ProfessionKey &&
            scan.Skill == profession.Skill && scan.ObservedAt <= now && now - scan.ObservedAt <= TimeSpan.FromDays(7) &&
            (scan.Build is null || build is null || string.Equals(scan.Build, build, StringComparison.Ordinal)));

    internal static IReadOnlyDictionary<int, string> Match(RecipeBandScan? scan, CharacterId characterId, IEnumerable<CatalogRecipe> catalog)
    {
        var matches = new Dictionary<int, string>();
        if (scan is null) return matches;

        var readings = scan.Readings.GroupBy(reading => reading.Key)
            .Where(rows => rows.Select(reading => reading.Color).Distinct().Count() == 1)
            .ToDictionary(rows => rows.Key, rows => rows.First().Color);
        foreach (var recipe in catalog)
        {
            var own = recipe.Observations.FirstOrDefault(observation => observation.CharacterId == characterId);
            if (own is not null && readings.TryGetValue(own.Recipe.Key, out var color))
                matches.Add(recipe.RecipeId, color);
        }
        return matches;
    }

    // Planning weights, not probabilities measured on Forever. A single reading cannot give band edges.
    internal static decimal EstimatedChance(string color) => color switch
    {
        SkillColor.Orange => 1m,
        SkillColor.Yellow => .75m,
        SkillColor.Green => .25m,
        _ => 0m
    };
}
