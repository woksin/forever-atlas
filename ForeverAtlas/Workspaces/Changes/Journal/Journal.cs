using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Advancing;
using ForeverAtlas.Agenda.Reminders.Completing;
using ForeverAtlas.Agenda.Reminders.Creating;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.Reminders.Recurring;
using ForeverAtlas.Agenda.Reminders.Snoozing;
using ForeverAtlas.Agenda.Reminders.Undoing;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Agenda.WeekPlan.Moving;
using ForeverAtlas.Agenda.WeekPlan.Placing;
using ForeverAtlas.Agenda.WeekPlan.Removing;
using ForeverAtlas.Agenda.WeekPlan.Restoring;
using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.MailRouting.Restoring;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Inventory.Restock.Undoing;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Ledger.Gdkp.Recording;
using ForeverAtlas.Ledger.Gdkp.Removing;
using ForeverAtlas.Ledger.Gdkp.Revising;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Removing;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.PostingRules.Setting;
using ForeverAtlas.Market.Selling.PostingRules.Removing;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Keeping;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Workspace.Deletion;

using ForeverAtlas.Agenda.Reminders.Reassigning;
using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Agenda.Timers.Removing;
using ForeverAtlas.Agenda.Timers.Setting;
using ForeverAtlas.Workspaces.Changes.BulkEditing;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Noting;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Progression.EncounterPrep.Removing;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Progression.Reputation.TurnIns.Removing;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Progression.Reputation.Progress;

using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;

namespace ForeverAtlas.Workspaces.Changes.Journal;

/// <summary>What the player entered for one item reserve. A missing reserve was never set.</summary>
public record ReserveEntry(int ItemId, int Quantity, string Earmark);

/// <summary>
/// The player-entered state held on one stream, as far as undo covers it. Only the part of the stream's own kind is
/// set; a character stream holds roles, tracked weapon type, archive state and source pins. It never holds an observation.
/// </summary>
public record AuthoredState(
    Reminder? Reminder = null,
    WeekBlock? Block = null,
    MailRoutingRule? Rule = null,
    ReserveEntry? Reserve = null,
    RestockProfile? Restock = null,
    CharacterRole[]? Roles = null,
    bool Archived = false,
    int[]? KeepItemIds = null,
    LedgerEntry? Gdkp = null,
    AuctionFeeAssumptions? AuctionAssumptions = null,
    PostingRule[]? PostingRules = null, BuyRule[]? BuyRules = null,
    string? TrackedWeaponType = null, RosterPlan? AltPlan = null,
    SectionSourcePreferenceSet[]? SourcePins = null,
    WatchlistGroup[]? WatchGroups = null, WatchlistEntry? WatchedItem = null, CharacterTimer? Timer = null)
{
    internal string? SourcePin(SourcedSection section) => SourcePins?.FirstOrDefault(pin => pin.Section == section)?.Source;

    internal AuthoredState WithSourcePin(SourcedSection section, string? source)
    {
        var otherPins = (SourcePins ?? []).Where(pin => pin.Section != section);
        return this with { SourcePins = [.. (source is null ? otherPins : otherPins.Append(new(section, source)))] };
    }
}

/// <summary>
/// One player-entered change on a stream of its own, with the authored state of that stream before the change.
/// <see cref="Id"/> is the sequence number of the event that made the change, so it is unique across streams and
/// orders these entries with those of the workspace stream. <see cref="Touches"/> names the part of the stream the
/// change involves; a later change touching the same part makes this one stale.
/// </summary>
public record StreamChange(
    long Id,
    DateTimeOffset At,
    RecentChangeKind Kind,
    string[] Touches,
    AuthoredState Prior,
    string? Label,
    CharacterId? OwnerId,
    int? ItemId,
    bool Undone = false,
    long? UndoOf = null,
    Guid? CorrelationId = null,
    LedgerEntry? GdkpAfter = null,
    ReputationGoalChange? Reputation = null,
    GearGoalChange? Gear = null,
    Guid? BulkGroupId = null,
    FarmNoteChange? FarmNote = null,
    TalentPlanChange? TalentPlan = null, SpecializationChange? Specialization = null,
    FarmRouteVersionChange? FarmRoute = null,
    FarmSessionRouteChange? FarmSessionRoute = null,
    SourcedSection? PinnedSection = null, EncounterPrepChange? EncounterPrep = null,
    AddonSetupChange? AddonSetup = null,
    CharacterTimer? TimerAfter = null,
    ReputationTurnInChange? TurnIn = null,
    LevelingTargetChange? LevelingTarget = null);

