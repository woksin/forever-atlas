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
    public static async Task<ProfessionMatrix> MatrixForWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock)
    {
        var snapshot = await AccountSnapshot.Load(workspaceId, rm, clock);
        var state = await ProfessionState.Load(workspaceId, snapshot, rm);
        var keys = SyntheticCatalog.ProfessionKeys.Union(state.Professions.Select(profession => profession.ProfessionKey)).Order(StringComparer.Ordinal);
        var characters = snapshot.Characters.Select(character => new MatrixCharacter(
            character.Id,
            character.Name.Value,
            character.Professions?.Completeness ?? SectionCompleteness.Unknown,
            character.Professions?.ObservedAt,
            [.. state.Professions.Where(profession => profession.CharacterId == character.Id).Select(ProfessionFrom)]));
        return new(
            snapshot.IsDemo, SyntheticCatalog.Version, SyntheticCatalog.Notice, SkillColor.ChanceModel,
            [.. keys], [.. characters], [.. state.Professions.SelectMany(RecipesOf)], [.. CooldownsOf(state, snapshot.Now)]);
    }

    static MatrixProfession ProfessionFrom(EffectiveProfession profession)
    {
        var catalog = SyntheticCatalog.RecipesOf(profession.ProfessionKey).ToArray();
        return new(
            profession.ProfessionKey, profession.Skill, profession.MaxSkill, profession.Source, profession.RecordedAt, profession.Knowledge,
            catalog.Count(recipe => profession.Knows(recipe.RecipeId)), catalog.Length);
    }

    static IEnumerable<MatrixRecipe> RecipesOf(EffectiveProfession profession) =>
        SyntheticCatalog.RecipesOf(profession.ProfessionKey).Select(recipe => new MatrixRecipe(
            profession.CharacterId, profession.CharacterName, profession.ProfessionKey, recipe.RecipeId, recipe.Name,
            profession.Knows(recipe.RecipeId), SkillColor.Of(recipe, profession.Skill), SkillColor.Chance(recipe, profession.Skill),
            recipe.RequiredSkill, recipe.YellowAt, recipe.GreenAt, recipe.GreyAt, recipe.TrainingCostCopper, recipe.CooldownGroup));

    static IEnumerable<MatrixCooldown> CooldownsOf(ProfessionState state, DateTimeOffset now)
    {
        foreach (var profession in state.Professions)
        {
            var groups = SyntheticCatalog.RecipesOf(profession.ProfessionKey)
                .Where(recipe => recipe.CooldownGroup is not null && profession.Knows(recipe.RecipeId))
                .GroupBy(recipe => recipe.CooldownGroup!);
            foreach (var group in groups)
            {
                var cooldown = state.CooldownOf(profession.CharacterId, group.Key);
                yield return new(
                    profession.CharacterId, profession.CharacterName, profession.ProfessionKey, group.Key, group.Max(recipe => recipe.CooldownHours),
                    cooldown?.ReadyAt, cooldown?.RecordedAt, state.CooldownStatus(profession.CharacterId, group.Key, now),
                    [.. group.Select(recipe => recipe.Name)]);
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
    int CatalogRecipeCount);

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
    string? CooldownGroup);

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
    IEnumerable<string> Recipes);
