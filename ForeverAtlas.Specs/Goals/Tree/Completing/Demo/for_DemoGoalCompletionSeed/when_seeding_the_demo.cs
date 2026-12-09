using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Completing.Demo;
using ForeverAtlas.Goals.Tree.Defining.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Goals.Tree.Completing.Demo.for_DemoGoalCompletionSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _definitions = [];

    async Task Because()
    {
        _events = [.. await new DemoGoalCompletionSeed().Seed(context)];
        _definitions = [.. await new DemoGoalTreeSeed().Seed(context)];
    }

    [Fact] public void should_sit_after_the_reached_goal() => new DemoGoalCompletionSeed().Position.ShouldEqual(320);

    [Fact] public void should_mark_one_goal_complete_on_the_workspace() =>
        $"{_events[0].EventSourceId}|{((AccountGoalCompletionMarked)_events[0].Event).Completed}".ShouldEqual($"{workspace}|True");

    [Fact] public void should_complete_the_goal_the_tree_defines_as_the_field_map() =>
        ((AccountGoalCompletionMarked)_events[0].Event).GoalId.Value.ShouldEqual(
            ((ForeverAtlas.Goals.Tree.Defining.AccountGoalDefined)_definitions[2].Event).GoalId.Value);
}
