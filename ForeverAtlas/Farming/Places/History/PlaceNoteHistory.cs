using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.Places.History;

/// <summary>What a retained place note change did to its note.</summary>
public enum PlaceNoteChangeKind
{
    /// <summary>A note was saved where there was none.</summary>
    Added = 0,

    /// <summary>An existing note was saved again.</summary>
    Edited = 1,

    /// <summary>A note was removed.</summary>
    Removed = 2,

    /// <summary>A note was returned to its earlier state, which only an undo does.</summary>
    Restored = 3
}

/// <summary>
/// One retained place note change on the workspace stream. <see cref="Id"/> is the sequence number of the event that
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
public record PlaceNoteEntry(
    long Id,
    DateTimeOffset At,
    PlaceNoteChangeKind Kind,
    PlaceNoteId NoteId,
    PlaceNote? Before,
    PlaceNote? After,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null)
{
    /// <summary>Gets the part of the workspace journal the change wrote; a later change to the same note makes this one stale.</summary>
    internal string Touches => $"place-note:{NoteId.Value:N}";

    /// <summary>Gets the zone of the note, which is how the row names it.</summary>
    internal string? Zone => (After ?? Before)?.Details.Zone.Value;
}

/// <summary>
/// The latest place note changes on the workspace stream, with the notes they left. It is a reducer, like the
/// workspace journal it replaces for these rows: each entry records the note before the change, a save that changes
/// nothing leaves no entry, and the undo marker tags the entry appended just before it. It keeps the newest
/// <see cref="MaximumEntries"/> entries and starts from the first event, so rows stored before this model existed are
/// rebuilt from the stream.
/// </summary>
/// <param name="Id">The workspace, whose stream the facts are on.</param>
/// <param name="Book">The notes as the entries left them.</param>
/// <param name="Entries">The retained entries, oldest first.</param>
[ReadModel]
public record PlaceNoteHistory(WorkspaceId Id, PlaceNoteBook? Book, PlaceNoteEntry[] Entries)
{
    /// <summary>Entries kept, as for the workspace journal.</summary>
    public const int MaximumEntries = RecentChangeLimits.MaximumWorkspaceEntries;

    public static PlaceNoteHistory Reduce(PlaceNoteSaved saved, PlaceNoteHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var kind = state.Book?.Find(saved.Id) is null ? PlaceNoteChangeKind.Added : PlaceNoteChangeKind.Edited;
        return state.Record(saved.Id, kind, PlaceNoteBook.Reduce(saved, state.Book, context), Sequence(context), context.Occurred, Correlation(context));
    }

    public static PlaceNoteHistory Reduce(PlaceNoteRemoved removed, PlaceNoteHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.Record(
            removed.Id, PlaceNoteChangeKind.Removed, PlaceNoteBook.Reduce(removed, state.Book), Sequence(context), context.Occurred, Correlation(context));
    }

    public static PlaceNoteHistory Reduce(PlaceNoteRestored restored, PlaceNoteHistory? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.Record(
            restored.Id, PlaceNoteChangeKind.Restored, PlaceNoteBook.Reduce(restored, state.Book, context), Sequence(context), context.Occurred, Correlation(context));
    }

    // The undo command appends this right after its compensating event, so the compensation is the entry just before it.
    // Other slices' markers name changes this model does not hold and find no such entry beside them.
    public static PlaceNoteHistory? Reduce(ChangeUndone undone, PlaceNoteHistory? current, EventContext context) =>
        current?.Undo(undone.ChangeId, Sequence(context));

    // Deleting the workspace removes its notes; the changes recorded on them go with them.
    public static PlaceNoteHistory? Reduce(WorkspaceDeleted deleted, PlaceNoteHistory? current) => null;

    internal PlaceNoteEntry? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Folds one event as the append will, for the later members of an undo group. <paramref name="id"/> stands in for
    /// the sequence number the event will get.
    /// </summary>
    /// <param name="appended">The event.</param>
    /// <param name="id">The stand-in sequence number.</param>
    /// <param name="at">The time of the command.</param>
    /// <returns>The history after the event.</returns>
    internal PlaceNoteHistory After(object appended, long id, DateTimeOffset at) => appended switch
    {
        PlaceNoteRemoved removed => Record(removed.Id, PlaceNoteChangeKind.Removed, Fold(Book, removed), id, at, null),
        PlaceNoteRestored restored => Record(restored.Id, PlaceNoteChangeKind.Restored, Fold(Book, Id, restored), id, at, null),
        _ => this
    };

