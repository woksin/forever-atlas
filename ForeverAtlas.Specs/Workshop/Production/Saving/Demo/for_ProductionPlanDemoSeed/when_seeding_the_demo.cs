using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workshop.Production.Saving.Demo;
using ForeverAtlas.Workspaces.Workspace;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Workshop.Production.Saving.Demo.for_ProductionPlanDemoSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new ProductionPlanDemoSeed().Seed(context)];

    [Fact] public void should_sit_after_the_market_seeds() =>
        new ProductionPlanDemoSeed().Position.ShouldEqual(800);

    [Fact] public void should_save_the_plan_then_index_it_in_the_workspace() =>
        _events.Select(entry => entry.Event.GetType().Name).ShouldEqual(new[]
        {
            nameof(PlanSaved), nameof(WorkspaceProductionPlanIndexed)
        });

    [Fact] public void should_save_on_a_plan_stream_derived_from_the_workspace_and_index_on_the_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldEqual(new[]
        {
            context.IdFor("plan", "sample-bolts").ToString(), workspace.ToString()
        });

    [Fact] public void should_save_the_sample_bolts_plan_for_two_bolts_by_the_tailor() =>
        $"{Saved.WorkspaceId}|{Saved.Name}|{Saved.Revision}|{Saved.Snapshot.Inputs.RecipeId}|{Saved.Snapshot.Inputs.Quantity}|{Saved.Snapshot.Inputs.CrafterId}|{Saved.Snapshot.OutputItemId}|{Saved.Snapshot.CatalogVersion}"
            .ShouldEqual($"{workspace}|Sample bolts for the expedition|{context.IdFor("plan-revision", "sample-bolts")}|{BoltOfSilkRecipe}|2|{context.Character(DemoAccountFixture.Aster)}|{BoltOfSilk}|{SyntheticCatalog.Version}");

    [Fact] public void should_index_the_saved_plan() =>
        ((WorkspaceProductionPlanIndexed)_events[1].Event).PlanId.ShouldEqual(context.IdFor("plan", "sample-bolts"));

    PlanSaved Saved => (PlanSaved)_events[0].Event;
}
