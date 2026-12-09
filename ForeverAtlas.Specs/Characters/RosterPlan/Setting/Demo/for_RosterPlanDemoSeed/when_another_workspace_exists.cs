using ForeverAtlas.Characters.RosterPlan.Setting;
using ForeverAtlas.Characters.RosterPlan.Setting.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Characters.RosterPlan.Setting.Demo.for_RosterPlanDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new RosterPlanDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_or_its_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_not_set_a_plan_for_the_other_workspace() =>
        _events.Select(entry => ((RosterPlanSet)entry.Event).WorkspaceId).Contains(otherWorkspace).ShouldBeFalse();
}
