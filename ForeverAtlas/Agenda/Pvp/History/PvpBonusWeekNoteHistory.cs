using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.Pvp.History;

/// <summary>
/// One retained change of the workspace's bonus-week note. <see cref="Id"/> is the sequence number of the event that
/// made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Before">The note before the change, when there was one.</param>
/// <param name="After">The note after the change, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
public record PvpBonusWeekNoteEntry(
    long Id,
    DateTimeOffset At,
    PvpBonusWeekNote? Before,
    PvpBonusWeekNote? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null);

/// <summary>
/// The latest changes of the bonus-week note on the workspace stream, with the note they left. It is a reducer, like
/// the workspace journal it replaces for these rows, because each entry records the note before the change and a set
/// that changes nothing records no entry. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the
/// first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Note">The note as the entries left it.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record PvpBonusWeekNoteHistory(WorkspaceId Id, PvpBonusWeekNote? Note, PvpBonusWeekNoteEntry[] Entries)
{
    /// <summary>Entries kept, as many as the workspace journal keeps across all its kinds.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumWorkspaceEntries;

    /// <summary>The part of the workspace journal every change of the note writes; a later one makes an earlier one stale.</summary>
    internal const string Touches = "pvp-bonus-week-note";

    static readonly string[] _touches = [Touches];

    public static PvpBonusWeekNoteHistory Reduce(PvpBonusWeekNoteSet set, PvpBonusWeekNoteHistory? current, EventContext context)
    {
        var state = current ?? new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), null, []);
        return state.Record(
            PvpBonusWeekNote.Reduce(set, state.Note, context), (long)context.SequenceNumber.Value, context.Occurred, Correlation(context));
    }

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Markers of other slices' changes name changes this model does not hold and find no such entry beside them.
    public static PvpBonusWeekNoteHistory? Reduce(ChangeUndone undone, PvpBonusWeekNoteHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its stream; the changes recorded on it go with it.
    public static PvpBonusWeekNoteHistory? Reduce(WorkspaceDeleted deleted, PvpBonusWeekNoteHistory? current) => null;

    internal PvpBonusWeekNoteEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history after the event.</returns>
    internal PvpBonusWeekNoteHistory After(object appended, long id, DateTimeOffset at) => appended is PvpBonusWeekNoteSet set
        ? Record(PvpBonusWeekNote.Reduce(set, Note, EventContext.EmptyWithEventSourceId(Id)), id, at, null)
        : this;

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change and not yet the result of an undo. The compensation is always appended immediately before its marker, and
    /// it is tagged even when adding it pushed the undone entry out.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal PvpBonusWeekNoteHistory Undo(long changeId, long markerSequence) => this with
    {
        Entries =
        [
            .. Entries.Select(entry =>
                entry.Id == changeId ? entry with { Undone = true }
                : entry.Id == markerSequence - 1 && entry.Id > changeId && entry.UndoOf is null ? entry with { UndoOf = changeId }
                : entry)
        ]
    };

    /// <summary>
    /// Whether the entry can be undone at an instant, by the rules of the workspace journal: not already undone, not an
    /// undo's own entry, within the undo window, not followed by a later change of the note, and the note still as the change left it.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(PvpBonusWeekNoteEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        if (Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null })) return UndoAvailability.Superseded;

        // The undo itself still checks the note it reads under protection; this only keeps the list from offering a stale undo.
        return Note == change.After ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At,
            entry.After is null ? PvpBonusWeekNoteChangeSource.Cleared : PvpBonusWeekNoteChangeSource.Set,
            null, null, null, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.After is null ? RecentChangeKind.PvpBonusWeekNoteCleared : RecentChangeKind.PvpBonusWeekNoteSet,
            entry.CorrelationId, Workspace: Id, Refusals: RecentChangeRefusals.Coded, Touches: _touches));
    }

    // A set that leaves the note as it was is not a change, as in the workspace journal.
    PvpBonusWeekNoteHistory Record(PvpBonusWeekNote? after, long entryId, DateTimeOffset at, Guid? correlationId) => after == Note
        ? this
        : this with
        {
            Note = after,
            Entries = [.. Entries.Append(new PvpBonusWeekNoteEntry(entryId, at, Note, after, CorrelationId: correlationId)).TakeLast(MaximumEntries)]
        };

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
