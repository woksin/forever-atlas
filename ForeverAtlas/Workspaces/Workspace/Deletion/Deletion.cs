using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Characters.Preparation;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Accounts.Import.History;
using System.Linq.Expressions;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using Cratis.Chronicle.Events.Constraints;
using Cratis.Types;
using FluentValidation;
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
using ForeverAtlas.Inventory.GuildBank.Changes;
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
using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Market.Auctions.ListingReview;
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
using ForeverAtlas.Progression.Gear.ReadingHistory;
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
        IReadModels rm, IInstancesOf<IWorkspaceStreamHistory> histories, CancellationToken cancellationToken)
    {
        if (contents is null || contents.IsDeleted)
        {
            return ValidationResult.Error("An active workspace and the exact confirmation DELETE are required.", [nameof(Confirmation)]);
        }

        // Older imports did not append index events. Include their pre-existing read models.
        var characters = (await rm.Current<CharacterDirectoryEntry>(character => character.WorkspaceId == WorkspaceId).WaitAsync(cancellationToken))
            .Select(character => character.Id).ToArray();
        var batches = (await rm.Current<ImportBatch>(batch => batch.WorkspaceId == WorkspaceId).WaitAsync(cancellationToken))
            .Select(batch => batch.Id).ToArray();
        var characterIds = contents.CharacterIds.Union(characters.Select(id => id.Value)).ToArray();
        IEnumerable<RemovedStream> indexed =
        [
            .. characterIds.Select(id => new RemovedStream(id, new CharacterRemovedWithWorkspace())),
            // A raid prep copy may have appended a restock profile that has not projected yet.
            .. characterIds.Select(id => RestockProfileId.For(WorkspaceId, new(id)).Value).Select(id => new RemovedStream(id, new RestockProfileRemovedWithWorkspace())),
            .. contents.BatchIds.Select(id => new RemovedStream(id, new ImportBatchRemovedWithWorkspace())), .. batches.Select(id => id.Value).Select(id => new RemovedStream(id, new ImportBatchRemovedWithWorkspace())),
            .. (contents.ProductionPlanIds ?? []).Select(id => id.Value).Select(id => new RemovedStream(id, new PlanRemovedWithWorkspace())),
            .. (contents.LootWindowIds ?? []).Select(id => id.Value).Select(id => new RemovedStream(id, new LootWindowRemovedWithWorkspace())),
            .. (contents.WeekBlockIds ?? []).Select(id => id.Value).Select(id => new RemovedStream(id, new WeekBlockRemovedWithWorkspace())),
            .. (contents.RecurringReminderIds ?? []).Select(id => id.Value).Select(id => new RemovedStream(id, new ReminderRemovedWithWorkspace())),
            .. (contents.GroupSplitIds ?? []).Select(id => new RemovedStream(id.Value, new GroupSplitRemovedWithWorkspace())),
            .. (contents.GroupSplitPayoutIds ?? []).Select(id => new RemovedStream(id.Value, new LedgerEntryRemovedWithWorkspace())),
            .. (contents.GdkpCashIds ?? []).Select(id => id.Value).Select(id => new RemovedStream(id, new LedgerEntryRemovedWithWorkspace())),
            .. (contents.CombatLogIds ?? []).Select(id => id.Value).Select(id => new RemovedStream(id, new CombatLogRemovedWithWorkspace())),
            .. (farmSessions?.Entries ?? []).Select(entry => entry.StreamId).Select(id => new RemovedStream(id, new FarmSessionRemovedWithWorkspace())),
            .. (contents.ItemInfo ?? []).Select(item => item.Id).Select(id => new RemovedStream(id, new ItemInfoRemovedWithWorkspace())),
            .. (alerts?.AlertIds ?? []).Select(id => new RemovedStream(id, new AlertRemovedWithWorkspace()))
        ];
        var projected = await ProjectedStreams(rm, histories);
        // A stream reached through two families keeps one removal per family.
        return new WorkspaceRemoval(indexed.Concat(projected).DistinctBy(stream => (stream.Id, stream.Removal.GetType())).ToArray());
    }

    // A stream shared by several models (e.g. position and trade cash flows) needs one removal per family.
    async Task<IEnumerable<RemovedStream>> ProjectedStreams(IReadModels rm, IInstancesOf<IWorkspaceStreamHistory> histories) =>
    [
        .. await Ids<KnownRecipeObservation>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id, new KnownRecipeRemovedWithWorkspace()),
        .. await Ids<CharacterItemSets>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id, new ItemSetsRemovedWithWorkspace()),
        .. await Ids<CharacterPlaySessions>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new PlayObservationRemovedWithWorkspace()),
        .. await Ids<RecipeDifficultyBands>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id, new RecipeBandsRemovedWithWorkspace()),
        new RemovedStream(SellPreferencesId.For(WorkspaceId).Value, new SellPreferencesRemovedWithWorkspace()),
        new RemovedStream(PriceSourcePreferenceId.For(WorkspaceId).Value, new PriceSourcePreferenceRemovedWithWorkspace()),
        new RemovedStream(DealPreferencesId.For(WorkspaceId).Value, new DealPreferencesRemovedWithWorkspace()),
        .. await Ids<WorkspaceItemScan>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new WorkspaceScanItemRemovedWithWorkspace()),
        new RemovedStream(UpgradeScaleBookId.For(WorkspaceId).Value, new UpgradeScaleBookRemovedWithWorkspace()),
        new RemovedStream(AvailabilityPolicyId.For(WorkspaceId).Value, new AvailabilityPolicyRemovedWithWorkspace()),
        new RemovedStream(InstanceTrackerId.For(WorkspaceId).Value, new InstanceTrackerRemovedWithWorkspace()),
        new RemovedStream(ReconciliationId.For(WorkspaceId).Value, new ReconciliationRemovedWithWorkspace()),
        .. await Ids<McpWriteProposal>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new ProposalRemovedWithWorkspace()),
        // Gear sets live on the character stream, which is already indexed; this also covers a character missing from the directory.
        .. await Ids<CharacterGearSets>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        // Played time also lives on the character stream; this covers a character missing from the directory.
        .. await Ids<CharacterPlayedTime>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterGearHistory>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterObserverErrors>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterExperience>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterDeaths>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterRecipeVendorSightings>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterTrainerVisits>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterLootAddonHistory>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterOwnLoot>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterWatchedQuests>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        // Currency balances, roles and gold reserves are part of CharacterDetail; include rows missing a directory entry.
        .. await Ids<CharacterDetail>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<ConfirmedAuctionPosts>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterPreparation>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterAddonCost>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<RestockHistory>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterOutgoingMail>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterObservedMail>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterGuildBank>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<GuildBankTabHistory>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterStorageCapacity>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<Reminder>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new ReminderRemovedWithWorkspace()),
        .. await Ids<WeekBlock>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new WeekBlockRemovedWithWorkspace()),
        .. await Ids<CharacterTimer>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new TimerRemovedWithWorkspace()),
        .. await Ids<KnowledgeCorrection>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CorrectionRemovedWithWorkspace()),
        .. await Ids<FarmSession>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new FarmSessionRemovedWithWorkspace()),
        .. await Ids<DropTarget>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new DropTargetRemovedWithWorkspace()),
        .. await Ids<BacktestRun>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new BacktestRemovedWithWorkspace()),
        .. await Ids<OpportunityPlans>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new OpportunityPlanRemovedWithWorkspace()),
        .. await Ids<ItemReserve>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new ItemReserveRemovedWithWorkspace()),
        .. await Ids<RestockProfile>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new RestockProfileRemovedWithWorkspace()),
        .. await Ids<MailRoutingRule>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new MailRoutingRuleRemovedWithWorkspace()),
        // Removed items and unindexed characters can be known only by their history; their streams go too (ADR 0202).
        .. await HistoryStreams(rm, histories),
        .. await Ids<AuctionMailOutcome>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new AuctionMailRecordRemovedWithWorkspace()),
        .. await Ids<ReturnedAuctionMail>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new AuctionMailRecordRemovedWithWorkspace()),
        .. await Ids<OwnMailTransfer>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new OwnMailTransferRemovedWithWorkspace()),
        .. await Ids<LedgerEntry>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new LedgerEntryRemovedWithWorkspace()),
        .. await Ids<Position>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new PositionRemovedWithWorkspace()),
        .. await Ids<WatchlistEntry>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new WatchlistEntryRemovedWithWorkspace()),
        // Alert dismissals intentionally outlive the corresponding watchlist entry.
        .. await Ids<AlertDismissals>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new WatchlistEntryRemovedWithWorkspace()),
        .. await Ids<StatWeightSet>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new WeightSetRemovedWithWorkspace()),
        .. await Ids<RaidPlan>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new RaidPlanRemovedWithWorkspace()),
        .. await Ids<ActivityState>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new ActivityStateRemovedWithWorkspace()),
        .. await Ids<SavedSessionPlan>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new SessionPlanRemovedWithWorkspace()),
        .. await Ids<SavedRecommendation>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new RecommendationRemovedWithWorkspace()),
        .. await Ids<SavedFarmSessionLink>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new RecommendationRemovedWithWorkspace()),
        .. await Ids<WorldBuffTimerLog>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new WorldBuffTimerLogRemovedWithWorkspace()),
        .. await Ids<CharacterWorldBuffs>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace()),
        .. await Ids<CharacterRealmClock>(rm, row => row.WorkspaceId == WorkspaceId, row => row.Id.Value, new CharacterRemovedWithWorkspace())
    ];

    async Task<IEnumerable<RemovedStream>> HistoryStreams(IReadModels rm, IInstancesOf<IWorkspaceStreamHistory> histories)
    {
        var streams = new List<RemovedStream>();
        foreach (var history in histories)
        {
            streams.AddRange(await history.GetStreams(WorkspaceId, rm));
        }
        return streams;
    }

    static async Task<IEnumerable<RemovedStream>> Ids<T>(IReadModels rm, Expression<Func<T, bool>> scope, Func<T, Guid> id, IRemovedWithWorkspace removal) =>
        (await rm.Current(scope)).Select(row => new RemovedStream(id(row), removal));

    public IEnumerable<EventForEventSourceId> Handle(WorkspaceRemoval removal) =>
    [
        // BookHistoryProjector uses WorkspaceDeleted to erase the workspace's opportunity analytics.
        new(WorkspaceId, new WorkspaceDeleted()),
        .. removal.Streams.Select(stream => new EventForEventSourceId(new EventSourceId(stream.Id.ToString()), stream.Removal))
    ];

    public sealed record WorkspaceRemoval(RemovedStream[] Streams);
}

