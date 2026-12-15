using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Recap.Gains;

/// <summary>Dated counts of positively observed IDs, not an account ownership total.</summary>
[ReadModel]
public record CollectionObservationHistory(CharacterId Id, WorkspaceId WorkspaceId,
    CollectionCountSnapshot[] Mounts, CollectionCountSnapshot[] Companions, CollectionCountSnapshot[] Titles, CollectionCountSnapshot[] Toys)
{
    public static CollectionObservationHistory Reduce(CharacterObserved observed, CollectionObservationHistory? current, EventContext context) =>
        current ?? new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, [], [], [], []);

    public static CollectionObservationHistory? Reduce(WorkspaceItemRemoved removed, CollectionObservationHistory? current) => null;
    public static CollectionObservationHistory? Reduce(CharacterRemovedWithWorkspace removed, CollectionObservationHistory? current) => null;

    public static CollectionObservationHistory? Reduce(MountJournalObserved observed, CollectionObservationHistory? current) =>
        current is not null && observed.Snapshot.IsPositiveSnapshot() && observed.Snapshot.ObservedAt is { } at
            ? current with { Mounts = Retain(current.Mounts, at, observed.Snapshot.OwnedMountJournalIds.Length) }
            : current;

    public static CollectionObservationHistory? Reduce(CharacterCollectionsObserved observed, CollectionObservationHistory? current) =>
        current is null ? null : current with
        {
            Companions = Observe(current.Companions, observed.Companions),
            Titles = Observe(current.Titles, observed.Titles),
            Toys = Observe(current.Toys, observed.Toys)
        };

    static CollectionCountSnapshot[] Observe(CollectionCountSnapshot[] snapshots, ExportedCollectionIds? section) =>
        section is not null && section.IsValid() && section.ObservedAt is { } at ? Retain(snapshots, at, section.Ids.Length) : snapshots;

    static CollectionCountSnapshot[] Retain(CollectionCountSnapshot[] snapshots, DateTimeOffset at, int count) =>
        GainsHistory.Retain(snapshots, new(at, count), snapshot => snapshot.At,
            (existing, incoming) => existing.Count is null || existing.Count == incoming.Count ? existing : existing with { Count = null });
}

public record CollectionCountSnapshot(DateTimeOffset At, int? Count);
