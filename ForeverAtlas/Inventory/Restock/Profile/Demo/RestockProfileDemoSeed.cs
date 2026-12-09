using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Inventory.Restock.Profile.Demo;

/// <summary>The demo's sample restock profile for the tailor.</summary>
public sealed class RestockProfileDemoSeed : IDemoSeed
{
    public int Position => 120;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var tailor = context.Character(Aster);
        yield return new(RestockProfileId.For(context.Workspace, tailor), new RestockProfileSaved(context.Workspace, tailor,
            [new(SilkCloth, "Silk Cloth", 60, "Sample workshop supplies"), new(BoltOfMageweave, "Bolt of Mageweave", 2, null),
             new(SilkenThread, "Silken Thread", 12, "Sample vendor run"), new(DemoObservations.HealingDraught, DemoObservations.HealingDraughtName, 10, null)]));
    }
}
