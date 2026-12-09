using Cratis.Chronicle.Events;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Farming.Places.History;
using ForeverAtlas.Farming.Places.Removing;
using ForeverAtlas.Farming.Places.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Farming.Places.History.for_PlaceNoteHistory;

/// <summary>A note is added at 3 and removed at 5. A marker then names a change and is appended at some sequence.</summary>
public class when_an_undo_marker_follows
{
    static readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddHours(1);
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly PlaceNoteId note = new(Guid.NewGuid());

    // The undone change, the sequence of the marker, whether the add is marked undone, and what the removal is the undo of.
    public static TheoryData<string, long, ulong, bool, long?> Markers => new()
    {
        { "the marker follows the compensation of this slice's change", 3, 6, true, 3 },
        { "the undone change is ours but another event sits before the marker", 3, 9, true, null },
        { "another slice's marker follows its own compensation", 2, 9, false, null }
    };

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(workspace) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static PlaceNoteHistory History()
    {
        var saved = new PlaceNoteSaved(note, new(new PlaceZone("Elwynn Forest"), null, null, new PlaceNoteText("A note"), null));
        return PlaceNoteHistory.Reduce(new PlaceNoteRemoved(note), PlaceNoteHistory.Reduce(saved, null, At(3)), At(5));
    }

    // The first member names the case in the runner's output.
    [Theory]
    [MemberData(nameof(Markers))]
    public void should_mark_only_its_own_change_and_the_compensation_beside_the_marker(
        string reason, long changeId, ulong markerSequence, bool undone, long? undoOf)
    {
        var after = PlaceNoteHistory.Reduce(new ChangeUndone(changeId), History(), At(markerSequence))!;

        reason.ShouldNotBeNull();
        after.Find(3)!.Undone.ShouldEqual(undone);
        after.Find(3)!.UndoOf.ShouldBeNull();
        after.Find(5)!.Undone.ShouldBeFalse();
        after.Find(5)!.UndoOf.ShouldEqual(undoOf);
    }

    [Fact]
    public void should_show_a_later_member_of_a_group_what_the_earlier_undo_leaves()
    {
        var saved = new PlaceNoteSaved(note, new(new PlaceZone("Elwynn Forest"), null, null, new PlaceNoteText("A note"), null));
        var history = PlaceNoteHistory.Reduce(saved, null, At(3));

        var after = history.After(new PlaceNoteRemoved(note), 100, now).Undo(3, 101);

        after.AvailabilityOf(after.Find(3)!, now).ShouldEqual(UndoAvailability.Undone);
        after.AvailabilityOf(after.Find(100)!, now).ShouldEqual(UndoAvailability.NotSupported);
        after.Book!.Notes.Length.ShouldEqual(0);
    }
}
