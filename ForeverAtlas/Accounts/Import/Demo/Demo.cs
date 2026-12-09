using Cratis.Arc.Commands;
using Cratis.Types;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Accounts.Import.Demo;

[Command]
public record LoadDemoWorkspace
{
    internal const string FixtureName = "Demo workspace";

    public async Task<(WorkspaceId, IEnumerable<EventForEventSourceId>)> Handle(
        [GeneratedValue] WorkspaceId id, TimeProvider clock, ICommandPipeline pipeline, IInstancesOf<IDemoSeed> seeds,
        CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var export = DemoAccountFixture.Build(now, includeWorkspaceSamples: true);
        var context = DemoSeedContext.For(id, now, export, pipeline, cancellationToken);
        var items = (export.Items ?? []).Select(item => (Id: ItemInfoId.For(id, item.ItemId), Item: item)).ToArray();
        return (id, [new(id, new WorkspaceCreated(FixtureName, true)), .. ImportTranslation.Translate(id, export, isDemo: true),
            WorkspaceImportIndexed.For(id, export),
            .. items.Select(item => new EventForEventSourceId(item.Id, new ItemInfoObserved(id, item.Item))),
            new(id, new WorkspaceItemInfoIndexed([.. items.Select(item => new WorkspaceItemInfoEntry(item.Id.Value, item.Item.ObservedAt))])),
            .. await DemoSeedComposition.Compose(seeds, context)]);
    }
}
