using ForeverAtlas.Progression.Reputation.TurnIns;
using ForeverAtlas.Progression.Reputation.TurnIns.History;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Progression.Reputation.TurnIns.Removing;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Specs.Progression.Reputation.TurnIns.History.for_TurnInUndo;

public class when_deciding_the_undo_of_a_recipe_change
{
    const int Faction = 9920001;

    static readonly WorkspaceId _workspace = WorkspaceId.New();

    static TurnInRecipe Recipe(int reputation, int faction = Faction) => new(faction, 4001, "Fixture Token", 5, reputation, null);

    static TurnInEntry Change(TurnInRecipe? before, TurnInRecipe? after) => new(3, DateTimeOffset.UnixEpoch, Faction, before, after);

    static TurnInRecipeBook Book(params TurnInRecipe[] recipes) => new(_workspace, recipes);

    [Fact]
    public void should_write_the_earlier_recipe_back_when_a_recipe_replaced_it()
    {
        var (compensation, problem) = TurnInUndo.Decide(_workspace.Value, _workspace, false, Change(Recipe(75), Recipe(250)), Book(Recipe(250)));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new ReputationTurnInSaved(_workspace, Recipe(75)));
    }

    [Fact]
    public void should_remove_the_recipe_when_the_change_wrote_the_first_one()
    {
        var (compensation, problem) = TurnInUndo.Decide(_workspace.Value, _workspace, false, Change(null, Recipe(250)), Book(Recipe(250)));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new ReputationTurnInRemoved(_workspace, Faction));
    }

    [Fact]
    public void should_write_the_recipe_back_when_the_change_removed_it()
    {
        var (compensation, problem) = TurnInUndo.Decide(_workspace.Value, _workspace, false, Change(Recipe(75), null), Book());

        problem.ShouldBeNull();
        compensation.ShouldEqual(new ReputationTurnInSaved(_workspace, Recipe(75)));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void should_refuse_in_a_demo_workspace_and_on_a_stream_that_is_not_the_workspace(bool isDemo, bool anotherStream)
    {
        var (compensation, problem) = TurnInUndo.Decide(
            anotherStream ? Guid.NewGuid() : _workspace.Value, _workspace, isDemo, Change(Recipe(75), Recipe(250)), Book(Recipe(250)));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_when_the_recipe_is_no_longer_as_the_change_left_it()
    {
        var (compensation, problem) = TurnInUndo.Decide(_workspace.Value, _workspace, false, Change(Recipe(75), Recipe(250)), Book(Recipe(500)));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }

    [Fact]
    public void should_refuse_writing_a_removed_recipe_back_when_the_book_is_full()
    {
        var others = Enumerable.Range(1, TurnInRecipeBook.MaximumEntries).Select(index => Recipe(75, Faction + index)).ToArray();

        var (compensation, problem) = TurnInUndo.Decide(_workspace.Value, _workspace, false, Change(Recipe(75), null), Book(others));

        compensation.ShouldBeNull();
        problem.ShouldEqual(UndoProblem.StateChanged);
    }
}
