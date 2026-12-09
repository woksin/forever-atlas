using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.Talents.SpecSnapshot;

[OwnedBy(EventOwnership.CarriesWorkspace)]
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
    public static CharacterSpecSnapshot? Reduce(CharacterRemovedWithWorkspace removed, CharacterSpecSnapshot? current) => null;

    [NotAnExport("Reads a character's imported talent snapshot for the roster view.")]
    public static ISubject<IEnumerable<CharacterSpecSnapshot>> SpecSnapshotForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels rm) =>
        LinkedObservations.ObserveFor(characterId, rm,
            ids => rm.Observe<CharacterSpecSnapshot>(row => row.WorkspaceId == workspaceId && ids.Contains(row.Id)), row => row.Id,
            rows => LinkedObservations.Latest(rows, row => row.Snapshot.ObservedAt) is { } latest ? latest with { Id = characterId } : null).AsLiveQuery();
}
