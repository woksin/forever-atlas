using ForeverAtlas.Agenda.Pvp.History;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Agenda.Pvp.History.for_PvpBonusWeekNoteUndo;

public class when_deciding_the_undo_of_a_note_change
{
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly PvpBonusWeekNote first = new(workspace, "2030-01-08", "Alterac");
    static readonly PvpBonusWeekNote second = new(workspace, "2030-01-15", "Warsong");

    static WorkspaceContents Contents(bool deleted = false, bool demo = false) => new(workspace, deleted, [], [], demo);

    static PvpBonusWeekNoteEntry Change(PvpBonusWeekNote? before, PvpBonusWeekNote? after) => new(5, DateTimeOffset.UnixEpoch, before, after);

    [Fact]
    public void should_write_the_earlier_note_back_when_a_note_replaced_it()
    {
        var (compensation, problem) = PvpBonusWeekNoteUndo.Decide(Contents(), Change(first, second), second);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new PvpBonusWeekNoteSet("2030-01-08", "Alterac"));
    }

    [Fact]
    public void should_clear_the_note_when_the_change_set_the_first_one()
    {
        var (compensation, problem) = PvpBonusWeekNoteUndo.Decide(Contents(), Change(null, second), second);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new PvpBonusWeekNoteSet(null, null));
    }

    [Fact]
    public void should_write_the_note_back_when_the_change_cleared_it()
    {
        var (compensation, problem) = PvpBonusWeekNoteUndo.Decide(Contents(), Change(first, null), null);

        problem.ShouldBeNull();
        compensation.ShouldEqual(new PvpBonusWeekNoteSet("2030-01-08", "Alterac"));
    }

    [Fact]
    public void should_refuse_when_the_note_is_no_longer_as_the_change_left_it()
    {
        var (compensation, problem) = PvpBonusWeekNoteUndo.Decide(Contents(demo: true), Change(first, second), first);

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_in_a_demo_workspace()
    {
        var (compensation, problem) = PvpBonusWeekNoteUndo.Decide(Contents(demo: true), Change(first, second), second);

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.WorkspaceDemo);
    }

    [Fact]
    public void should_refuse_in_a_deleted_workspace()
    {
        var (compensation, problem) = PvpBonusWeekNoteUndo.Decide(Contents(deleted: true), Change(first, second), second);

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.WorkspaceInactive);
    }
}