    /// <summary>The notes after a removal, as <see cref="PlaceNoteBook"/> folds it.</summary>
    /// <param name="book">The notes.</param>
    /// <param name="removed">The removal.</param>
    /// <returns>The notes without the removed one.</returns>
    internal static PlaceNoteBook? Fold(PlaceNoteBook? book, PlaceNoteRemoved removed) =>
        book is null ? null : new(book.Id, [.. book.Notes.Where(note => note.Id != removed.Id)]);

    /// <summary>The notes after a restore, as <see cref="PlaceNoteBook"/> folds it.</summary>
    /// <param name="book">The notes.</param>
    /// <param name="workspace">The workspace of the notes.</param>
    /// <param name="restored">The restore.</param>
    /// <returns>The notes with the restored one.</returns>
    internal static PlaceNoteBook Fold(PlaceNoteBook? book, WorkspaceId workspace, PlaceNoteRestored restored) =>
        new(book?.Id ?? workspace,
            [.. (book?.Notes ?? []).Where(note => note.Id != restored.Id), new PlaceNote(restored.Id, restored.Details, restored.SavedAt)]);

    /// <summary>
    /// Marks the change undone, and the newest entry as the compensation when it is the one at
    /// <c>markerSequence - 1</c>, is not yet the result of an undo and is newer than the change. The compensation is
    /// always appended immediately before its marker, so another slice's marker tags nothing here.
    /// </summary>
    /// <param name="changeId">The change that was undone.</param>
    /// <param name="markerSequence">The sequence number of the marker.</param>
    /// <returns>The history with the change marked.</returns>
    internal PlaceNoteHistory Undo(long changeId, long markerSequence)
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
    /// Whether the entry can be undone at an instant, by the workspace journal's rules for a place note: not already
    /// undone, not an undo's own entry or a restore, within the undo window, and the note still as the change left it.
    /// Whether a later change touches the same note is decided by the list from <see cref="PlaceNoteEntry.Touches"/>.
    /// </summary>
    /// <param name="change">The entry.</param>
    /// <param name="now">The instant.</param>
    /// <returns>The availability.</returns>
    internal UndoAvailability AvailabilityOf(PlaceNoteEntry change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || change.Kind == PlaceNoteChangeKind.Restored) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChangeLimits.UndoWindow) return UndoAvailability.Expired;
        return Book?.Find(change.NoteId) == change.After ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    /// <summary>Gets the retained entries as the changes Recent changes lists.</summary>
    /// <returns>The changes, oldest first.</returns>
    internal IEnumerable<ContributedChange> ToChanges()
    {
        var stream = new ChangeStreamId(Id.Value);
        return Entries.Select(entry => new ContributedChange(
            stream, entry.Id, entry.At, PlaceNoteChangeSource.KeyOf(entry.Kind), null, entry.Zone, null, entry.Undone, entry.UndoOf,
            now => AvailabilityOf(entry, now), PlaceNoteChangeSource.LegacyKindOf(entry.Kind), entry.CorrelationId, null, Id,
            Refusals: RecentChangeRefusals.Coded, Touches: [entry.Touches]));
    }

    // A change that leaves the note as it was is no change, as in the workspace journal.
    PlaceNoteHistory Record(PlaceNoteId id, PlaceNoteChangeKind kind, PlaceNoteBook? notes, long entryId, DateTimeOffset at, Guid? correlationId)
    {
        var before = Book?.Find(id);
        var after = notes?.Find(id);
        if (after == before) return this;
        return this with
        {
            Book = notes,
            Entries = [.. Entries.Append(new PlaceNoteEntry(entryId, at, kind, id, before, after, CorrelationId: correlationId)).TakeLast(MaximumEntries)]
        };
    }

    static long Sequence(EventContext context) => (long)context.SequenceNumber.Value;

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;

    static PlaceNoteHistory Empty(EventContext context) => new(new WorkspaceId(Guid.Parse(context.EventSourceId.Value)), null, []);
}
