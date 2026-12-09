using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Preparation;

[ReadModel]
public record CharacterPreparation(CharacterId Id, WorkspaceId WorkspaceId, ExportedActiveBuffs? ActiveBuffs, ExportedPersonalWorldBuffs? PersonalWorldBuffs)
{
    public static async Task<CharacterPreparation?> PreparationForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels models,
        IHttpContextAccessor requests)
    {
        if (workspaceId is null || characterId is null) return null;
        if (await OwnCharacter(workspaceId, characterId, models) is not { } character) return null;
        if (await models.GetInstanceById<CharacterPreparation>(characterId.Value) is not { } evidence || evidence.WorkspaceId != workspaceId)
            return null;

        var http = requests.HttpContext;
        if (http is null || !CanShowLog(character, evidence, http)) return evidence with { PersonalWorldBuffs = null };
        http.Response.Headers.CacheControl = "no-store";
        return evidence;
    }

    static async Task<CharacterDetail?> OwnCharacter(WorkspaceId workspaceId, CharacterId id, IReadModels models)
    {
        if (await models.GetInstanceById<WorkspaceContents>(workspaceId.Value) is not { IsDeleted: false, IsDemo: false }) return null;
        var character = await models.GetInstanceById<CharacterDetail>(id.Value);
        return character is { IsDemo: false } && character.WorkspaceId == workspaceId ? character : null;
    }

    static bool CanShowLog(CharacterDetail character, CharacterPreparation evidence, HttpContext? request) =>
        character.Ruleset.Value != "Hardcore" && evidence.PersonalWorldBuffs is { Supported: true } && BuffEvidence.CanReadPersonalLog(request);

    public static CharacterPreparation Reduce(ActiveBuffsObserved observed, CharacterPreparation? current, EventContext context)
    {
        var reading = current ?? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, null, null);
        return reading.WorkspaceId == observed.WorkspaceId && (reading.ActiveBuffs is null || reading.ActiveBuffs.ObservedAt <= observed.Snapshot.ObservedAt)
            ? reading with { ActiveBuffs = observed.Snapshot } : reading;
    }

    public static CharacterPreparation Reduce(PersonalWorldBuffGainsObserved observed, CharacterPreparation? current, EventContext context)
    {
        var reading = current ?? new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, null, null);
        return reading.WorkspaceId == observed.WorkspaceId
            ? reading with { PersonalWorldBuffs = observed.Log.Merge(reading.PersonalWorldBuffs) } : reading;
    }

    public static CharacterPreparation? Reduce(WorkspaceItemRemoved removed, CharacterPreparation? current) => null;
    public static CharacterPreparation? Reduce(CharacterRemovedWithWorkspace removed, CharacterPreparation? current) => null;
}
