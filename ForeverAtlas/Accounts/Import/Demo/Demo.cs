using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Progression.Leveling.Ordering;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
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
    internal const string FixtureName = "Demo workspace";

    public async Task<(WorkspaceId, IEnumerable<EventForEventSourceId>)> Handle([GeneratedValue] WorkspaceId id, TimeProvider clock, IReadModels readModels)
    {
        var now = clock.GetUtcNow();
        var content = await LoadContentFixture.MissingSeeds(readModels, now);
        var export = DemoAccountFixture.Build(now, includeWorkspaceSamples: true);
        var items = (export.Items ?? []).Select(item => (Id: ItemInfoId.For(id, item.ItemId), Item: item)).ToArray();
        return (id, [new(id, new WorkspaceCreated(FixtureName, true)), .. ImportTranslation.Translate(id, export, isDemo: true),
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
            new(id, new LevelingQueueOrderSet([CharacterId.For(id, Alias, Ember), CharacterId.For(id, Alias, "demo-quill"), CharacterId.For(id, Alias, Aster)])),
            new(id, new PlayWindowsSet([new(2, 18 * 60, 120), new(4, 18 * 60, 120), new(6, 14 * 60, 240)])),
            new(id, new NotificationDeliveryPreferencesSet(true, 22 * 60, 7 * 60, 0b0111110, true)),
            .. content.Events]);
    }
}
