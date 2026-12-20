using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Inventory.ItemCatalog.VendorFloor;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Market;
using ForeverAtlas.Progression.CombatLogs.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Instances.RaidNightCost;

public record RaidNightRange(long LowCopper, long HighCopper);

public record RaidNightAttendance(string? Name, int? InstanceId, DateTimeOffset EnteredAt);

public record RaidNightItem(int ItemId, long Quantity, RaidNightRange? Value, string? PriceSource, DateTimeOffset? PricedAt);

/// <summary>Known parts of one owned character's raid night, not a complete expense statement.</summary>
[ReadModel]
public record RaidNightCostReading(
    CharacterId CharacterId, CharacterName CharacterName, RaidNightDate Date,
    RaidNightAttendance[] Attendance, MarketKey? Market,
    RaidNightItem[] Consumables, RaidNightRange? ConsumableValue,
    RaidNightRange? RepairSpend, DateTimeOffset? LastRepairAt, RaidNightRange? RepairQuote, DateTimeOffset? RepairQuotedAt,
    RaidNightRange? GdkpPaid, RaidNightItem[] Loot, RaidNightRange? LootVendorValue, RaidNightRange? LootCoin, DateTimeOffset? LastLootCoinAt,
    RaidNightRange? KnownCostLessLoot)
{
    public static ISubject<IEnumerable<RaidNightCostReading>> RaidNightCostsInWorkspace(
        WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> priceLookups)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
            return Observable.Return<IEnumerable<RaidNightCostReading>>([]).AsLiveQuery();

        return models.Observe<WorkspaceContents>(row => row.Id == workspaceId && !row.IsDeleted && !row.IsDemo)
            .Select(rows => rows.SingleOrDefault())
            .Select(workspace => workspace is not null
                ? Observe(workspace, zone, models, clock, priceLookups)
                : Observable.Return<IEnumerable<RaidNightCostReading>>([]))
            .Switch().AsLiveQuery();
    }

    internal static IObservable<IEnumerable<RaidNightCostReading>> Observe(
        WorkspaceContents workspace, TimeZoneInfo zone, IReadModels models, TimeProvider clock, IEnumerable<IItemPriceLookup> priceLookups)
    {
        var workspaceId = workspace.Id;
        var pricing = new RaidNightPricing(workspaceId, priceLookups);
        var linkedTargets = (workspace.IdentityRoutes ?? []).Select(route => route.KeptCharacterId).ToHashSet();
        var inputs = Observable.CombineLatest(
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null && !row.IsDemo),
            models.Observe<RaidAttendanceEvidence>(row => row.WorkspaceId == workspaceId),
            models.Observe<CombatLogFile>(row => row.WorkspaceId == workspaceId),
            models.Observe<LedgerEntry>(row => row.WorkspaceId == workspaceId && !row.IsVoided && row.Direction == CashDirection.Expense &&
                (row.Category == LedgerCategory.Repairs || row.Category == LedgerCategory.Gdkp)),
            (owners, attendance, logs, ledger) => new RaidNightInputs(owners, attendance, logs, ledger));
        return Observable.CombineLatest(inputs, ObservedVendorFloor.Observe(workspaceId, models), Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(5)),
                (input, floors, _) => (input, floors, now: clock.GetUtcNow()))
            .Select(snapshot => Observable.FromAsync(() => pricing.Value(
                snapshot.input.Recent(zone, snapshot.now, linkedTargets), snapshot.floors, snapshot.now)))
            .Switch();
    }
}
