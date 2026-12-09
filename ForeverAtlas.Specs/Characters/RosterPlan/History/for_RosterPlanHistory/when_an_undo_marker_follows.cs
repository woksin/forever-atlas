using Cratis.Chronicle.Events;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan.History;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.Journal;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Plan = ForeverAtlas.Characters.RosterPlan.RosterPlan;

namespace ForeverAtlas.Specs.Characters.RosterPlan.History.for_RosterPlanHistory;

public class when_an_undo_marker_follows
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly CharacterId character = new(Guid.NewGuid());
    static readonly Plan crafter = new(["Alchemy"], [], [CharacterRole.Crafter]);
    static readonly Plan banker = new([], [], [CharacterRole.Banker]);

    static EventContext At(ulong sequence) =>
        EventContext.EmptyWithEventSourceId(new ChangeStreamId(character.Value)) with { Occurred = DateTimeOffset.UnixEpoch, SequenceNumber = sequence };

    // Sequence 3 sets a plan, 5 replaces it, 6 restores the first.
    static RosterPlanHistory Stored()
    {
        var history = RosterPlanHistory.Reduce(new RosterPlanSet(workspace, crafter), null, At(3));
        history = RosterPlanHistory.Reduce(new RosterPlanSet(workspace, banker), history, At(5));
        return RosterPlanHistory.Reduce(new RosterPlanRestored(workspace, crafter), history, At(6))!;
    }

    [Fact]
    public void should_mark_its_own_change_undone_and_the_entry_just_before_the_marker_as_the_undo()
    {
        var after = RosterPlanHistory.Reduce(new StreamChangeUndone(5), Stored(), At(7))!;

        after.Find(5)!.Undone.ShouldBeTrue();
        after.Find(6)!.UndoOf.ShouldEqual(5L);
        after.Find(3)!.Undone.ShouldBeFalse();
        after.Find(3)!.UndoOf.ShouldBeNull();
    }

    [Theory]
    [InlineData(5L, 9UL)] // Another slice's compensation sits between the roster plan entry and the marker.
    [InlineData(6L, 7UL)] // The adjacent entry is not newer than the change the marker names.
    public void should_not_tag_an_entry_as_the_undo_unless_it_is_adjacent_and_newer(long changeId, ulong marker)
    {
        var after = RosterPlanHistory.Reduce(new StreamChangeUndone(changeId), Stored(), At(marker))!;

        after.Find(changeId)!.Undone.ShouldBeTrue();
        after.Entries.Any(entry => entry.UndoOf is not null).ShouldBeFalse();
    }

    [Fact]
    public void should_leave_every_entry_as_it_was_when_the_marker_names_another_slices_change()
    {
        var history = Stored();

        var after = RosterPlanHistory.Reduce(new StreamChangeUndone(4), history, At(12))!;

        after.Entries.SequenceEqual(history.Entries).ShouldBeTrue();
    }

    [Fact]
    public void should_drop_the_history_when_the_workspace_removes_the_character() =>
        RosterPlanHistory.Reduce(new WorkspaceItemRemoved(), Stored()).ShouldBeNull();
}
