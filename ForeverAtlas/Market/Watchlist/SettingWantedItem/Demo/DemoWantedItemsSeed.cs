using ForeverAtlas.Accounts.Import.Demo;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Market.Watchlist.SettingWantedItem.Demo;

/// <summary>The demo characters' wanted items.</summary>
public sealed class DemoWantedItemsSeed : IDemoSeed
{
    public int Position => 730;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        // Player preferences in the demo only; the two items and their observations already exist in the fixture.
        yield return new(context.Workspace, new WantedItemSet(context.Character(Aster), Wand, 30, null));
        yield return new(context.Workspace, new WantedItemSet(context.Character(Ember), BoltOfMageweave, null, null));
    }
}
