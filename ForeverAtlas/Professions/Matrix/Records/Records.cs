using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Cooldowns.Record;
using ForeverAtlas.Professions.Matrix.ManualEntry;
using ForeverAtlas.Professions.Recipes.MarkKnown;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Professions.Matrix.Records;

/// <summary>
/// Manual profession skills and recipe knowledge, plus manual and addon-observed cooldowns for one character.
/// </summary>
[ReadModel]
public record CharacterProfessionRecords(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    IEnumerable<ManualProfession> Professions,
    IEnumerable<ManualRecipe> Recipes,
    IEnumerable<RecordedCooldown> Cooldowns)
{
    public static ISubject<IEnumerable<CharacterProfessionRecords>> ProfessionRecordsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterProfessionRecords>(records => records.WorkspaceId == workspaceId);

    public static async Task<CharacterProfessionRecords?> ProfessionRecordsByCharacter(CharacterId id, IReadModels rm) =>
        await rm.GetInstanceById<CharacterProfessionRecords>(id.Value);

    public static CharacterProfessionRecords? Reduce(WorkspaceItemRemoved removed, CharacterProfessionRecords? current) => null;
    public static CharacterProfessionRecords? Reduce(CharacterRemovedWithWorkspace removed, CharacterProfessionRecords? current) => null;

    public static CharacterProfessionRecords Reduce(CharacterObserved observed, CharacterProfessionRecords? current, EventContext context) =>
        current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, [], [], []);

    public static CharacterProfessionRecords? Reduce(ProfessionManuallyRecorded recorded, CharacterProfessionRecords? current, EventContext context) =>
        current is null ? null : current with
        {
            Professions =
            [
                .. current.Professions.Where(profession => profession.ProfessionKey != recorded.ProfessionKey),
                new(recorded.ProfessionKey, recorded.Skill, recorded.MaxSkill, context.Occurred)
            ]
        };

    public static CharacterProfessionRecords? Reduce(RecipeMarkedKnown marked, CharacterProfessionRecords? current, EventContext context) =>
        current is null || current.Recipes.Any(recipe => recipe.RecipeId == marked.RecipeId) ? current : current with
        {
            Recipes = [.. current.Recipes, new(marked.ProfessionKey, marked.RecipeId, context.Occurred)]
        };

    public static CharacterProfessionRecords? Reduce(ProfessionCooldownRecorded recorded, CharacterProfessionRecords? current, EventContext context) =>
        current?.WithCooldown(new(recorded.CooldownGroup, recorded.ReadyAt, context.Occurred));

    public static CharacterProfessionRecords? Reduce(AddonRecipeCooldownObserved observed, CharacterProfessionRecords? current) =>
        current?.WithCooldown(new RecordedCooldown(observed.CooldownGroup, observed.ReadyAt, observed.ObservedAt, RecordedCooldown.Addon, observed.RecipeName)
        {
            DemonstratedCooldown = observed.ReadyAt > observed.ObservedAt
        });

    CharacterProfessionRecords WithCooldown(RecordedCooldown incoming)
    {
        var prior = Cooldowns.FirstOrDefault(cooldown => cooldown.CooldownGroup == incoming.CooldownGroup);
        var latest = incoming.Source == RecordedCooldown.Addon && prior is not null && prior.RecordedAt >= incoming.RecordedAt
            ? prior : incoming;
        var effective = latest with
        {
            DemonstratedCooldown = incoming.DemonstratedCooldown || prior?.DemonstratedCooldown == true,
            RecipeName = latest.RecipeName ?? prior?.RecipeName ?? incoming.RecipeName
        };
        return this with { Cooldowns = [.. Cooldowns.Where(cooldown => cooldown.CooldownGroup != incoming.CooldownGroup), effective] };
    }
}

public record ManualProfession(string ProfessionKey, int Skill, int? MaxSkill, DateTimeOffset RecordedAt);

public record ManualRecipe(string ProfessionKey, int RecipeId, DateTimeOffset RecordedAt);

public record RecordedCooldown(
    string CooldownGroup, DateTimeOffset ReadyAt, DateTimeOffset RecordedAt, string? Source = null, string? RecipeName = null)
{
    public const string Addon = "addon";

    public bool DemonstratedCooldown { get; init; }
}
