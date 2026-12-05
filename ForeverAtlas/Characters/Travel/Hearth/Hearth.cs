using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Travel.Hearth;

[ReadModel]
public record CharacterHearth(CharacterId Id, WorkspaceId WorkspaceId, ExportedHearth Reading)
{
    public static ISubject<IEnumerable<CharacterHearth>> HearthForCharacter(CharacterId characterId, WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<CharacterHearth>(entry => entry.Id == characterId && entry.WorkspaceId == workspaceId);

    internal static IObservable<IEnumerable<CharacterHearth>> ObserveWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<CharacterHearth>(entry => entry.WorkspaceId == workspaceId);

    public static CharacterHearth? Reduce(WorkspaceItemRemoved removed, CharacterHearth? current) => null;

    public static CharacterHearth Reduce(CharacterHearthObserved observed, CharacterHearth? current, EventContext context) =>
        current is not null && current.Reading.ObservedAt >= observed.Reading.ObservedAt ? current :
            new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Reading);
}
