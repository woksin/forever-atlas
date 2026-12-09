using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.GoalClosing;
using ForeverAtlas.Progression.Gear.GoalSetting;
using ForeverAtlas.Progression.Gear.History;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Progression.Gear.History.for_GearGoalHistory;

public class when_replaying_the_stream
{
    const int Head = 1;
    const int Chest = 5;

    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly CharacterId _character = CharacterId.New();

    static EventContext At(ulong sequence) => EventContext.EmptyWithEventSourceId(_character) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    static GearGoalHistory TwoGoals() => GearGoalHistory.Reduce(
        new GearUpgradeGoalSet(Chest, 5002, null), GearGoalHistory.Reduce(new GearUpgradeGoalSet(Head, 5001, null), null, At(3)), At(4))!;

    [Fact]
    public void should_yield_the_rows_the_legacy_journal_yields_for_the_same_events()
    {
        StreamChanges? legacy = null;
        GearGoalHistory? history = null;
        void Set(ulong sequence, int slot, int item)
        {
            legacy = StreamChanges.Reduce(new GearUpgradeGoalSet(slot, item, null), legacy, At(sequence));
            history = GearGoalHistory.Reduce(new GearUpgradeGoalSet(slot, item, null), history, At(sequence));
        }

        void Close(ulong sequence, int slot)
        {
            legacy = StreamChanges.Reduce(new GearUpgradeGoalClosed(slot, GearGoalCloseReason.Abandoned), legacy, At(sequence));
            history = GearGoalHistory.Reduce(new GearUpgradeGoalClosed(slot, GearGoalCloseReason.Abandoned), history, At(sequence));
        }

        // Closing a slot without an open goal changes nothing and is not a row, before and after the stream has rows.
        Close(2, Head);
        Set(3, Head, 5001);
        Set(4, Chest, 5002);
        Set(5, Head, 5003);
        Close(6, Chest);
        Close(7, Chest);
        var restored = new GearGoalSlotRestored(Head, history!.Find(5)!.Before);
        legacy = StreamChanges.Reduce(restored, legacy, At(8));
        history = GearGoalHistory.Reduce(restored, history, At(8));
        legacy = StreamChanges.Reduce(new StreamChangeUndone(5), legacy)!;
        history = GearGoalHistory.Reduce(new StreamChangeUndone(5), history, At(9))!;

        history.ToChanges().ShouldRenderAs(
            legacy, new GearGoalChangeSource(), _workspace, new WorkspaceContents(_workspace, false, [_character.Value], []));
        for (var index = 0; index < legacy.Entries.Length; index++)
        {
            var expected = legacy.Entries[index].Gear!;
            var actual = history.Entries[index];
            actual.Slot.Value.ShouldEqual(expected.Slot);
            actual.Before.SequenceEqual(expected.Before).ShouldBeTrue();
            actual.After.SequenceEqual(expected.After).ShouldBeTrue();
        }
    }

    [Fact]
    public void should_only_take_the_entry_just_before_the_marker_as_the_undo()
    {
        // Another slice's compensation sits between the newest goal change and the marker.
        var undone = GearGoalHistory.Reduce(new StreamChangeUndone(3), TwoGoals(), At(9))!;

        undone.Entries.Single(entry => entry.Undone).Id.ShouldEqual(3L);
        undone.Entries.Count(entry => entry.UndoOf is not null).ShouldEqual(0);
    }

    [Fact]
    public void should_leave_every_entry_as_it_was_for_a_marker_of_another_slice()
    {
        var history = TwoGoals();

        var after = GearGoalHistory.Reduce(new StreamChangeUndone(1), history, At(9))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }

    [Fact]
    public void should_forget_the_history_with_its_character() =>
        GearGoalHistory.Reduce(new WorkspaceItemRemoved(), TwoGoals()).ShouldBeNull();
}
