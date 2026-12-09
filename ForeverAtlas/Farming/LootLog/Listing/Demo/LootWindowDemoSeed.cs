using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Farming.LootLog.Listing.Demo;

/// <summary>The demo's one sample loot window and its workspace index entry.</summary>
public sealed class LootWindowDemoSeed : IDemoSeed
{
    public int Position => 550;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var workspace = context.Workspace;
        var export = context.Export;
        var now = export.ExportedAt;
        var window = new LootWindowObservation("sample-loot-1", now.AddDays(-1), 9952013, false,
            [new("Creature", 9952014, "Sample Hall Steward", [new(900001, 4), new(900002, 2)])]);
        var id = LootWindowId.For(workspace, window.RecordId);
        var provenance = new LootLogProvenance(context.Batch, export.Source.Id, export.Source.Version, export.Game.Build);
        yield return new(id, new LootWindowObserved(workspace, window, provenance));
        yield return new(workspace, new WorkspaceLootWindowsIndexed([id.Value]));
    }
}
