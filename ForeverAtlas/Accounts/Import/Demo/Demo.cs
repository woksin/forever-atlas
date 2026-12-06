using Cratis.Types;
using ForeverAtlas.Content.Fixture.Loading;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;

namespace ForeverAtlas.Accounts.Import.Demo;

[Command]
public record LoadDemoWorkspace
{
    public async Task<(WorkspaceId, IEnumerable<EventForEventSourceId>)> Handle([GeneratedValue] WorkspaceId id, TimeProvider clock, IReadModels readModels, IInstancesOf<IDemoSeed> seeds)
    {
        var now = clock.GetUtcNow();
        var content = await LoadContentFixture.MissingSeeds(readModels, now);
        var export = DemoAccountFixture.Build(now, includeWorkspaceSamples: true);
        var items = (export.Items ?? []).Select(item => (Id: ItemInfoId.For(id, item.ItemId), Item: item)).ToArray();
        return (id, [new(id, new WorkspaceCreated("Demo workspace", true)), .. ImportTranslation.Translate(id, export, isDemo: true),
            WorkspaceImportIndexed.For(id, export),
            .. items.Select(item => new EventForEventSourceId(item.Id, new ItemInfoObserved(id, item.Item))),
            new(id, new WorkspaceItemInfoIndexed([.. items.Select(item => new WorkspaceItemInfoEntry(item.Id.Value, item.Item.ObservedAt))])),
            .. DemoInventory.Events(id, ImportBatchId.For(id, export.BatchId), now),
            .. DemoActivities.Events(id, now),
            .. DemoGoals.Events(id, now),
            .. DemoJournal.Events(id),
            .. DemoEconomy.Events(id, export),
            .. DemoAuctionHistory.Events(id, export),
            .. DemoMarket.Events(id, now),
            .. DemoWorkshop.Events(id),
            .. DemoRosterPlans.Events(id),
            .. seeds.SelectMany(seed => seed.Events(id, now)),
            new(id, new NotificationDeliveryPreferencesSet(true, 22 * 60, 7 * 60, 0b0111110, true)),
            .. content.Events]);
    }
}
