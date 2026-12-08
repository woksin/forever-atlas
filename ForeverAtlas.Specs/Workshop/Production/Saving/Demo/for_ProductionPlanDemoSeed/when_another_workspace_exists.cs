using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workshop.Production.Saving.Demo;

namespace ForeverAtlas.Specs.Workshop.Production.Saving.Demo.for_ProductionPlanDemoSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ProductionPlanDemoSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace_its_characters_or_its_plan() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(otherContext.Characters.Values.Select(character => character.ToString())
            .Append(otherWorkspace.ToString()).Append(otherContext.IdFor("plan", "sample-bolts").ToString())).ShouldBeEmpty();

    [Fact] public void should_not_save_a_plan_for_the_other_workspace() =>
        ((PlanSaved)_events[0].Event).WorkspaceId.ShouldNotEqual(otherWorkspace);

    [Fact] public void should_derive_a_different_plan_and_revision_for_each_workspace() =>
        new[] { context.IdFor("plan", "sample-bolts"), context.IdFor("plan-revision", "sample-bolts") }
            .Intersect(new[] { otherContext.IdFor("plan", "sample-bolts"), otherContext.IdFor("plan-revision", "sample-bolts") }).ShouldBeEmpty();
}
