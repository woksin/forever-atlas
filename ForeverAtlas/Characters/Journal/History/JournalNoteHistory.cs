using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.Editing;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Characters.Journal.Pinning;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Journal.History;

/// <summary>What a retained journal note change did to its note.</summary>
public enum JournalNoteChangeKind
{
    /// <summary>A note was added.</summary>
    Added = 0,

    /// <summary>The text, tags or context of a note were edited.</summary>
    Edited = 1,

    /// <summary>A note was deleted.</summary>
    Deleted = 2,

    /// <summary>A note was pinned or unpinned.</summary>
    PinChanged = 3,

    /// <summary>A note was returned to its earlier state, which only an undo does.</summary>
    Restored = 4
}

/// <summary>
/// One retained journal note change on the workspace stream. <see cref="Id"/> is the sequence number of the event that
/// made it, as for every other entry in Recent changes. The state before the change is what an undo writes back.
/// </summary>
/// <param name="Id">The sequence number of the event that made the change.</param>
/// <param name="At">When the change was made.</param>
/// <param name="Kind">What the change did to the note.</param>
/// <param name="NoteId">The note that changed.</param>
/// <param name="Before">The note before the change, when there was one.</param>
/// <param name="After">The note after the change, when there is one.</param>
/// <param name="Undone">Whether the change was undone.</param>
/// <param name="UndoOf">The change this entry undid, when it is itself the result of an undo.</param>
/// <param name="CorrelationId">The correlation of the command that made the change.</param>
public record JournalNoteEntry(
    long Id,
    DateTimeOffset At,
    JournalNoteChangeKind Kind,
    JournalNoteId NoteId,
    JournalNote? Before,
    JournalNote? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null)
{
    /// <summary>Gets the part of the workspace journal the change wrote; a later change to the same note makes this one stale.</summary>
    internal string Touches => $"journal-note:{NoteId.Value:N}";

    /// <summary>Gets the character the note is about, which is all the row tells of it: never text, tags or context.</summary>
    internal CharacterId? OwnerId => (After ?? Before)?.CharacterId;
}

