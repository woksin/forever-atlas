using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Inventory.Reservations.Reserve.Demo;

/// <summary>The demo's sample earmark of mageweave cloth for tailoring.</summary>
public sealed class ItemReserveDemoSeed : IDemoSeed
{
    public int Position => 110;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        yield return new(ItemReserveId.For(context.Workspace, MageweaveCloth), new ItemReserveSet(context.Workspace, MageweaveCloth, 5, "Sample tailoring stock"));
    }
}
