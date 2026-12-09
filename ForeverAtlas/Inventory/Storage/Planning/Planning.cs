using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Stock.Claims;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Inventory.Transfers.Checklist;
using ForeverAtlas.Market.Selling.Advisor;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Inventory.Storage.Planning;

/// <summary>A manual, point-in-time plan; no action reserves storage or changes stock.</summary>
[ReadModel]
public record SpacePlan(WorkspaceId WorkspaceId, CharacterId CharacterId, SpaceReading Bags, SpaceReading Bank,
    DateTimeOffset? ItemsObservedAt, bool HasCurrentItems, SpaceAction[] Actions)
{
    [NotAnExport("Reads per-character bag and bank space for in-app planning.")]
    public static async Task<SpacePlan?> SpacePlanForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return null;
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value);
        if (workspace is not { IsDeleted: false } || !WorkspaceContents.OwnsCharacter(workspace, characterId)) return null;

        var snapshot = await AccountSnapshot.Load(workspaceId, models, clock);
        var characters = snapshot.Characters.Where(character => character.IsDemo == workspace.IsDemo).ToArray();
        if (characters.FirstOrDefault(character => character.Id == characterId) is not { } source) return null;
        var capacities = (await models.Current<CharacterStorageCapacity>(row => row.WorkspaceId == workspaceId)).ToDictionary(row => row.Id);
        var capacity = capacities.GetValueOrDefault(source.Id);
        var now = snapshot.Now;
        var bagStock = source.Bags;
        var stacksObservedAt = SpaceCapacity.ObservedBy(bagStock?.ObservedAt, now);
        var hasCurrentItems = bagStock is { Completeness: not SectionCompleteness.Unknown, Items: not null } &&
            SpaceCapacity.Current(stacksObservedAt, now);
        var plan = new SpacePlan(workspaceId, source.Id, SpaceCapacity.Bags(capacity?.Bags, now), SpaceCapacity.Bank(capacity?.Bank, now),
            stacksObservedAt, hasCurrentItems, []);
        if (!hasCurrentItems || bagStock?.Items is null || !bagStock.Items.Any()) return plan;

        return plan with { Actions = await ActionsFor(workspaceId, bagStock, new(source, snapshot with { Characters = characters }, capacities), models, clock) };
    }

    static async Task<SpaceAction[]> ActionsFor(WorkspaceId workspaceId, InventorySection bagStock, PlanInputs plan, IReadModels models, TimeProvider clock)
    {
        var (source, snapshot, capacities) = plan;
        var characters = snapshot.Characters.ToArray();
        var now = snapshot.Now;
        var outgoing = (await models.Current<CharacterOutgoingMail>(row => row.WorkspaceId == workspaceId)).ToDictionary(row => row.Id);
        var stacks = SpaceStacks.InBags(bagStock, outgoing.GetValueOrDefault(source.Id), now);
        if (stacks.Length == 0) return [];

        var intent = await TransferIntent.Load(workspaceId, characters, models);
        var claims = await StockClaimSources.Load(workspaceId, snapshot, new([], intent.Restock, intent.Plans), models);
        var items = (await models.Current<ItemInfo>(row => row.WorkspaceId == workspaceId)).Select(row => row.Observation)
            .Where(item => item.ObservedAt <= now).ToDictionary(item => item.ItemId);
        var sell = (await SellAdvice.Calculate(workspaceId, source.Id, models, clock, allowFixture: false))
            .Where(row => row.Location == InventoryLocation.Bags).ToDictionary(row => row.StackNumber);
        var routes = await models.Current<MailRoutingRule>(row => row.WorkspaceId == workspaceId);
        var protectedItems = routes.SelectMany(row => row.ItemIds).ToHashSet();
        var destinations = new SpaceDestinations(source, characters, capacities, outgoing, intent, now);
        return new SpaceActions(destinations, claims, items, sell, protectedItems, bagStock).Rank(stacks);
    }

    sealed record PlanInputs(CharacterDetail Source, AccountSnapshot Snapshot, IReadOnlyDictionary<CharacterId, CharacterStorageCapacity> Capacities);
}

public record SpaceReading(DateTimeOffset? ObservedAt, string Knowledge, string? Source, FamilySlots[] Families);

public record FamilySlots(string Family, int? Free, int? Total, bool IsPartial);

public record SpaceAction(string Kind, int ItemId, string? ItemName, long Quantity, int Slots, string? Destination,
    long? ValueCopper, string? ValueSource, DateTimeOffset? ValueObservedAt);

[ReadModel]
public record SlotPressure(int Free, int Total)
{
    const int NearFullFreeSlots = 5;

    [NotAnExport("Reads a compact bag pressure indicator for the in-app character header.")]
    public static ISubject<IEnumerable<SlotPressure>> SlotPressureForCharacter(WorkspaceId workspaceId, CharacterId characterId,
        IReadModels models, TimeProvider clock) =>
        models.Observe<WorkspaceContents>(row => row.Id == workspaceId)
            .Select(rows => WorkspaceContents.OwnsCharacter(rows.SingleOrDefault(), characterId))
            .DistinctUntilChanged()
            .Select(owned => owned ? ObservePressure(workspaceId, characterId, models, clock) : Observable.Return<IEnumerable<SlotPressure>>([]))
            .Switch().AsLiveQuery();

    static IObservable<IEnumerable<SlotPressure>> ObservePressure(WorkspaceId workspaceId, CharacterId characterId,
        IReadModels models, TimeProvider clock) =>
        models.Observe<CharacterStorageCapacity>(row => row.WorkspaceId == workspaceId && row.Id == characterId)
            .CombineLatest(Observable.Timer(TimeSpan.Zero, TimeSpan.FromHours(1)), (rows, _) =>
                SpaceCapacity.Pressure(rows.SingleOrDefault()?.Bags, clock.GetUtcNow(), NearFullFreeSlots));
}
