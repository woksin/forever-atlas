using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Milestones;
using ForeverAtlas.Goals.Milestones.Observing;
using ForeverAtlas.Goals.Milestones.Observing.Demo;
using ForeverAtlas.Goals.Tree.Defining.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Goals.Milestones.Observing.Demo.for_DemoGoalReachedSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _definitions = [];

    async Task Because()
    {
        _events = [.. await new DemoGoalReachedSeed().Seed(context)];
        _definitions = [.. await new DemoGoalTreeSeed().Seed(context)];
    }

    [Fact] public void should_sit_after_the_goal_tree() => new DemoGoalReachedSeed().Position.ShouldEqual(310);

    [Fact] public void should_observe_the_account_level_goal_on_the_workspace() =>
        $"{_events[0].EventSourceId}|{((GoalReachedObserved)_events[0].Event).Kind}"
            .ShouldEqual($"{workspace}|{GoalKind.Account}");

    [Fact] public void should_reach_the_goal_the_tree_defines_as_the_level_goal() =>
        ((GoalReachedObserved)_events[0].Event).GoalId.ShouldEqual(((ForeverAtlas.Goals.Tree.Defining.AccountGoalDefined)_definitions[1].Event).GoalId.Value);
}
