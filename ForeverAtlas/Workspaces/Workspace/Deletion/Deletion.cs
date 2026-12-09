using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Characters.Preparation;
using System.Linq.Expressions;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Validation;
using Cratis.Monads;
using Cratis.Chronicle.Events.Constraints;
using Cratis.Types;
using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Advisor.Mcp.Proposals;
using ForeverAtlas.Agenda.Instances;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Agenda.RealmClock.Reading;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Agenda.WorldBuffs.Observing;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Content.Corrections.KnowledgeCorrections;
using ForeverAtlas.Farming.DropAttempts.Tracking;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Forecasting.Backtests.Listing;
using ForeverAtlas.Inventory.Availability;
using ForeverAtlas.Inventory.GuildBank.Reference;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Inventory.Reservations.Listing;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.History;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Progression.Leveling.Experience;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Quests.Watching;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Opportunities.Plans.Linking;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Portfolio.Positions;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Sources.Preferences;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Progression.Gear.ItemSets.Listing;
using ForeverAtlas.Progression.Gear.UpgradeScales;
using ForeverAtlas.Professions.Recipes.Bands;
using ForeverAtlas.Professions.Recipes.Observing;
using ForeverAtlas.Progression.Gear.WeightSets;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Today.Actions.Listing;
using ForeverAtlas.Today.Sessions.Generate;
using ForeverAtlas.Today.Sessions.LinkingFarmSession;
using ForeverAtlas.Settings.Coverage.ObserverErrors;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace.Import;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Deletion;

[Command]
public record DeleteWorkspace(WorkspaceId WorkspaceId, string Confirmation)
{
    // The workspace, alert and farm session indexes are injected and guard the deletion. The collections queried by
    // workspace cannot be guarded: their streams are only known from stored rows.
    [Unprotected("Workspace-wide stream enumeration is a snapshot: removing a stream twice is harmless, and an item stored between this read and the commit keeps its stream. The injected workspace index still guards the deletion.")]
    public async Task<Result<WorkspaceRemoval, ValidationResult>> Provide(
        WorkspaceContents? contents, WorkspaceAlertIndex? alerts, FarmSessionBackupIndex? farmSessions,
        ForeverAtlasDbContext db, IReadModels rm, IInstancesOf<IWorkspaceStreamHistory> histories, CancellationToken cancellationToken)
    {
        if (contents is null || contents.IsDeleted || Confirmation != "DELETE")
        {
            return ValidationResult.Error("An active workspace and the exact confirmation DELETE are required.", [nameof(Confirmation)]);
        }

        // Older imports did not append index events. Include their pre-existing read models.
        var characters = await db.CharacterDirectory.Where(character => character.WorkspaceId == WorkspaceId)
            .Select(character => character.Id).ToArrayAsync(cancellationToken);
        var batches = await db.ImportBatches.Where(batch => batch.WorkspaceId == WorkspaceId)
            .Select(batch => batch.Id).ToArrayAsync(cancellationToken);
        var characterIds = contents.CharacterIds.Union(characters.Select(id => id.Value)).ToArray();
        IEnumerable<Guid> indexed =
        [
            .. characterIds,
            // A raid prep copy may have appended a restock profile that has not projected yet.
            .. characterIds.Select(id => RestockProfileId.For(WorkspaceId, new(id)).Value),
            .. contents.BatchIds, .. batches.Select(id => id.Value),
            .. (contents.ProductionPlanIds ?? []).Select(id => id.Value),
            .. (contents.LootWindowIds ?? []).Select(id => id.Value),
            .. (contents.WeekBlockIds ?? []).Select(id => id.Value),
            .. (contents.RecurringReminderIds ?? []).Select(id => id.Value),
            .. (contents.GdkpCashIds ?? []).Select(id => id.Value),
            .. (contents.CombatLogIds ?? []).Select(id => id.Value),
            .. (farmSessions?.Entries ?? []).Select(entry => entry.StreamId),
            .. (contents.ItemInfo ?? []).Select(item => item.Id),
            .. alerts?.AlertIds ?? []
        ];
        var projected = await ProjectedIds(rm, histories);
        return new WorkspaceRemoval(indexed.Concat(projected).Distinct().ToArray());
    }

