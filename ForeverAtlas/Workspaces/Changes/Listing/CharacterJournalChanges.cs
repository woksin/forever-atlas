using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.Editing;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Characters.Journal.Pinning;

namespace ForeverAtlas.Workspaces.Changes.Listing;

/// <summary>The private prior and resulting states needed to undo a journal note change.</summary>
public record JournalNoteChange(JournalNoteId Id, JournalNote? Before, JournalNote? After);

public partial record RecentChanges
{
    public static RecentChanges Reduce(JournalNoteAdded added, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.WithJournalNote(added.Id, RecentChangeKind.JournalNoteAdded, JournalNoteBook.Reduce(added, state.JournalNotes, context), context);
    }

    public static RecentChanges Reduce(JournalNoteEdited edited, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.WithJournalNote(edited.Id, RecentChangeKind.JournalNoteEdited, JournalNoteBook.Reduce(edited, state.JournalNotes, context), context);
    }

    public static RecentChanges Reduce(JournalNoteDeleted deleted, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.WithJournalNote(deleted.Id, RecentChangeKind.JournalNoteDeleted, JournalNoteBook.Reduce(deleted, state.JournalNotes), context);
    }

    public static RecentChanges Reduce(JournalNotePinChanged changed, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state.WithJournalNote(changed.Id, RecentChangeKind.JournalNotePinChanged, JournalNoteBook.Reduce(changed, state.JournalNotes, context), context);
    }

    public static RecentChanges Reduce(JournalNoteRestored restored, RecentChanges? current, EventContext context)
    {
        var state = current ?? Empty(context);
        var notes = JournalNoteBook.Reduce(restored, state.JournalNotes, context);
        return restored.FromBackup ? state with { JournalNotes = notes }
            : state.WithJournalNote(restored.Note.Id, RecentChangeKind.JournalNoteRestored, notes, context);
    }

    RecentChanges WithJournalNote(JournalNoteId id, RecentChangeKind kind, JournalNoteBook? notes, EventContext context)
    {
        var before = JournalNotes?.Find(id);
        var after = notes?.Find(id);
        if (JournalNote.Same(before, after)) return this;
        // Expose only the change kind and character, never note text, tags or context as a journal label.
        return (this with { JournalNotes = notes }).Add(new(
            (long)context.SequenceNumber.Value, context.Occurred, kind, [$"journal-note:{id.Value:N}"],
            null, null, (after ?? before)?.CharacterId, null, [], [], null, CorrelationId: Correlation(context), JournalNote: new(id, before, after)));
    }
}
