using System.Globalization;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Recap.WeeklyReview.Reflection.History;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Specs.Recap.WeeklyReview.Reflection.History.for_WeeklyReflectionUndo;

public class when_deciding_the_undo_of_a_reflection_change
{
    const string Week = "2030-01-07";
    static readonly WorkspaceId workspace = WorkspaceId.New();
    static readonly WeeklyReflection first = new(Week, "Farming", "", "");
    static readonly WeeklyReflection second = new(Week, "Farming", "Raids", "");

    static WorkspaceContents Contents(bool deleted = false, bool demo = false) => new(workspace, deleted, [], [], demo);

    static WeeklyReflectionBook Book(params WeeklyReflection[] weeks) => new(workspace, weeks);

    static WeeklyReflectionEntry Change(WeeklyReflection? before, WeeklyReflection? after) => new(5, DateTimeOffset.UnixEpoch, Week, before, after);

    [Fact]
    public void should_write_the_earlier_reflection_back_when_an_edit_replaced_it()
    {
        var (compensation, problem) = WeeklyReflectionUndo.Decide(Contents(), Change(first, second), Book(second));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new WeeklyReflectionSaved(first));
    }

    [Fact]
    public void should_clear_the_week_when_the_change_saved_its_first_reflection()
    {
        var (compensation, problem) = WeeklyReflectionUndo.Decide(Contents(), Change(null, second), Book(second));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new WeeklyReflectionSaved(WeeklyReflection.Blank(Week)));
    }

    [Fact]
    public void should_write_the_reflection_back_when_the_change_cleared_the_week()
    {
        var (compensation, problem) = WeeklyReflectionUndo.Decide(Contents(), Change(first, null), Book());

        problem.ShouldBeNull();
        compensation.ShouldEqual(new WeeklyReflectionSaved(first));
    }

    [Fact]
    public void should_refuse_when_the_week_is_no_longer_as_the_change_left_it()
    {
        var (compensation, problem) = WeeklyReflectionUndo.Decide(Contents(), Change(first, second), Book(first));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_restoring_a_cleared_week_when_the_book_is_full()
    {
        var others = Enumerable.Range(0, WeeklyReflectionBook.MaximumWeeks)
            .Select(index => new WeeklyReflection(
                new DateOnly(2010, 1, 4).AddDays(7 * index).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), "Farming", "", "")).ToArray();

        var (compensation, problem) = WeeklyReflectionUndo.Decide(Contents(), Change(first, null), Book(others));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_in_a_demo_workspace_before_looking_at_the_week()
    {
        var (compensation, problem) = WeeklyReflectionUndo.Decide(Contents(demo: true), Change(first, second), Book(first));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.WorkspaceDemo);
    }

    [Fact]
    public void should_refuse_in_a_deleted_workspace()
    {
        var (compensation, problem) = WeeklyReflectionUndo.Decide(Contents(deleted: true), Change(first, second), Book(second));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.WorkspaceInactive);
    }
}