/// <summary>
/// The latest player-entered changes in the stream journal (ADR 0202): a reminder, a week
/// block, a mail routing rule, an item reserve, a restock profile, a character (roles and archive), the sell
/// preferences (keep rules and auction fee assumptions), a GDKP entry or workspace-authored farm routes. Like <c>RecentChanges</c> (ADR 0179), it keeps
/// a copy of the authored state, advanced with the reducers of the real read models, so that each entry records the
/// state before the change. <see cref="WorkspaceId"/> is missing while no folded event has named the workspace (role
/// and sell preference events do not); the list then places the stream by its ID.
/// </summary>
[ReadModel]
public partial record StreamChanges(ChangeStreamId Id, WorkspaceId? WorkspaceId, StreamChange[] Entries, AuthoredState State,
    ReputationState? Reputation = null, CharacterGearPlan? Gear = null, CharacterId? FarmOwner = null, FarmSessionNote[]? FarmNotes = null,
    CharacterTalentPlans? TalentPlans = null, CharacterSpecializations? Specializations = null, long LastWatchReset = 0)
{
    /// <summary>Entries kept per stream. An entry is only pushed out by newer entries of the same stream.</summary>
    public const int MaximumEntries = 10;

    const string ReminderPart = "reminder";
    const string BlockPart = "block";
    const string RulePart = "rule";
    const string ReservePart = "reserve";
    const string RestockPart = "restock";
    const string RolesPart = "roles";
    const string TrackedWeaponPart = "tracked-weapon-type";
    const string ArchivePart = "archive";
    const string GdkpPart = "gdkp";
    const string AuctionAssumptionsPart = "auction-fee-assumptions";

    public static StreamChanges? Reduce(GdkpCashRecorded recorded, StreamChanges? current, EventContext context) =>
        GdkpChanged(current, context, RecentChangeKind.GdkpCashRecorded, LedgerEntry.Reduce(recorded, current?.State.Gdkp, context));

    public static StreamChanges? Reduce(GdkpCashRevised revised, StreamChanges? current, EventContext context) =>
        GdkpChanged(current, context, RecentChangeKind.GdkpCashRevised, LedgerEntry.Reduce(revised, current?.State.Gdkp));

    public static StreamChanges? Reduce(LedgerEntryVoided voided, StreamChanges? current, EventContext context) =>
        GdkpChanged(current, context, RecentChangeKind.GdkpCashVoided, LedgerEntry.Reduce(voided, current?.State.Gdkp));

    public static StreamChanges? Reduce(GdkpCashUnvoided unvoided, StreamChanges? current, EventContext context) =>
        GdkpChanged(current, context, RecentChangeKind.GdkpCashUnvoided, LedgerEntry.Reduce(unvoided, current?.State.Gdkp));

    public static StreamChanges? Reduce(CharacterTimerSet set, StreamChanges? current, EventContext context) =>
        TimerChanged(current, context, RecentChangeKind.TimerRedated, CharacterTimer.Reduce(set, current?.State.Timer, context));

    public static StreamChanges? Reduce(CharacterTimerRemoved removed, StreamChanges? current, EventContext context) =>
        TimerChanged(current, context, RecentChangeKind.TimerDismissed, CharacterTimer.Reduce(removed, current?.State.Timer));

    static StreamChanges? TimerChanged(StreamChanges? current, EventContext context, RecentChangeKind kind, CharacterTimer? after)
    {
        if (after is null || current is null && after.Source != TimerSource.Manual) return current;
        var state = Start(current, context, after.WorkspaceId);
        var updated = state.State with { Timer = after };
        // Only reconciliation edits are listed; a later ordinary set/removal still invalidates their inverse.
        return BulkEditRecorded.GroupOf(context) is not null
            ? state.Record(context, kind, "timer", updated, after.Label, after.CharacterId, null)
            : state with { State = updated };
    }

    public static StreamChanges? Reduce(ReminderCharacterChanged changed, StreamChanges? current, EventContext context) =>
        ReminderChanged(current, context, null, RecentChangeKind.ReminderCharacterChanged, reminder => Reminder.Reduce(changed, reminder));

    public static StreamChanges? Reduce(ReminderCreated created, StreamChanges? current, EventContext context) =>
        ReminderChanged(current, context, created.WorkspaceId, RecentChangeKind.ReminderCreated, reminder => Reminder.Reduce(created, reminder, context));

    public static StreamChanges? Reduce(RecurringReminderCreated created, StreamChanges? current, EventContext context) =>
        ReminderChanged(current, context, created.WorkspaceId, RecentChangeKind.ReminderCreated, reminder => Reminder.Reduce(created, reminder, context));

    public static StreamChanges? Reduce(ReminderSnoozed snoozed, StreamChanges? current, EventContext context) =>
        ReminderChanged(current, context, null, RecentChangeKind.ReminderSnoozed, reminder => Reminder.Reduce(snoozed, reminder));

    public static StreamChanges? Reduce(ReminderOccurrenceAdvanced advanced, StreamChanges? current, EventContext context) =>
        ReminderChanged(current, context, null, RecentChangeKind.ReminderAdvanced, reminder => Reminder.Reduce(advanced, reminder));

    public static StreamChanges? Reduce(ReminderCompleted completed, StreamChanges? current, EventContext context) =>
        ReminderChanged(current, context, null, RecentChangeKind.ReminderCompleted, reminder => Reminder.Reduce(completed, reminder, context));

    public static StreamChanges? Reduce(ReminderCreationUndone undone, StreamChanges? current, EventContext context) =>
        ReminderChanged(current, context, null, RecentChangeKind.ReminderRemoved, reminder => Reminder.Reduce(undone, reminder));

    public static StreamChanges? Reduce(ReminderChangeUndone undone, StreamChanges? current, EventContext context) =>
        ReminderChanged(current, context, null, RecentChangeKind.ReminderPutBack, reminder => Reminder.Reduce(undone, reminder));

    public static StreamChanges? Reduce(WeekBlockPlaced placed, StreamChanges? current, EventContext context) =>
        BlockChanged(current, context, placed.WorkspaceId, RecentChangeKind.WeekBlockPlaced, block => WeekBlock.Reduce(placed, block, context));

    public static StreamChanges? Reduce(WeekBlockMoved moved, StreamChanges? current, EventContext context) =>
        BlockChanged(current, context, null, RecentChangeKind.WeekBlockMoved, block => WeekBlock.Reduce(moved, block));

    public static StreamChanges? Reduce(WeekBlockRemoved removed, StreamChanges? current, EventContext context) =>
        BlockChanged(current, context, null, RecentChangeKind.WeekBlockRemoved, block => WeekBlock.Reduce(removed, block));

    public static StreamChanges? Reduce(WeekBlockRestored restored, StreamChanges? current, EventContext context) =>
        BlockChanged(current, context, restored.WorkspaceId, RecentChangeKind.WeekBlockRestored, block => WeekBlock.Reduce(restored, block, context));

    public static StreamChanges? Reduce(MailRoutingRuleDefined defined, StreamChanges? current, EventContext context) =>
        RuleChanged(current, context, defined.WorkspaceId, RecentChangeKind.MailRuleDefined, rule => MailRoutingRule.Reduce(defined, rule, context));

    public static StreamChanges? Reduce(MailRoutingRuleUpdated updated, StreamChanges? current, EventContext context) =>
        RuleChanged(current, context, null, RecentChangeKind.MailRuleUpdated, rule => MailRoutingRule.Reduce(updated, rule));

    public static StreamChanges? Reduce(MailRoutingRuleRemoved removed, StreamChanges? current, EventContext context) =>
        RuleChanged(current, context, null, RecentChangeKind.MailRuleRemoved, rule => MailRoutingRule.Reduce(removed, rule));

    public static StreamChanges? Reduce(MailRoutingRuleRestored restored, StreamChanges? current, EventContext context) =>
        RuleChanged(current, context, restored.WorkspaceId, RecentChangeKind.MailRuleRestored, rule => MailRoutingRule.Reduce(restored, rule, context));

    // A reserve that was never set and a cleared one (no quantity, no earmark) are the same authored state.
    public static StreamChanges? Reduce(ItemReserveSet set, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, set.WorkspaceId);
        var prior = state.State.Reserve;
        if ((prior?.Quantity ?? 0) == set.Quantity && (prior?.Earmark ?? string.Empty) == set.Earmark) return Unchanged(current, state);

        return state.Record(context, RecentChangeKind.ItemReserveSet, ReservePart,
            state.State with { Reserve = new(set.ItemId, set.Quantity, set.Earmark) }, null, null, set.ItemId);
    }

    public static StreamChanges? Reduce(RestockProfileSaved saved, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, saved.WorkspaceId);
        var prior = state.State.Restock;

        // Saving the same targets again still moves the save time the player sees, so it is a change of its own:
        // it makes an earlier save stale, and its undo writes the earlier save time back.
        return state.Record(context, RecentChangeKind.RestockProfileSaved, RestockPart,
            state.State with { Restock = RestockProfile.Reduce(saved, prior, context) }, null, saved.CharacterId, null);
    }

    public static StreamChanges? Reduce(RestockProfileSaveUndone undone, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, undone.WorkspaceId);
        return state.Record(context, RecentChangeKind.RestockProfilePutBack, RestockPart,
            state.State with { Restock = RestockProfile.Reduce(undone, state.State.Restock, context) }, null, undone.CharacterId, null);
    }

    public static StreamChanges? Reduce(TrackedWeaponTypeSet set, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, null);
        if (state.State.TrackedWeaponType == set.WeaponType) return Unchanged(current, state);

        return state.Record(context, RecentChangeKind.TrackedWeaponTypeChanged, TrackedWeaponPart,
            state.State with { TrackedWeaponType = set.WeaponType }, null, state.Character(), null);
    }

    public static StreamChanges? Reduce(SectionSourcePreferenceSet set, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, null);
        var known = state.State.SourcePin(set.Section);
        var prior = set.Before is { } before ? before.Source : known;
        if (prior != known) state = state with { State = state.State.WithSourcePin(set.Section, prior) };
        if (prior == set.Source) return Unchanged(current, state);

        return state.Record(context, set.Source is null ? RecentChangeKind.SectionSourcePinCleared : RecentChangeKind.SectionSourcePinned,
            $"source-pin:{set.Section}", state.State.WithSourcePin(set.Section, set.Source), set.Source ?? prior,
            state.Character(), null, pinnedSection: set.Section);
    }

    public static StreamChanges? Reduce(CharacterRolesSet set, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, null);
        if ((state.State.Roles ?? []).SequenceEqual(set.Roles)) return Unchanged(current, state);

        return state.Record(context, RecentChangeKind.CharacterRolesSet, RolesPart, state.State with { Roles = set.Roles }, null, state.Character(), null);
    }

    public static StreamChanges? Reduce(CharacterArchived archived, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, archived.WorkspaceId);
        return state.State.Archived
            ? Unchanged(current, state)
            : state.Record(context, RecentChangeKind.CharacterArchived, ArchivePart, state.State with { Archived = true }, null, state.Character(), null);
    }

    public static StreamChanges? Reduce(CharacterRestored restored, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, restored.WorkspaceId);
        return state.State.Archived
            ? state.Record(context, RecentChangeKind.CharacterRestored, ArchivePart, state.State with { Archived = false }, null, state.Character(), null)
            : Unchanged(current, state);
    }

    // Saving a keep rule that already stands records an event but changes nothing, so it is not listed.
    public static StreamChanges? Reduce(SellKeepItemChanged changed, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, null);
        var kept = state.State.KeepItemIds ?? [];
        if (kept.Contains(changed.ItemId) == changed.Keep) return Unchanged(current, state);

        int[] after = [.. changed.Keep ? kept.Append(changed.ItemId).Order() : kept.Where(id => id != changed.ItemId)];
        return state.Record(context, changed.Keep ? RecentChangeKind.SellKeepAdded : RecentChangeKind.SellKeepRemoved,
            $"keep:{changed.ItemId}", state.State with { KeepItemIds = after }, null, null, changed.ItemId);
    }

    public static StreamChanges? Reduce(AuctionFeeAssumptionsSet set, StreamChanges? current, EventContext context) =>
        AuctionAssumptionsChanged(current, context, set.Assumptions);

    public static StreamChanges? Reduce(AuctionFeeAssumptionsCleared cleared, StreamChanges? current, EventContext context) =>
        AuctionAssumptionsChanged(current, context, null);

    static StreamChanges? AuctionAssumptionsChanged(StreamChanges? current, EventContext context, AuctionFeeAssumptions? after)
    {
        var state = Start(current, context, null);
        if (state.State.AuctionAssumptions == after) return Unchanged(current, state);

        return state.Record(context, RecentChangeKind.AuctionFeeAssumptionsChanged, AuctionAssumptionsPart,
            state.State with { AuctionAssumptions = after }, null, null, null);
    }

    public static StreamChanges? Reduce(AuctionPostingRuleSet set, StreamChanges? current, EventContext context) =>
        PostingRuleChanged(current, context, set.Rule.Scope, set.Rule);

    public static StreamChanges? Reduce(AuctionPostingRuleRemoved removed, StreamChanges? current, EventContext context) =>
        PostingRuleChanged(current, context, removed.Scope, null);

    public static StreamChanges? Reduce(AuctionBuyRuleSet set, StreamChanges? current, EventContext context) =>
        BuyRuleChanged(current, context, set.Rule.Scope, set.Rule);

    public static StreamChanges? Reduce(AuctionBuyRuleRemoved removed, StreamChanges? current, EventContext context) =>
        BuyRuleChanged(current, context, removed.Scope, null);

    static StreamChanges? BuyRuleChanged(StreamChanges? current, EventContext context, PostingRuleScope scope, BuyRule? after)
    {
        var state = Start(current, context, null);
        if (state.State.BuyRules?.FirstOrDefault(rule => rule.Scope == scope) == after) return Unchanged(current, state);
        var rules = BuyRule.WithRule(state.State.BuyRules, scope, after);
        return state.Record(context, RecentChangeKind.AuctionBuyRuleChanged, scope.Key("buy"),
            state.State with { BuyRules = rules }, null, null, scope.ItemId);
    }

    static StreamChanges? PostingRuleChanged(StreamChanges? current, EventContext context, PostingRuleScope scope, PostingRule? after)
    {
        var state = Start(current, context, null);
        if (state.State.PostingRules?.FirstOrDefault(rule => rule.Scope == scope) == after) return Unchanged(current, state);
        var rules = SellPreferences.WithRule(state.State.PostingRules, scope, after);
        return state.Record(context, RecentChangeKind.AuctionPostingRuleChanged, scope.Key(),
            state.State with { PostingRules = rules }, null, null, scope.ItemId);
    }

    // The undo command appends this right after its compensating event, so the newest entry is that compensation.
    // It is tagged as undo-created even when adding it pushed the undone entry out of the list.
    public static StreamChanges? Reduce(StreamChangeUndone undone, StreamChanges? current)
    {
        if (current is null) return null;
        var compensation = current.Entries.LastOrDefault() is { UndoOf: null } newest && newest.Id > undone.ChangeId ? newest : null;
        return current with
        {
            Entries =
            [
                .. current.Entries.Select(entry =>
                    entry.Id == undone.ChangeId ? entry with { Undone = true }
                    : entry.Id == compensation?.Id ? entry with { UndoOf = undone.ChangeId }
                    : entry)
            ]
        };
    }

    // Deleting the workspace removes its streams; the changes recorded on them go with them.
    public static StreamChanges? Reduce(WorkspaceItemRemoved removed, StreamChanges? current) => null;

    public static StreamChanges? Reduce(WorkspaceDeleted deleted, StreamChanges? current) => null;

    internal StreamChange? Find(long id) => Entries.FirstOrDefault(entry => entry.Id == id);

    /// <summary>
    /// Whether the entry can be undone now, by the rules of <c>RecentChanges.AvailabilityOf</c>. Every change to a
    /// part of the stream is an entry here, and a later one makes this one stale, so a change that is not stale
    /// always finds its part as it left it.
    /// </summary>
    internal UndoAvailability AvailabilityOf(StreamChange change, DateTimeOffset now)
    {
        if (change.Undone) return UndoAvailability.Undone;
        if (change.UndoOf is not null || !HasInverse(change.Kind)) return UndoAvailability.NotSupported;
        if (now - change.At > RecentChanges.UndoWindow) return UndoAvailability.Expired;
        if (change.Kind == RecentChangeKind.WatchlistItemOrganized && LastWatchReset > change.Id) return UndoAvailability.Superseded;
        if (Entries.Any(later => later.Id > change.Id && later is { Undone: false, UndoOf: null } && later.Touches.Intersect(change.Touches).Any()))
            return UndoAvailability.Superseded;
        if (change.TimerAfter is { } timer && State.Timer != timer) return UndoAvailability.Superseded;
        return GdkpIsAsLeft(change) ? UndoAvailability.Available : UndoAvailability.TargetGone;
    }

    bool GdkpIsAsLeft(StreamChange change) => change.GdkpAfter is null || State.Gdkp == change.GdkpAfter;

    /// <summary>
    /// This journal as it will be once the event is appended to its stream. Undoing a group (ADR 0189) folds each
    /// compensating event with the reducers above, so the simulation cannot drift from what the append produces.
    /// </summary>
    internal StreamChanges? After(object appended, EventContext context) => appended switch
    {
        FarmRouteCurrentVersionRestored restored => Reduce(restored, this, context),
        ReputationTurnInSaved turnInSaved => Reduce(turnInSaved, this, context),
        ReputationTurnInRemoved turnInRemoved => Reduce(turnInRemoved, this, context),
        EncounterPrepNoteSaved saved => Reduce(saved, this, context),
        EncounterPrepNoteRemoved removed => Reduce(removed, this, context),
        LevelingTargetSet set => Reduce(set, this, context),
        LevelingTargetCleared cleared => Reduce(cleared, this, context),
        AddonSetupRestored restored => Reduce(restored, this, context),
        AddonSetupRemoved removed => Reduce(removed, this, context),
        FarmSessionRouteVersionLinked linked => Reduce(linked, this, context),
        FarmSessionNoteRemoved note => Reduce(note, this, context),
        ReputationGoalRestored restored => Reduce(restored, this, context),
        GearGoalSlotRestored restored => Reduce(restored, this, context),
        RosterPlanRestored restored => Reduce(restored, this, context),
        WatchlistGroupChanged changed => Reduce(changed, this, context),
        WatchlistItemOrganized organized => Reduce(organized, this, context),
        TalentPlanChangeRestored restored => Reduce(restored, this, context),
        ProfessionSpecializationRecorded recorded => Reduce(recorded, this, context),
        ProfessionSpecializationCleared cleared => Reduce(cleared, this, context),
        CharacterTimerSet set => Reduce(set, this, context),
        ReminderCharacterChanged changed => Reduce(changed, this, context),
        ReminderCreationUndone undone => Reduce(undone, this, context),
        ReminderChangeUndone undone => Reduce(undone, this, context),
        WeekBlockRemoved removed => Reduce(removed, this, context),
        WeekBlockMoved moved => Reduce(moved, this, context),
        WeekBlockRestored restored => Reduce(restored, this, context),
        MailRoutingRuleRemoved removed => Reduce(removed, this, context),
        MailRoutingRuleUpdated updated => Reduce(updated, this, context),
        MailRoutingRuleRestored restored => Reduce(restored, this, context),
        ItemReserveSet set => Reduce(set, this, context),
        RestockProfileSaveUndone undone => Reduce(undone, this, context),
        CharacterRolesSet set => Reduce(set, this, context),
        TrackedWeaponTypeSet set => Reduce(set, this, context),
        SectionSourcePreferenceSet set => Reduce(set, this, context),
        CharacterRestored restored => Reduce(restored, this, context),
        StreamChangeUndone undone => Reduce(undone, this),
        _ => AfterSellOrGdkp(appended, context)
    };

    StreamChanges? AfterSellOrGdkp(object appended, EventContext context) => appended switch
    {
        SellKeepItemChanged changed => Reduce(changed, this, context),
        AuctionFeeAssumptionsSet set => Reduce(set, this, context),
        AuctionFeeAssumptionsCleared cleared => Reduce(cleared, this, context),
        AuctionPostingRuleSet set => Reduce(set, this, context),
        AuctionBuyRuleSet set => Reduce(set, this, context),
        AuctionBuyRuleRemoved removed => Reduce(removed, this, context),
        AuctionPostingRuleRemoved removed => Reduce(removed, this, context),
        GdkpCashRevised revised => Reduce(revised, this, context),
        LedgerEntryVoided voided => Reduce(voided, this, context),
        GdkpCashUnvoided unvoided => Reduce(unvoided, this, context),
        _ => throw new InvalidOperationException($"No simulation for {appended.GetType().Name}.")
    };

    // Restoring a character, and every entry an undo creates, has no exact inverse: the time of the earlier archive,
    // or of the change that was undone, cannot be written back.
    static bool HasInverse(RecentChangeKind kind) => kind is
        RecentChangeKind.ReminderCreated or RecentChangeKind.ReminderSnoozed or RecentChangeKind.ReminderCompleted or RecentChangeKind.ReminderAdvanced
        or RecentChangeKind.WeekBlockPlaced or RecentChangeKind.WeekBlockMoved or RecentChangeKind.WeekBlockRemoved
        or RecentChangeKind.MailRuleDefined or RecentChangeKind.MailRuleUpdated or RecentChangeKind.MailRuleRemoved
        or RecentChangeKind.ItemReserveSet or RecentChangeKind.RestockProfileSaved or RecentChangeKind.CharacterRolesSet
        or RecentChangeKind.CharacterArchived or RecentChangeKind.SellKeepAdded or RecentChangeKind.SellKeepRemoved
        or RecentChangeKind.AuctionFeeAssumptionsChanged or RecentChangeKind.AuctionPostingRuleChanged or RecentChangeKind.AuctionBuyRuleChanged
        or RecentChangeKind.FarmSessionNoteAdded or RecentChangeKind.FarmRouteVersionChanged or RecentChangeKind.FarmSessionRouteChanged
        or RecentChangeKind.ReminderCharacterChanged or RecentChangeKind.ReputationGoalChanged or RecentChangeKind.GearGoalChanged
        or RecentChangeKind.GdkpCashRecorded or RecentChangeKind.GdkpCashRevised or RecentChangeKind.GdkpCashVoided
        or RecentChangeKind.TalentPlanChanged or RecentChangeKind.TrackedWeaponTypeChanged
        or RecentChangeKind.RosterPlanSet or RecentChangeKind.RosterPlanCleared
        or RecentChangeKind.ProfessionSpecializationRecorded or RecentChangeKind.ProfessionSpecializationCleared
        or RecentChangeKind.EncounterPrepNoteSaved or RecentChangeKind.EncounterPrepNoteRemoved
        or RecentChangeKind.ReputationTurnInSaved or RecentChangeKind.ReputationTurnInRemoved
        or RecentChangeKind.SectionSourcePinned or RecentChangeKind.SectionSourcePinCleared
        or RecentChangeKind.WatchlistGroupChanged or RecentChangeKind.WatchlistItemOrganized
        or RecentChangeKind.AddonSetupSaved or RecentChangeKind.AddonSetupRemoved
        or RecentChangeKind.TimerRedated or RecentChangeKind.TimerDismissed
        or RecentChangeKind.LevelingTargetSet or RecentChangeKind.LevelingTargetCleared;

    CharacterId Character() => new(Id.Value);

    StreamChanges Record(EventContext context, RecentChangeKind kind, string part, AuthoredState after, string? label, CharacterId? ownerId, int? itemId,
        ReputationGoalChange? reputation = null, GearGoalChange? gear = null, FarmNoteChange? farmNote = null, TalentPlanChange? talentPlan = null,
        SpecializationChange? specialization = null, FarmRouteVersionChange? farmRoute = null, FarmSessionRouteChange? farmSessionRoute = null, SourcedSection? pinnedSection = null,
        EncounterPrepChange? encounterPrep = null, AddonSetupChange? addonSetup = null, ReputationTurnInChange? turnIn = null, LevelingTargetChange? levelingTarget = null) =>
        this with
        {
            State = after,
            Entries =
            [
                .. Entries.Append(new StreamChange((long)context.SequenceNumber.Value, context.Occurred, kind, [part], State, label, ownerId, itemId,
                    CorrelationId: Correlation(context), GdkpAfter: after.Gdkp, Reputation: reputation, Gear: gear, BulkGroupId: BulkEditRecorded.GroupOf(context), FarmNote: farmNote, TalentPlan: talentPlan,
                    Specialization: specialization, FarmRoute: farmRoute, FarmSessionRoute: farmSessionRoute, PinnedSection: pinnedSection,
                    EncounterPrep: encounterPrep, AddonSetup: addonSetup, TimerAfter: after.Timer, TurnIn: turnIn, LevelingTarget: levelingTarget)).TakeLast(MaximumEntries)
            ]
        };

    // The ledger's shared void event only matters here if the stream has a GDKP entry.
    static StreamChanges? GdkpChanged(StreamChanges? current, EventContext context, RecentChangeKind kind, LedgerEntry? after)
    {
        if (after is null || after == current?.State.Gdkp) return current;
        var state = Start(current, context, after.WorkspaceId);
        return state.Record(context, kind, GdkpPart, state.State with { Gdkp = after }, after.Description, after.CharacterId, null);
    }

    static StreamChanges? ReminderChanged(
        StreamChanges? current, EventContext context, WorkspaceId? workspaceId, RecentChangeKind kind, Func<Reminder?, Reminder?> apply)
    {
        var state = Start(current, context, workspaceId);
        var prior = state.State.Reminder;
        var after = apply(prior);
        if (after == prior) return Unchanged(current, state);

        var shown = after ?? prior;
        return state.Record(context, kind, ReminderPart, state.State with { Reminder = after }, shown?.Text, shown?.CharacterId, null);
    }

    static StreamChanges? BlockChanged(
        StreamChanges? current, EventContext context, WorkspaceId? workspaceId, RecentChangeKind kind, Func<WeekBlock?, WeekBlock?> apply)
    {
        var state = Start(current, context, workspaceId);
        var prior = state.State.Block;
        var after = apply(prior);
        if (after == prior) return Unchanged(current, state);

        var shown = after ?? prior;
        return state.Record(context, kind, BlockPart, state.State with { Block = after }, shown?.Title, shown?.CharacterId, null);
    }

    // Records compare arrays by reference, so the entered item IDs are compared by content.
    static StreamChanges? RuleChanged(
        StreamChanges? current, EventContext context, WorkspaceId? workspaceId, RecentChangeKind kind, Func<MailRoutingRule?, MailRoutingRule?> apply)
    {
        var state = Start(current, context, workspaceId);
        var prior = state.State.Rule;
        var after = apply(prior);
        if (after is null && prior is null) return Unchanged(current, state);
        if (after is not null && prior is not null && after with { ItemIds = prior.ItemIds } == prior && after.ItemIds.SequenceEqual(prior.ItemIds)) return Unchanged(current, state);

        var shown = after ?? prior;
        return state.Record(context, kind, RulePart, state.State with { Rule = after }, shown?.Name, shown?.DestinationId, null);
    }

    static StreamChanges Start(StreamChanges? current, EventContext context, WorkspaceId? workspaceId)
    {
        var state = current ?? new(new ChangeStreamId(Guid.Parse(context.EventSourceId.Value)), workspaceId, [], new());
        return state.WorkspaceId is null && workspaceId is not null ? state with { WorkspaceId = workspaceId } : state;
    }

    // An event that changes nothing leaves a stream without a journal without one.
    static StreamChanges? Unchanged(StreamChanges? current, StreamChanges state) => current is null ? null : state;

    static Guid? Correlation(EventContext context) => context.CorrelationId?.Value is { } id && id != Guid.Empty ? id : null;
}

/// <summary>
/// A recent change on a stream of its own was undone by the event appended to that stream just before this one
/// (ADR 0202). It marks the entry in the Recent changes list, as <c>ChangeUndone</c> does on the workspace stream;
/// the authored state itself is carried by that compensating event.
/// </summary>
[EventType("stream-change-undone")]
public record StreamChangeUndone(long ChangeId);
