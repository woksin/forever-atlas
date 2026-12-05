using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Storage.Advising;

/// <summary>Read-only storage advice derived from existing workspace observations and commitments.</summary>
[ReadModel]
public record StorageOverview(bool IsDemo, StorageCharacter[] Characters, StorageConsolidation[] Consolidation)
{
    public static ISubject<IEnumerable<StorageOverview>> StorageForWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
        {
            return Observable.Return<IEnumerable<StorageOverview>>([]).AsLiveQuery();
        }

        return models.Observe<WorkspaceContents>(workspace => workspace.Id == workspaceId)
            .Select(workspaces => workspaces.SingleOrDefault(workspace => !workspace.IsDeleted))
            .DistinctUntilChanged(workspace => workspace?.IsDemo)
            .Select(workspace => workspace is null
                ? Observable.Return<IEnumerable<StorageOverview>>([])
                : ObserveStorage(workspace, models, clock))
            .Switch()
            .AsLiveQuery();
    }

    static IObservable<IEnumerable<StorageOverview>> ObserveStorage(WorkspaceContents workspace, IReadModels models, TimeProvider clock)
    {
        var id = workspace.Id;
        var commitments = Observable.CombineLatest(
            models.Observe<SavedPlan>(plan => plan.WorkspaceId == id),
            models.Observe<ItemReserve>(reserve => reserve.WorkspaceId == id),
            models.Observe<RestockProfile>(profile => profile.WorkspaceId == id),
            models.Observe<CharacterGearSets>(sets => sets.WorkspaceId == id),
            models.Observe<MailRoutingRule>(rule => rule.WorkspaceId == id),
            (plans, reserves, restock, gearSets, routes) => StorageCommitments.From(plans, reserves, restock, gearSets, routes));

        return Observable.CombineLatest(
            models.Observe<CharacterDetail>(character => character.WorkspaceId == id && character.IsDemo == workspace.IsDemo),
            models.Observe<CharacterOutgoingMail>(mail => mail.WorkspaceId == id),
            models.Observe<CharacterStorageCapacity>(capacity => capacity.WorkspaceId == id),
            ItemInfo.ItemInfoInWorkspace(id, models),
            commitments,
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromHours(1)),
            (characters, outgoing, capacity, items, needs, _) => (IEnumerable<StorageOverview>)
                [StorageAdvice.Compose(workspace.IsDemo, characters, outgoing, capacity, items, needs, clock.GetUtcNow())]);
    }
}

public record StorageCharacter(
    CharacterId CharacterId, string Name, StorageSpace Bags, StorageSpace Bank, long? VendorTotalCopper, StorageVendorItem[] VendorItems);

public record StorageSpace(ObservedSectionAge Age, int? Capacity, int? FreeSlots,
    ObservedSectionAge CapacityAge, StorageSpecialContainer[] SpecialContainers,
    SourceName? CapacitySource = null, int? MainBankFreeSlots = null)
{
    internal StorageSlotObservation? GeneralPurpose { get; init; }
}

public record StorageSpecialContainer(int Id, int? BagSubclass, int Capacity, int? FreeSlots);

public record StorageVendorItem(
    int ItemId, string? ItemName, long Quantity, bool IsCandidate, int? Quality, long? UnitCopper, long? ValueCopper, DateTimeOffset? CatalogObservedAt);

public record StorageConsolidation(
    int ItemId, string? ItemName, long Held, long PlanNeed, long RestockNeed, long Surplus, int? StackSize, StoragePartialStacks[] PartialStacks);

public record StoragePartialStacks(CharacterId CharacterId, string CharacterName, string Location, int Count);
