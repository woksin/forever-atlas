using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Tree.Completing;
using ForeverAtlas.Goals.Tree.Completing.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Goals.Tree.Completing.Demo.for_DemoGoalCompletionSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _otherEvents = [];

    async Task Because()
    {
        _events = [.. await new DemoGoalCompletionSeed().Seed(context)];
        _otherEvents = [.. await new DemoGoalCompletionSeed().Seed(otherContext)];
    }

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_complete_the_goal_the_other_workspace_derives() =>
        ((AccountGoalCompletionMarked)_events[0].Event).GoalId.Value.ShouldNotEqual(((AccountGoalCompletionMarked)_otherEvents[0].Event).GoalId.Value);
}
