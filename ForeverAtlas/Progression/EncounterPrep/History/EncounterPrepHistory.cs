using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.EncounterPrep.Removing;
using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.EncounterPrep.History;

/// <summary>
/// One retained encounter prep note change on the workspace stream. <see cref="Id"/> is the sequence number of the
/// event that made it, as for every other entry in Recent changes.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Key">The encounter the note is for, as the event named it.</param>
/// <param name="Before">The note before the change, when there was one.</param>
/// <param name="After">The note after the change, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
/// <param name="BulkGroupId">The bulk edit the change belongs to, when it does.</param>
public record EncounterPrepEntry(
    long Id,
    DateTimeOffset At,
    EncounterPrepKey Key,
    EncounterPrepNote? Before,
    EncounterPrepNote? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    Guid? BulkGroupId = null)
{
    /// <summary>Gets the part of the stream the change involves; a later change to the same part makes this one stale.</summary>
    internal string Touches => $"encounter-prep:{Key.Id()}";
}

/// <summary>
/// The latest encounter prep note changes on the workspace stream, with the notes they left. Like the stream journal
/// it replaces for these rows, it is a reducer because each entry records the note before the change. It keeps the
/// newest <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model existed
/// are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Book">The notes as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record EncounterPrepHistory(WorkspaceId Id, EncounterPrepBook? Book, EncounterPrepEntry[] Entries)
{
    /// <summary>Entries kept, as for every stream journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumStreamEntries;

    public static EncounterPrepHistory Reduce(EncounterPrepNoteSaved saved, EncounterPrepHistory? current, EventContext context) =>
        Record(current, saved.WorkspaceId, saved.Note.Key, EncounterPrepBook.Reduce(saved, current?.Book),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    public static EncounterPrepHistory Reduce(EncounterPrepNoteRemoved removed, EncounterPrepHistory? current, EventContext context) =>
        Record(current, removed.WorkspaceId, removed.Key, EncounterPrepBook.Reduce(removed, current?.Book),
            (long)context.SequenceNumber.Value, context.Occurred, Correlation(context), BulkEditRecorded.GroupOf(context));

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static EncounterPrepHistory? Reduce(StreamChangeUndone undone, EncounterPrepHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, (long)context.SequenceNumber.Value);

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static EncounterPrepHistory? Reduce(WorkspaceDeleted deleted, EncounterPrepHistory? current) => null;

    internal EncounterPrepEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    internal EncounterPrepHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        EncounterPrepNoteSaved saved => Record(this, saved.WorkspaceId, saved.Note.Key, EncounterPrepBook.Reduce(saved, Book), id, at, null, null),
        EncounterPrepNoteRemoved removed => Record(this, removed.WorkspaceId, removed.Key, EncounterPrepBook.Reduce(removed, Book), id, at, null, null),
        _ => this
    };

    /// <summary>
    /// Marks the change undone, and the entry at <c>markerSequence - 1</c> as the compensation when it is newer than the
    /// change. The compensation is always appended immediately before its marker.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal EncounterPrepHistory Undo(long changeId, long markerSequence) => this with
    {
        Entries =
        [
            .. Entries.Select(entry =>
                entry.Id == changeId ? entry with { Undone = true }
                : entry.Id == markerSequence - 1 && entry.Id > changeId ? entry with { UndoOf = changeId }
                : entry)
        ]
    };

    /// <summary>
    /// Whether the entry can be undone at an instant, by the rules of the stream journal for these rows: not already
    /// undone, not an undo's own entry, within the undo window, and not followed by a later change to the same note.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(EncounterPrepEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Touches == change.Touches)
            ? UndoAvailability.Superseded : UndoAvailability.Available;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At,
            entry.After is null ? EncounterPrepChangeSource.Removed : EncounterPrepChangeSource.Saved,
            null, $"{entry.Key.Instance} · {entry.Key.Boss} · {entry.Key.Build}", null, entry.Undone, entry.UndoOf, now => AvailabilityOf(entry, now),
            entry.After is null ? RecentChangeKind.EncounterPrepNoteRemoved : RecentChangeKind.EncounterPrepNoteSaved,
            entry.CorrelationId, entry.BulkGroupId, Id));
    }

    // Every save and removal is an entry, as in the stream journal, also when it left the note as it was.
    static EncounterPrepHistory Record(
        EncounterPrepHistory? current, WorkspaceId workspace, EncounterPrepKey key, EncounterPrepBook? book,
        long entryId, DateTimeOffset at, Guid? correlationId, Guid? bulkGroupId) =>
        new(workspace, book,
        [
            .. (current?.Entries ?? []).Append(new EncounterPrepEntry(
                entryId, at, key, current?.Book?.Find(key), book?.Find(key), CorrelationId: correlationId, BulkGroupId: bulkGroupId)).TakeLast(MaximumEntries)
        ]);

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}
