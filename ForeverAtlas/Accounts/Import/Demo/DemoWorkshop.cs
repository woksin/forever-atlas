using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workshop.Production.Plan;
using ForeverAtlas.Workshop.Production.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Accounts.Import.Demo;

internal static class DemoWorkshop
{
    internal static IEnumerable<EventForEventSourceId> Events(WorkspaceId workspace)
    {
        var crafter = CharacterId.For(workspace, Alias, Aster);
        var inputs = new PlanInputs(BoltOfSilkRecipe, 2, FixtureMarketProvider.HordeMarketKey.Value, crafter);
        var plan = new ProductionPlan(ProductionPlan.Ready, inputs.RecipeId, "Bolt of Silk Cloth", inputs.Quantity,
            crafter, "Demo Aster", "Sample producer", 0, 0, null,
            [new(1, inputs.RecipeId, "Bolt of Silk Cloth", 2, "Demo Aster", false, "Sample craft step") { CrafterId = crafter }],
            [], [], ["Sample plan using 8 Silk Cloth from Demo Aster's bags."], []);
        var snapshot = new PlanSnapshot(inputs, BoltOfSilk, plan.RecipeName, 2, Version, plan, [new(SilkCloth, "Silk Cloth", 8)]);
        var id = PlanId.New();
        yield return new(id, new PlanSaved(workspace, "Sample bolts for the expedition", snapshot, Guid.NewGuid(), snapshot.Fingerprint()));
        yield return new(workspace, new WorkspaceProductionPlanIndexed(id.Value));
    }
}
