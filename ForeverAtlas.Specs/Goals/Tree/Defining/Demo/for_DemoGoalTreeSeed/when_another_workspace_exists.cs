using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree.Defining;
using ForeverAtlas.Goals.Tree.Defining.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Goals.Tree.Defining.Demo.for_DemoGoalTreeSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _otherEvents = [];

    async Task Because()
    {
        _events = [.. await new DemoGoalTreeSeed().Seed(context)];
        _otherEvents = [.. await new DemoGoalTreeSeed().Seed(otherContext)];
    }

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_derive_different_goal_identities_for_the_other_workspace() =>
        _events.Select(entry => ((AccountGoalDefined)entry.Event).GoalId.Value)
            .Intersect(_otherEvents.Select(entry => ((AccountGoalDefined)entry.Event).GoalId.Value)).ShouldBeEmpty();
}
