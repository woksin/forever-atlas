using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Agenda.Reminders;
using ForeverAtlas.Agenda.WeekPlan;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.GroupSplits;
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.Starting;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.CombatLogs.Importing;
using ForeverAtlas.Workshop.Production;
using ForeverAtlas.Workspaces.PlayersMet;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace;

// This workspace-scoped index makes deletion and imports contend on the same decision source.
[ReadModel]
public record WorkspaceContents(WorkspaceId Id, bool IsDeleted, Guid[] CharacterIds, Guid[] BatchIds, bool IsDemo = false, PlanId[]? ProductionPlanIds = null, WorkspaceItemInfoEntry[]? ItemInfo = null, LootWindowId[]? LootWindowIds = null, WeekBlockId[]? WeekBlockIds = null, CharacterIdentityRoute[]? IdentityRoutes = null, ReminderId[]? RecurringReminderIds = null, LedgerEntryId[]? GdkpCashIds = null, WorkspaceClientObservations? ClientObservations = null, SpecSnapshotIndexEntry[]? SpecSnapshots = null, CombatLogId[]? CombatLogIds = null, PlayersMetConsent? PlayersMet = null, AuctionPostWatermark[]? AuctionPosts = null)
{
    public GroupSplitId[]? GroupSplitIds { get; init; }
    public LedgerEntryId[]? GroupSplitPayoutIds { get; init; }

