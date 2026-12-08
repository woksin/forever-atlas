using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Agenda.WeekPlan.History;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Agenda.WeekPlan.Moving;
using ForeverAtlas.Agenda.WeekPlan.Removing;
using ForeverAtlas.Agenda.WeekPlan.Restoring;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Agenda.WeekPlan.History.for_WeekBlockUndo;

public class when_deciding_the_undo_of_a_block_change
{
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly CharacterId _owner = CharacterId.New();
    static readonly WeekBlock _block = new(WeekBlockId.New(), _workspace, _owner, "raid", "Karazhan", "2031-06-02", 1140, 180, "manual", null, DateTimeOffset.UnixEpoch);

    [Fact]
    public void should_remove_a_placed_block() =>
        WeekBlockUndo.Decide(WeekBlockChangeSource.Placed, null, _block, Workspace(_owner)).Compensation.ShouldBeOfExactType<WeekBlockRemoved>();

    [Fact]
    public void should_move_a_moved_block_back() =>
        WeekBlockUndo.Decide(WeekBlockChangeSource.Moved, _block, _block with { Day = "2031-06-03" }, Workspace(_owner)).Compensation
            .ShouldEqual(new WeekBlockMoved("2031-06-02", 1140, 180));

    [Fact]
    public void should_restore_a_removed_block_with_the_time_it_was_placed() =>
        ((WeekBlockRestored)WeekBlockUndo.Decide(WeekBlockChangeSource.Removed, _block, null, Workspace(_owner)).Compensation!).PlacedAt
            .ShouldEqual(DateTimeOffset.UnixEpoch);

    [Fact]
    public void should_refuse_to_restore_a_block_whose_character_left_the_workspace()
    {
        var (compensation, problem) = WeekBlockUndo.Decide(WeekBlockChangeSource.Removed, _block, null, Workspace());

        compensation.ShouldBeNull();
        problem.ShouldEqual(WeekBlockUndo.OwnerGone);
    }

    [Fact]
    public void should_refuse_to_undo_a_restoration() =>
        WeekBlockUndo.Decide(WeekBlockChangeSource.Restored, null, _block, Workspace(_owner)).Problem.ShouldEqual(WeekBlockUndo.CannotBeUndone);

    static WorkspaceContents Workspace(params CharacterId[] characters) =>
        new(_workspace, false, [.. characters.Select(character => character.Value)], []);
}
