using Cratis.Chronicle.Events;
using ForeverAtlas.Agenda.Pvp.History;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Agenda.Pvp.History.for_PvpBonusWeekNoteHistory;

public class when_replaying_legacy_history_with_an_undo
{
    static readonly DateTimeOffset _at = new(2030, 1, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        var workspace = WorkspaceId.New();
        EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = _at, SequenceNumber = sequence };

        // Set, the same set again (no change), replaced, the replacement undone by writing the first note back, then cleared.
        (object Event, ulong Sequence)[] events =
        [
            (new PvpBonusWeekNoteSet("2030-01-08", "Alterac"), 3),
            (new PvpBonusWeekNoteSet("2030-01-08", "Alterac"), 4),
            (new PvpBonusWeekNoteSet("2030-01-15", "Warsong"), 5),
            (new PvpBonusWeekNoteSet("2030-01-08", "Alterac"), 6),
            (new ChangeUndone(5), 7),
            (new PvpBonusWeekNoteSet(null, null), 8),
        ];

        RecentChanges? legacy = null;
        PvpBonusWeekNoteHistory? history = null;
        foreach (var (appended, sequence) in events)
        {
            if (appended is PvpBonusWeekNoteSet set)
            {
                legacy = RecentChanges.Reduce(set, legacy, At(sequence));
                history = PvpBonusWeekNoteHistory.Reduce(set, history, At(sequence));
            }
            else
            {
                legacy = RecentChanges.Reduce((ChangeUndone)appended, legacy, At(sequence));
                history = PvpBonusWeekNoteHistory.Reduce((ChangeUndone)appended, history, At(sequence));
            }
        }

        var now = _at.AddHours(1);
        history!.Note.ShouldEqual(legacy!.BonusWeekNote);
        history.Entries.Select(entry => (entry.Id, entry.Before, entry.After, entry.Undone, entry.UndoOf, history.AvailabilityOf(entry, now)))
            .ShouldEqual(legacy.Entries.Select(entry =>
                (entry.Id, entry.BonusWeekNote!.Before, entry.BonusWeekNote.After, entry.Undone, entry.UndoOf, legacy.AvailabilityOf(entry, now))).ToArray());
        history.ToChanges().Select(change => (change.LegacyKind, change.Label, change.OwnerId, Touches: string.Join(',', change.Touches!)))
            .ShouldEqual(legacy.Entries.Select(entry =>
                ((RecentChangeKind?)entry.Kind, entry.NoteLabel ?? entry.GoalName, entry.OwnerId, Touches: string.Join(',', entry.Touches))).ToArray());
    }
}