/// <summary>A workspace stream to remove, with the removal fact of its stream family.</summary>
/// <param name="Id">The event source id of the stream.</param>
/// <param name="Removal">The family removal event appended to the stream.</param>
public sealed record RemovedStream(Guid Id, IRemovedWithWorkspace Removal);

/// <summary>
/// Marks the family removal facts DeleteWorkspace appends. Only used for typing: no observer may handle this interface,
/// because Chronicle would then subscribe it to every implementing event.
/// </summary>
public interface IRemovedWithWorkspace;

public class DeleteWorkspaceValidator : CommandValidator<DeleteWorkspace>
{
    public DeleteWorkspaceValidator()
    {
        RuleFor(command => command.Confirmation).Equal("DELETE")
            .WithMessage("An active workspace and the exact confirmation DELETE are required.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-deleted")]
public record WorkspaceDeleted;

// Stored history only; no longer appended. Observers keep handling it so replay is unchanged.
[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-item-removed")]
[RemoveConstraint(OpportunityPlanLedgerLinked.ConstraintName)]
public record WorkspaceItemRemoved;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("activity-state-removed-with-workspace")]
public record ActivityStateRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("alert-removed-with-workspace")]
public record AlertRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("auction-mail-record-removed-with-workspace")]
public record AuctionMailRecordRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("availability-policy-removed-with-workspace")]
public record AvailabilityPolicyRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("backtest-removed-with-workspace")]
public record BacktestRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-removed-with-workspace")]
public record CharacterRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("combat-log-removed-with-workspace")]
public record CombatLogRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("correction-removed-with-workspace")]
public record CorrectionRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("deal-preferences-removed-with-workspace")]
public record DealPreferencesRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("drop-target-removed-with-workspace")]
public record DropTargetRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-removed-with-workspace")]
public record FarmSessionRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("import-batch-removed-with-workspace")]
public record ImportBatchRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("instance-tracker-removed-with-workspace")]
public record InstanceTrackerRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("item-info-removed-with-workspace")]
public record ItemInfoRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("item-reserve-removed-with-workspace")]
public record ItemReserveRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("item-sets-removed-with-workspace")]
public record ItemSetsRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("known-recipe-removed-with-workspace")]
public record KnownRecipeRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("ledger-entry-removed-with-workspace")]
public record LedgerEntryRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-removed-with-workspace")]
public record GroupSplitRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("loot-window-removed-with-workspace")]
public record LootWindowRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("mail-routing-rule-removed-with-workspace")]
public record MailRoutingRuleRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("opportunity-plan-removed-with-workspace")]
[RemoveConstraint(OpportunityPlanLedgerLinked.ConstraintName)]
public record OpportunityPlanRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("own-mail-transfer-removed-with-workspace")]
public record OwnMailTransferRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("plan-removed-with-workspace")]
public record PlanRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("play-observation-removed-with-workspace")]
public record PlayObservationRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("position-removed-with-workspace")]
public record PositionRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("price-source-preference-removed-with-workspace")]
public record PriceSourcePreferenceRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("proposal-removed-with-workspace")]
public record ProposalRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("raid-plan-removed-with-workspace")]
public record RaidPlanRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("recipe-bands-removed-with-workspace")]
public record RecipeBandsRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("recommendation-removed-with-workspace")]
public record RecommendationRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("reconciliation-removed-with-workspace")]
public record ReconciliationRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("reminder-removed-with-workspace")]
public record ReminderRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("restock-profile-removed-with-workspace")]
public record RestockProfileRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("sell-preferences-removed-with-workspace")]
public record SellPreferencesRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("session-plan-removed-with-workspace")]
public record SessionPlanRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("timer-removed-with-workspace")]
public record TimerRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("upgrade-scale-book-removed-with-workspace")]
public record UpgradeScaleBookRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("watchlist-entry-removed-with-workspace")]
public record WatchlistEntryRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("watchlist-groups-removed-with-workspace")]
public record WatchlistGroupsRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("week-block-removed-with-workspace")]
public record WeekBlockRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("weight-set-removed-with-workspace")]
public record WeightSetRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-scan-item-removed-with-workspace")]
public record WorkspaceScanItemRemovedWithWorkspace : IRemovedWithWorkspace;

[OwnedBy(EventOwnership.ViaSource)]
[EventType("world-buff-timer-log-removed-with-workspace")]
public record WorldBuffTimerLogRemovedWithWorkspace : IRemovedWithWorkspace;
