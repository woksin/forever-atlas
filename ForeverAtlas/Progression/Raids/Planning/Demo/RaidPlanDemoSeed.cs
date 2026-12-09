using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;

namespace ForeverAtlas.Progression.Raids.Planning.Demo;

/// <summary>The demo's sample raid plan for the tailor and the courier.</summary>
public sealed class RaidPlanDemoSeed : IDemoSeed
{
    public int Position => 220;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) =>
        Task.FromResult<IEnumerable<EventForEventSourceId>>([new(new RaidPlanId(context.IdFor("raid-plan", "fixture-vault")),
            new RaidPlanCreated(context.Workspace, "fx-vault", "Fixture Vault", context.Now.AddDays(2), "UTC",
                [context.Character(Aster), context.Character(Ember)], FixtureCatalog.Build, FixtureCatalog.Version.Version))]);
}
