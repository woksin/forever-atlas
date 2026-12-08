using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Professions.Catalog;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Workshop.Production.Saving.Demo;

/// <summary>The demo's saved sample production plan and its workspace index entry.</summary>
public sealed class ProductionPlanDemoSeed : IDemoSeed
{
    public int Position => 800;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var workspace = context.Workspace;
        var crafter = context.Character(Aster);
        var inputs = new PlanInputs(BoltOfSilkRecipe, 2, FixtureMarketProvider.HordeMarketKey.Value, crafter);
        var plan = new ProductionPlan(ProductionPlan.Ready, inputs.RecipeId, "Bolt of Silk Cloth", inputs.Quantity,
            crafter, "Demo Aster", "Sample producer", 0, 0, null,
            [new(1, inputs.RecipeId, "Bolt of Silk Cloth", 2, "Demo Aster", false, "Sample craft step") { CrafterId = crafter }],
            [], [], ["Sample plan using 8 Silk Cloth from Demo Aster's bags."], []);
        var snapshot = new PlanSnapshot(inputs, BoltOfSilk, plan.RecipeName, 2, SyntheticCatalog.Version, plan, [new(SilkCloth, "Silk Cloth", 8)]);
        var id = new PlanId(context.IdFor("plan", "sample-bolts"));
        yield return new(id, new PlanSaved(workspace, "Sample bolts for the expedition", snapshot, context.IdFor("plan-revision", "sample-bolts"), snapshot.Fingerprint([])));
        yield return new(workspace, new WorkspaceProductionPlanIndexed(id.Value));
    }
}
