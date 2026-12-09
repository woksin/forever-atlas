using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Professions.Matrix.Overview;

/// <summary>
/// The account-wide profession matrix: skill per character and profession, recipes by difficulty colour and cooldown readiness.
/// </summary>
[ReadModel]
public record ProfessionMatrix(
    bool IsDemo,
    string CatalogVersion,
    string CatalogNotice,
    string ChanceModel,
    IEnumerable<string> ProfessionKeys,
    IEnumerable<MatrixCharacter> Characters,
    IEnumerable<MatrixRecipe> Recipes,
    IEnumerable<MatrixCooldown> Cooldowns)
{
    public static async Task<ProfessionMatrix> MatrixForWorkspace(WorkspaceId workspaceId, IReadModels rm, AccountSnapshots snapshots) =>
        await Build(workspaceId, rm, await snapshots.Read(workspaceId, rm));

    internal static async Task<ProfessionMatrix> Build(WorkspaceId workspaceId, IReadModels rm, AccountSnapshot snapshot)
    {
        var state = await ProfessionState.Load(workspaceId, snapshot, rm);
        var legacyKeys = snapshot.Characters.Any(character => character.ProfessionSkillLines is null) ? SyntheticCatalog.ProfessionKeys : [];
        var keys = legacyKeys.Union(state.Professions.Select(profession => profession.ProfessionKey)).Order(StringComparer.Ordinal);
        var characters = snapshot.Characters.Select(character => new MatrixCharacter(
            character.Id,
            character.Name.Value,
            character.ProfessionSkillLines?.Completeness ?? character.Professions?.Completeness ?? SectionCompleteness.Unknown,
            character.ProfessionSkillLines?.ObservedAt ?? character.Professions?.ObservedAt,
            [.. state.Professions.Where(profession => profession.CharacterId == character.Id).Select(profession => ProfessionFrom(profession, state.Catalog))]));
        return new(
            snapshot.IsDemo, SyntheticCatalog.Version, SyntheticCatalog.Notice, SkillColor.ChanceModel,
            [.. keys], [.. characters], [.. state.Professions.SelectMany(profession => RecipesOf(profession, state.Catalog))], [.. CooldownsOf(state, snapshot.Now)]);
    }

    static MatrixProfession ProfessionFrom(EffectiveProfession profession, RecipeLookup lookup)
    {
        var catalog = lookup.Recipes.Where(recipe => recipe.ProfessionKey == profession.ProfessionKey).ToArray();
        return new MatrixProfession(
            profession.ProfessionKey, profession.Skill, profession.MaxSkill, profession.Source, profession.RecordedAt, profession.Knowledge,
            catalog.Count(recipe => profession.Knows(recipe.RecipeId)), catalog.Length)
        {
            IsSkillKnown = profession.SkillKnown
        };
    }

    static IEnumerable<MatrixRecipe> RecipesOf(EffectiveProfession profession, RecipeLookup lookup) =>
        lookup.Recipes.Where(recipe => recipe.ProfessionKey == profession.ProfessionKey).Select(recipe =>
        {
            var observation = recipe.Observations.FirstOrDefault(row => row.CharacterId == profession.CharacterId);
            return new MatrixRecipe(
                profession.CharacterId, profession.CharacterName, profession.ProfessionKey, recipe.RecipeId, recipe.Name,
                profession.Knows(recipe.RecipeId), recipe.IsObserved ? observation?.Recipe.Difficulty ?? "unknown" : SkillColor.Of(recipe, profession.Skill),
                recipe.IsObserved ? 0 : SkillColor.Chance(recipe, profession.Skill),
                recipe.RequiredSkill, recipe.YellowAt, recipe.GreenAt, recipe.GreyAt, recipe.TrainingCostCopper, recipe.CooldownGroup)
            {
                CatalogSource = recipe.IsObserved ? "observed" : "synthetic",
                ObservedAt = observation?.ObservedAt
            };
        });

    static IEnumerable<MatrixCooldown> CooldownsOf(ProfessionState state, DateTimeOffset now)
    {
        foreach (var profession in state.Professions)
        {
            var groups = state.Catalog.Recipes.Where(recipe => recipe.ProfessionKey == profession.ProfessionKey)
                .Where(recipe => recipe.CooldownGroup is not null && profession.Knows(recipe.RecipeId))
                .GroupBy(recipe => recipe.CooldownGroup!);
            foreach (var group in groups)
            {
                var cooldown = state.CooldownOf(profession.CharacterId, group.Key);
                yield return new MatrixCooldown(
                    profession.CharacterId, profession.CharacterName, profession.ProfessionKey, group.Key, group.Max(recipe => recipe.CooldownHours),
                    cooldown?.ReadyAt, cooldown?.RecordedAt, state.CooldownStatus(profession.CharacterId, group.Key, now),
                    [.. group.Select(recipe => recipe.Name)])
                {
                    Source = cooldown?.Source
                };
            }
        }
    }
}

public record MatrixCharacter(
    CharacterId CharacterId,
    string CharacterName,
    SectionCompleteness ImportCompleteness,
    DateTimeOffset? ImportObservedAt,
    IEnumerable<MatrixProfession> Professions);

public record MatrixProfession(
    string ProfessionKey,
    int Skill,
    int? MaxSkill,
    string Source,
    DateTimeOffset? RecordedAt,
    string Knowledge,
    int KnownRecipeCount,
    int CatalogRecipeCount)
{
    public bool IsSkillKnown { get; init; } = true;
}

public record MatrixRecipe(
    CharacterId CharacterId,
    string CharacterName,
    string ProfessionKey,
    int RecipeId,
    string RecipeName,
    bool IsKnown,
    string Color,
    decimal SkillUpChance,
    int RequiredSkill,
    int YellowAt,
    int GreenAt,
    int GreyAt,
    long? TrainingCostCopper,
    string? CooldownGroup)
{
    public string CatalogSource { get; init; } = "synthetic";
    public DateTimeOffset? ObservedAt { get; init; }
}

/// <summary>
/// Readiness of one cooldown group for one character. All recipes of a group share one cooldown.
/// </summary>
public record MatrixCooldown(
    CharacterId CharacterId,
    string CharacterName,
    string ProfessionKey,
    string CooldownGroup,
    int? CooldownHours,
    DateTimeOffset? ReadyAt,
    DateTimeOffset? RecordedAt,
    string Status,
    IEnumerable<string> Recipes)
{
    public string? Source { get; init; }
}
