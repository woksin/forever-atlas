using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Raids;
using ForeverAtlas.Progression.Raids.Planning;
using ForeverAtlas.Progression.Raids.Planning.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Progression.Raids.Planning.Demo.for_RaidPlanDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new RaidPlanDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_or_an_id_derived_from_it() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString()).Append(new RaidPlanId(otherContext.IdFor("raid-plan", "fixture-vault")).ToString())).ShouldBeEmpty();

    [Fact] public void should_not_plan_the_other_workspaces_characters() =>
        _events.SelectMany(entry => ((RaidPlanCreated)entry.Event).Characters).Intersect(otherContext.Characters.Values).ShouldBeEmpty();
}