    // A stream shared by several models (e.g. position and trade cash flows) only needs one removal.
    async Task<IEnumerable<Guid>> ProjectedIds(IReadModels rm, IInstancesOf<IWorkspaceStreamHistory> histories) =>
    [
        .. await Ids<KnownRecipeObservation>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id),
        .. await Ids<CharacterItemSets>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id),
        .. await Ids<CharacterPlaySessions>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<RecipeDifficultyBands>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id),
        SellPreferencesId.For(WorkspaceId).Value,
        PriceSourcePreferenceId.For(WorkspaceId).Value,
        DealPreferencesId.For(WorkspaceId).Value,
        .. await Ids<WorkspaceItemScan>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        UpgradeScaleBookId.For(WorkspaceId).Value,
        AvailabilityPolicyId.For(WorkspaceId).Value,
        InstanceTrackerId.For(WorkspaceId).Value,
        ReconciliationId.For(WorkspaceId).Value,
        .. await Ids<McpWriteProposal>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        // Gear sets live on the character stream, which is already indexed; this also covers a character missing from the directory.
        .. await Ids<CharacterGearSets>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        // Played time also lives on the character stream; this covers a character missing from the directory.
        .. await Ids<CharacterPlayedTime>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterObserverErrors>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterExperience>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterDeaths>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterRecipeVendorSightings>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterTrainerVisits>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterLootAddonHistory>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterOwnLoot>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterWatchedQuests>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        // Currency balances, roles and gold reserves are part of CharacterDetail; include rows missing a directory entry.
        .. await Ids<CharacterDetail>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterPreparation>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterAddonCost>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<RestockHistory>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterOutgoingMail>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterObservedMail>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterGuildBank>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterStorageCapacity>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<Reminder>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<WeekBlock>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterTimer>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<KnowledgeCorrection>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<FarmSession>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<DropTarget>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<BacktestRun>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<OpportunityPlans>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<ItemReserve>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<RestockProfile>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<MailRoutingRule>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        // Removed items and unindexed characters can be known only by their history; their streams go too (ADR 0202).
        .. await HistoryIds(rm, histories),
        .. await Ids<AuctionMailOutcome>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<ReturnedAuctionMail>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<OwnMailTransfer>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<LedgerEntry>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<Position>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<WatchlistEntry>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        // Alert dismissals intentionally outlive the corresponding watchlist entry.
        .. await Ids<AlertDismissals>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<StatWeightSet>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<RaidPlan>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<ActivityState>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<SavedSessionPlan>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<SavedRecommendation>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<SavedFarmSessionLink>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<WorldBuffTimerLog>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterWorldBuffs>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value),
        .. await Ids<CharacterRealmClock>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value)
    ];

    async Task<IEnumerable<Guid>> HistoryIds(IReadModels rm, IInstancesOf<IWorkspaceStreamHistory> histories)
    {
        var ids = new List<Guid>();
        foreach (var history in histories)
        {
            ids.AddRange(await history.GetStreamIds(WorkspaceId, rm));
        }
        return ids;
    }

    static async Task<IEnumerable<Guid>> Ids<T>(IReadModels rm, Expression<Func<T, bool>> scope, Func<T, Guid> id) =>
        (await rm.Current(scope)).Select(id);

    public IEnumerable<EventForEventSourceId> Handle(WorkspaceRemoval removal) =>
    [
        // BookHistoryProjector uses WorkspaceDeleted to erase the workspace's opportunity analytics.
        new(WorkspaceId, new WorkspaceDeleted()),
        .. removal.ItemIds.Select(id => new EventForEventSourceId(new EventSourceId(id.ToString()), new WorkspaceItemRemoved()))
    ];

    public sealed record WorkspaceRemoval(Guid[] ItemIds);
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-deleted")]
public record WorkspaceDeleted;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-item-removed")]
[RemoveConstraint(OpportunityPlanLedgerLinked.ConstraintName)]
public record WorkspaceItemRemoved;
