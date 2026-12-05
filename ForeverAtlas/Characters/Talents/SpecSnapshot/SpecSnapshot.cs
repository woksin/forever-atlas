using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Talents.SpecSnapshot;

[EventType("character-spec-observed")]
public record CharacterSpecObserved(WorkspaceId WorkspaceId, ImportBatchId BatchId, ExportedSpecSnapshot Snapshot);

[ReadModel]
public record CharacterSpecSnapshot(CharacterId Id, WorkspaceId WorkspaceId, ExportedSpecSnapshot Snapshot)
{
    public DateTimeOffset? PreviousBuildAt { get; init; }

    public static CharacterSpecSnapshot Reduce(CharacterSpecObserved observed, CharacterSpecSnapshot? current, EventContext context) =>
        current is not null && !observed.Snapshot.IsNewerChangeThan(current.Snapshot)
            ? current
            : new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Snapshot)
            { PreviousBuildAt = current?.Snapshot.ObservedAt };

    public static CharacterSpecSnapshot? Reduce(WorkspaceItemRemoved removed, CharacterSpecSnapshot? current) => null;

    public static ISubject<IEnumerable<CharacterSpecSnapshot>> SpecSnapshotForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels rm) =>
        rm.Observe<CharacterSpecSnapshot>(row => row.WorkspaceId == workspaceId && row.Id == characterId);
}
