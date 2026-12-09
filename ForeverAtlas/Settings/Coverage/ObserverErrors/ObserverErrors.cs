using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Settings.Coverage.ObserverErrors;

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("addon-observer-errors-observed")]
public record AddonObserverErrorsObserved(WorkspaceId WorkspaceId, ImportBatchId BatchId, ExportedObserverErrors Snapshot);

[ReadModel]
public record CharacterObserverErrors(CharacterId Id, WorkspaceId WorkspaceId, ExportedObserverErrors Snapshot)
{
    public static CharacterObserverErrors Reduce(AddonObserverErrorsObserved observed, CharacterObserverErrors? current, EventContext context) =>
        current is not null && current.Snapshot.ObservedAt > observed.Snapshot.ObservedAt
            ? current
            : new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Snapshot);

    public static CharacterObserverErrors? Reduce(WorkspaceItemRemoved removed, CharacterObserverErrors? current) => null;
    public static CharacterObserverErrors? Reduce(CharacterRemovedWithWorkspace removed, CharacterObserverErrors? current) => null;

    public static ISubject<IEnumerable<CharacterObserverErrors>> ObserverErrorsForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterObserverErrors>(row => row.WorkspaceId == workspaceId);
}