/// <summary>
/// The latest journal note changes on the workspace stream, with the notes they left. It is a reducer, like the
/// workspace journal it replaces for these rows: each entry records the note before the change, a change that leaves
/// the note as it was leaves no entry, a restore from a backup changes the notes without an entry, and the undo marker
/// tags the entry appended just before it. It keeps the newest <see cref="MaximumEntries"/> entries and starts from the
/// first event, so rows stored before this model existed are rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Book">The notes as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record JournalNoteHistory(WorkspaceId Id, JournalNoteBook? Book, JournalNoteEntry[] Entries)
{
    /// <summary>Entries kept, as for the workspace journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumWorkspaceEntries;

    public static JournalNoteHistory Reduce(JournalNoteAdded added, JournalNoteHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.Record(added.Id, JournalNoteChangeKind.Added, JournalNoteBook.Reduce(added, state.Book, context), Stamp(context));
    }

    // Imported observations are not manual Recent changes, but later edits and deletes need their original state.
    public static JournalNoteHistory Reduce(QuickNoteNotedInGame noted, JournalNoteHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state with { Book = JournalNoteBook.Reduce(noted, state.Book, context) };
    }

    public static JournalNoteHistory Reduce(JournalNoteEdited edited, JournalNoteHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.Record(edited.Id, JournalNoteChangeKind.Edited, JournalNoteBook.Reduce(edited, state.Book, context), Stamp(context));
    }

    public static JournalNoteHistory Reduce(JournalNoteDeleted deleted, JournalNoteHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.Record(deleted.Id, JournalNoteChangeKind.Deleted, JournalNoteBook.Reduce(deleted, state.Book), Stamp(context));
    }

    public static JournalNoteHistory Reduce(JournalNotePinChanged changed, JournalNoteHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.Record(changed.Id, JournalNoteChangeKind.PinChanged, JournalNoteBook.Reduce(changed, state.Book, context), Stamp(context));
    }

    public static JournalNoteHistory Reduce(JournalNoteRestored restored, JournalNoteHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.Restore(restored, JournalNoteBook.Reduce(restored, state.Book, context), Stamp(context));
    }

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static JournalNoteHistory? Reduce(ChangeUndone undone, JournalNoteHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, Sequence(context));

    // Deleting the workspace removes its notes; the changes recorded on them go with them.
    public static JournalNoteHistory? Reduce(WorkspaceDeleted deleted, JournalNoteHistory? current) => null;

    internal JournalNoteEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history after the event.</returns>
    internal JournalNoteHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        JournalNoteDeleted deleted => Record(deleted.Id, JournalNoteChangeKind.Deleted, JournalNoteBook.Reduce(deleted, Book), new(id, at, null)),
        JournalNoteRestored restored => Restore(restored, Fold(Book, Id, restored), new(id, at, null)),
        _ => this
    };

    /// <summary>The notes after a restore, as <see cref="JournalNoteBook"/> folds it.</summary>
    /// <param name="book">The notes.</param>
    /// <param name="workspace">The workspace of the notes.</param>
    /// <param name="restored">The restore.</param>
    /// <returns>The notes with the restored one.</returns>
    internal static JournalNoteBook Fold(JournalNoteBook? book, WorkspaceId workspace, JournalNoteRestored restored) =>
        new(book?.Id ?? workspace, [.. (book?.Notes ?? []).Where(note => note.Id != restored.Note.Id), restored.Note]);

    /// <summary>
    /// Marks the change undone, and the newest entry as the compensation when it is the one at
    /// <c>markerSequence - 1</c>, is not yet the result of an undo and is newer than the change. The compensation is
    /// always appended immediately before its marker, so another slice's marker tags nothing here.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal JournalNoteHistory Undo(long changeId, long markerSequence)
    {
        var compensation = Entries.LastOrDefault() is { UndoOf: null } newest && newest.Id == markerSequence - 1 && newest.Id > changeId ? newest : null;
        return this with
        {
            Entries =
            [
                .. Entries.Select(entry =>
                    entry.Id == changeId ? entry with { Undone = true }
                    : entry.Id == compensation?.Id ? entry with { UndoOf = changeId }
                    : entry)
            ]
        };
    }

    /// <summary>
    /// Whether the entry can be undone at an instant, by the workspace journal's rules for a journal note: not already
    /// undone, not an undo's own entry or a restore, within the undo window, and the note still as the change left it.
    /// Whether a later change touches the same note is decided by the list from <see cref="JournalNoteEntry.Touches"/>.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(JournalNoteEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || change.Kind == JournalNoteChangeKind.Restored) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return JournalNote.Same(Book?.Find(change.NoteId), change.After) ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, JournalNoteChangeSource.KeyOf(entry.Kind), entry.OwnerId, null, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), JournalNoteChangeSource.LegacyKindOf(entry.Kind), entry.CorrelationId, null, Id,
            Refusals: RecentChangeRefusals.Coded, Touches: [entry.Touches]));
    }

    // A restore from a backup brings notes in without a row, as in the workspace journal.
    JournalNoteHistory Restore(JournalNoteRestored restored, JournalNoteBook notes, EntryStamp stamp) =>
        restored.FromBackup ? this with { Book = notes } : Record(restored.Note.Id, JournalNoteChangeKind.Restored, notes, stamp);

    // A change that leaves the note as it was is no change, as in the workspace journal.
    JournalNoteHistory Record(JournalNoteId id, JournalNoteChangeKind kind, JournalNoteBook? notes, EntryStamp stamp)
    {
        var before = Book?.Find(id);
        var after = notes?.Find(id);
        if (JournalNote.Same(before, after)) return this;
        return this with
        {
            Book = notes,
            Entries = [.. Entries.Append(new JournalNoteEntry(stamp.Id, stamp.At, kind, id, before, after, CorrelationId: stamp.CorrelationId)).TakeLast(MaximumEntries)]
        };
    }

    static long Sequence(EventContext context) => (long)context.SequenceNumber.Value;

    static EntryStamp Stamp(EventContext context) =>
        new(Sequence(context), context.Occurred, context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null);

    static JournalNoteHistory Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), null, []);

    // What an entry takes from the event that made it.
    readonly record struct EntryStamp(long Id, DateTimeOffset At, Guid? CorrelationId);
}