    public static WorkspaceContents? Reduce(WorkspaceGroupSplitPayoutIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { GroupSplitPayoutIds = [.. (current.GroupSplitPayoutIds ?? []).Union([new LedgerEntryId(indexed.EntryId)])] } : current;

    public static WorkspaceContents? Reduce(WorkspaceGroupSplitIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { GroupSplitIds = [.. (current.GroupSplitIds ?? []).Union([new GroupSplitId(indexed.SplitId)])] } : current;

    internal static bool OwnsCharacter(WorkspaceContents? workspace, CharacterId? character) =>
        workspace is { IsDeleted: false } && character is not null && workspace.CharacterIds.Contains(character.Value);

    public static WorkspaceContents Reduce(WorkspaceCreated created, WorkspaceContents? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), false, [], [], created.IsDemo);

    public static WorkspaceContents Reduce(WorkspaceImportIndexed indexed, WorkspaceContents? current, EventContext context)
    {
        current ??= new(new(Guid.Parse(context.EventSourceId.Value)), false, [], []);
        return current.IsDeleted ? current : current with
        {
            CharacterIds = current.CharacterIds.Union(indexed.CharacterIds).ToArray(),
            BatchIds = [.. current.BatchIds, indexed.BatchId.Value],
            SpecSnapshots = SpecSnapshotChanges.Apply(current.SpecSnapshots, indexed.SpecSnapshots),
            AuctionPosts = AuctionPostWatermarks.Apply(current.AuctionPosts, indexed.AuctionPosts)
        };
    }

    public static WorkspaceContents? Reduce(WorkspaceProductionPlanIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false }
            ? current with { ProductionPlanIds = [.. (current.ProductionPlanIds ?? []).Union([new PlanId(indexed.PlanId)])] }
            : current;

    public static WorkspaceContents Reduce(WorkspaceItemInfoIndexed indexed, WorkspaceContents? current, EventContext context)
    {
        current ??= new(new(Guid.Parse(context.EventSourceId.Value)), false, [], []);
        return current.IsDeleted ? current : current with
        {
            ItemInfo = [.. (current.ItemInfo ?? []).Concat(indexed.Items).GroupBy(item => item.Id)
                .Select(versions => versions.OrderByDescending(item => item.ObservedAt).First())]
        };
    }

    public static WorkspaceContents? Reduce(WorkspaceLootWindowsIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { LootWindowIds = [.. (current.LootWindowIds ?? []).Union(indexed.Ids.Select(id => new LootWindowId(id)))] } : current;

    // Confirmed identity links (ADR 0160): the account importer reads them here, with the rest of its decision.
    public static WorkspaceContents? Reduce(CharacterIdentitiesLinked linked, WorkspaceContents? current) =>
        current is { IsDeleted: false }
            ? current with
            {
                IdentityRoutes = [.. (current.IdentityRoutes ?? []).Where(route => route.AliasCharacterId != linked.AliasCharacterId.Value),
                    new(linked.AliasCharacterId.Value, linked.KeptCharacterId.Value)]
            }
            : current;

    public static WorkspaceContents? Reduce(CharacterIdentitiesUnlinked unlinked, WorkspaceContents? current) =>
        current is { IsDeleted: false }
            ? current with { IdentityRoutes = [.. (current.IdentityRoutes ?? []).Where(route => route.AliasCharacterId != unlinked.AliasCharacterId.Value)] }
            : current;

    // A removed block stays indexed: removing its stream again on deletion is harmless.
    public static WorkspaceContents? Reduce(WorkspaceWeekBlockIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { WeekBlockIds = [.. (current.WeekBlockIds ?? []).Union([new WeekBlockId(indexed.BlockId)])] } : current;

    public static WorkspaceContents? Reduce(WorkspaceRecurringReminderIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { RecurringReminderIds = [.. (current.RecurringReminderIds ?? []).Union([new ReminderId(indexed.ReminderId)])] } : current;

    public static WorkspaceContents? Reduce(WorkspaceGdkpCashIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { GdkpCashIds = [.. (current.GdkpCashIds ?? []).Union([new LedgerEntryId(indexed.EntryId)])] } : current;

    public static WorkspaceContents Reduce(EventCalendarObserved observed, WorkspaceContents? current, EventContext context)
    {
        current ??= new(new(Guid.Parse(context.EventSourceId.Value)), false, [], []);
        return current.IsDeleted ? current : current with
        {
            ClientObservations = (current.ClientObservations ?? WorkspaceClientObservations.Empty).Apply(observed)
        };
    }

    public static WorkspaceContents Reduce(ApiCapabilitiesObserved observed, WorkspaceContents? current, EventContext context)
    {
        current ??= new(new(Guid.Parse(context.EventSourceId.Value)), false, [], []);
        return current.IsDeleted ? current : current with
        {
            ClientObservations = (current.ClientObservations ?? WorkspaceClientObservations.Empty).Apply(observed)
        };
    }

    public static WorkspaceContents? Reduce(WorkspaceCombatLogIndexed indexed, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { CombatLogIds = [.. (current.CombatLogIds ?? []).Union([new CombatLogId(indexed.ReceiptId)])] } : current;

    public static WorkspaceContents? Reduce(PlayersMetEnabled enabled, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { PlayersMet = new(true, enabled.At) } : current;

    public static WorkspaceContents? Reduce(PlayersMetDisabled disabled, WorkspaceContents? current) =>
        current is { IsDeleted: false } ? current with { PlayersMet = new(false, disabled.At) } : current;

    public static WorkspaceContents? Reduce(PlayersMetForgotten forgotten, WorkspaceContents? current) =>
        current is { IsDeleted: false, PlayersMet.Enabled: true } ? current with { PlayersMet = new(true, forgotten.At) } : current;

    public static WorkspaceContents? Reduce(WorkspaceDeleted deleted, WorkspaceContents? current) =>
        current is null ? null : current with { IsDeleted = true, CharacterIds = [], BatchIds = [], ProductionPlanIds = [], ItemInfo = [], LootWindowIds = [], WeekBlockIds = [], IdentityRoutes = [], RecurringReminderIds = [], GdkpCashIds = [], ClientObservations = null, SpecSnapshots = [], CombatLogIds = [], PlayersMet = null, AuctionPosts = [] };
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-import-indexed")]
public record WorkspaceImportIndexed(ImportBatchId BatchId, Guid[] CharacterIds,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SpecSnapshotIndexEntry[]? SpecSnapshots = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AuctionPostWatermark[]? AuctionPosts = null)
{
    // The index names the streams the batch was recorded on, so a linked alias is indexed as its kept character.
    internal static EventForEventSourceId For(WorkspaceId workspace, AccountExport export, Func<CharacterId, CharacterId>? route = null,
        SpecSnapshotIndexEntry[]? specs = null, AuctionPostWatermark[]? auctionPosts = null) => new(workspace,
        new WorkspaceImportIndexed(ImportBatchId.For(workspace, export.BatchId), export.Characters
            .Select(character => (route ?? IdentityRoutes.None)(CharacterId.For(workspace, export.AccountAlias, character.SourceCharacterKey)).Value)
            .Distinct().ToArray(), specs, auctionPosts));
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-production-plan-indexed")]
public record WorkspaceProductionPlanIndexed(Guid PlanId);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-item-info-indexed")]
public record WorkspaceItemInfoIndexed(WorkspaceItemInfoEntry[] Items);

public record WorkspaceItemInfoEntry(Guid Id, DateTimeOffset ObservedAt);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-loot-windows-indexed")]
public record WorkspaceLootWindowsIndexed(Guid[] Ids);

/// <summary>A planned week block (ADR 0158) belongs to the workspace, so deletion finds it without waiting for its read model.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-week-block-indexed")]
public record WorkspaceWeekBlockIndexed(Guid BlockId);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-recurring-reminder-indexed")]
public record WorkspaceRecurringReminderIndexed(Guid ReminderId);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-gdkp-cash-indexed")]
public record WorkspaceGdkpCashIndexed(Guid EntryId);
