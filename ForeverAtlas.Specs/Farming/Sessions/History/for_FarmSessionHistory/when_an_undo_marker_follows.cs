using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions.History;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Farming.Sessions.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;

namespace ForeverAtlas.Specs.Farming.Sessions.History.for_FarmSessionHistory;

public class when_an_undo_marker_follows
{
    static readonly FarmSessionId session = FarmSessionId.New();

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(session) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static FarmSessionHistory? Started(bool sample = false) => FarmSessionHistory.Reduce(
        new FarmSessionStarted(WorkspaceId.New(), CharacterId.New(), null, FarmSessionSource.Manual, null, sample), null, At(0));

    static FarmSessionHistory WithNotes(int count)
    {
        var history = Started();
        for (var index = 0; index < count; index++)
            history = FarmSessionHistory.Reduce(new FarmSessionNoteAdded($"note {index}"), history, At((ulong)(1 + index)));
        return history!;
    }

    [Fact]
    public void should_leave_every_entry_as_it_was_when_the_marker_names_a_change_of_another_slice()
    {
        var history = WithNotes(2);

        // The marker's own compensation is another slice's event at sequence 8; the newest note is not adjacent to it.
        var after = FarmSessionHistory.Reduce(new StreamChangeUndone(0), history, At(9))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }

    [Fact]
    public void should_still_mark_the_compensation_as_the_undo_of_an_entry_that_was_pushed_out()
    {
        var history = WithNotes(FarmSessionHistory.MaximumEntries + 1);
        var removal = (ulong)(FarmSessionHistory.MaximumEntries + 2);
        history = FarmSessionHistory.Reduce(new FarmSessionNoteRemoved(0), history, At(removal))!;

        var undone = FarmSessionHistory.Reduce(new StreamChangeUndone(1), history, At(removal + 1))!;

        undone.Entries.Count(entry => entry.Undone).ShouldEqual(0);
        undone.Entries.Single(entry => entry.UndoOf == 1).Id.ShouldEqual((long)removal);
    }

    [Fact]
    public void should_keep_no_history_of_a_sample_session() =>
        FarmSessionHistory.Reduce(new FarmSessionNoteAdded("note"), Started(true), At(1)).ShouldBeNull();
}
