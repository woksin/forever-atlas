using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Goals.Milestones.Observing;
using ForeverAtlas.Goals.Milestones.Observing.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Goals.Milestones.Observing.Demo.for_DemoGoalReachedSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];
    EventForEventSourceId[] _otherEvents = [];

    async Task Because()
    {
        _events = [.. await new DemoGoalReachedSeed().Seed(context)];
        _otherEvents = [.. await new DemoGoalReachedSeed().Seed(otherContext)];
    }

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_reach_the_goal_the_other_workspace_derives() =>
        ((GoalReachedObserved)_events[0].Event).GoalId.ShouldNotEqual(((GoalReachedObserved)_otherEvents[0].Event).GoalId);
}
