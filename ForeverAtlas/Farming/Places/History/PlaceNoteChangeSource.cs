using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Farming.Places.History;

/// <summary>
/// Place notes' contribution to Recent changes: the note changes their own history keeps on the workspace stream, and
/// their undo. The changes are in the workspace journal's lane, as the legacy rows they replace were.
/// </summary>
public sealed class PlaceNoteChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Added = "place-note-added";
    internal static readonly RecentChangeKey Edited = "place-note-edited";
    internal static readonly RecentChangeKey Removed = "place-note-removed";
    internal static readonly RecentChangeKey Restored = "place-note-restored";

    /// <inheritdoc/>
    public string Name => "place-note";

    /// <inheritdoc/>
    public RecentChangeLane Lane => RecentChangeLane.Workspace;

    // An undo appends a removal or a restore, which the legacy journal records as PlaceNoteRemoved and PlaceNoteRestored.
    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>
    {
        RecentChangeKind.PlaceNoteAdded, RecentChangeKind.PlaceNoteEdited, RecentChangeKind.PlaceNoteRemoved, RecentChangeKind.PlaceNoteRestored
    };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<PlaceNoteHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new PlaceNoteUndoPlan(context));

    internal static RecentChangeKey KeyOf(PlaceNoteChangeKind kind) => kind switch
    {
        PlaceNoteChangeKind.Added => Added,
        PlaceNoteChangeKind.Edited => Edited,
        PlaceNoteChangeKind.Removed => Removed,
        PlaceNoteChangeKind.Restored => Restored,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown place note change kind.")
    };

    internal static RecentChangeKind LegacyKindOf(PlaceNoteChangeKind kind) => kind switch
    {
        PlaceNoteChangeKind.Added => RecentChangeKind.PlaceNoteAdded,
        PlaceNoteChangeKind.Edited => RecentChangeKind.PlaceNoteEdited,
        PlaceNoteChangeKind.Removed => RecentChangeKind.PlaceNoteRemoved,
        PlaceNoteChangeKind.Restored => RecentChangeKind.PlaceNoteRestored,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown place note change kind.")
    };
}
