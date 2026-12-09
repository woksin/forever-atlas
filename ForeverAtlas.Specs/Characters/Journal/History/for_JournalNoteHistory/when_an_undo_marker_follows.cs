using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Adding;
using ForeverAtlas.Characters.Journal.Deleting;
using ForeverAtlas.Characters.Journal.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Characters.Journal.History.for_JournalNoteHistory;

/// <summary>A note is added at 3 and deleted at 5. A marker then names a change and is appended at some sequence.</summary>
public class when_an_undo_marker_follows
{
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddHours(1);
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly JournalNoteId note = new(Guid.NewGuid());
    static readonly JournalNoteAdded added = new(note, new CharacterId(Guid.NewGuid()), new(new JournalNoteText("A note"), [], null, null));

    // The undone change, the sequence of the marker, whether the add is marked undone, and what the deletion is the undo of.
    public static TheoryData<string, long, ulong, bool, long?> Markers => new()
    {
        { "the marker follows the compensation of this slice's change", 3, 6, true, 3 },
        { "the undone change is ours but another event sits before the marker", 3, 9, true, null },
        { "another slice's marker follows its own compensation", 2, 9, false, null }
    };

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static JournalNoteHistory History() =>
        JournalNoteHistory.Reduce(new JournalNoteDeleted(note), JournalNoteHistory.Reduce(added, null, At(3)), At(5));

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Markers))]
    public void should_mark_only_its_own_change_and_the_compensation_beside_the_marker(
        string reason, long changeId, ulong markerSequence, bool undone, long? undoOf)
    {
        var after = JournalNoteHistory.Reduce(new ChangeUndone(changeId), History(), At(markerSequence))!;

        reason.ShouldNotBeNull();
        after.Find(3)!.Undone.ShouldEqual(undone);
        after.Find(3)!.UndoOf.ShouldBeNull();
        after.Find(5)!.Undone.ShouldBeFalse();
        after.Find(5)!.UndoOf.ShouldEqual(undoOf);
    }

    [Fact]
    public void should_show_a_later_member_of_a_group_what_the_earlier_undo_leaves()
    {
        var history = JournalNoteHistory.Reduce(added, null, At(3));

        var after = history.After(new JournalNoteDeleted(note), 100, now).Undo(3, 101);

        after.AvailabilityOf(after.Find(3)!, now).ShouldEqual(UndoAvailability.Undone);
        after.AvailabilityOf(after.Find(100)!, now).ShouldEqual(UndoAvailability.NotSupported);
        after.Book!.Notes.Length.ShouldEqual(0);
    }
}
