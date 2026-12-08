using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Characters.Journal.History;

/// <summary>
/// The character journal's contribution to Recent changes: the note changes its own history keeps on the workspace
/// stream, and their undo. The changes are in the workspace journal's lane, as the legacy rows they replace were.
/// </summary>
public sealed class JournalNoteChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Added = "journal-note-added";
    internal static readonly RecentChangeKey Edited = "journal-note-edited";
    internal static readonly RecentChangeKey Deleted = "journal-note-deleted";
    internal static readonly RecentChangeKey PinChanged = "journal-note-pin-changed";
    internal static readonly RecentChangeKey Restored = "journal-note-restored";

    /// <inheritdoc/>
    public string Name => "journal-note";

    /// <inheritdoc/>
    public RecentChangeLane Lane => RecentChangeLane.Workspace;

    // An undo appends a deletion or a restore, which the legacy journal records as JournalNoteDeleted and JournalNoteRestored.
    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>
    {
        RecentChangeKind.JournalNoteAdded, RecentChangeKind.JournalNoteEdited, RecentChangeKind.JournalNoteDeleted,
        RecentChangeKind.JournalNotePinChanged, RecentChangeKind.JournalNoteRestored
    };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<JournalNoteHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new JournalNoteUndoPlan(context));

    internal static RecentChangeKey KeyOf(JournalNoteChangeKind kind) => kind switch
    {
        JournalNoteChangeKind.Added => Added,
        JournalNoteChangeKind.Edited => Edited,
        JournalNoteChangeKind.Deleted => Deleted,
        JournalNoteChangeKind.PinChanged => PinChanged,
        JournalNoteChangeKind.Restored => Restored,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown journal note change kind.")
    };

    internal static RecentChangeKind LegacyKindOf(JournalNoteChangeKind kind) => kind switch
    {
        JournalNoteChangeKind.Added => RecentChangeKind.JournalNoteAdded,
        JournalNoteChangeKind.Edited => RecentChangeKind.JournalNoteEdited,
        JournalNoteChangeKind.Deleted => RecentChangeKind.JournalNoteDeleted,
        JournalNoteChangeKind.PinChanged => RecentChangeKind.JournalNotePinChanged,
        JournalNoteChangeKind.Restored => RecentChangeKind.JournalNoteRestored,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown journal note change kind.")
    };
}
