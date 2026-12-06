using ForeverAtlas.Agenda.Timers;
using ForeverAtlas.Agenda.Timers.Listing;
using ForeverAtlas.Agenda.Timers.Setting;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Progression.Leveling.TargetClearing;
using ForeverAtlas.Progression.Leveling.TargetSetting;
using ForeverAtlas.Progression.Leveling.Targets;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Settings.SetupVault.Removing;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Reminders.Undoing;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Agenda.WeekPlan.Moving;
using ForeverAtlas.Agenda.WeekPlan.Removing;
using ForeverAtlas.Agenda.WeekPlan.Restoring;
using ForeverAtlas.Characters.WeaponSkills.Tracking;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.MailRouting.Removing;
using ForeverAtlas.Inventory.MailRouting.Restoring;
using ForeverAtlas.Inventory.MailRouting.Updating;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Inventory.Restock.Undoing;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Entries.Voiding;
using ForeverAtlas.Ledger.Gdkp;
using ForeverAtlas.Ledger.Gdkp.Removing;
using ForeverAtlas.Ledger.Gdkp.Revising;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Removing;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.PostingRules.Setting;
using ForeverAtlas.Market.Selling.PostingRules.Removing;
using ForeverAtlas.Market.Selling.Assumptions;
using ForeverAtlas.Market.Selling.Keeping;
using ForeverAtlas.Workspaces.Changes.Listing;
using ForeverAtlas.Workspaces.Changes.Undoing;
using ForeverAtlas.Workspaces.Workspace;

using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Progression.Reputation.TurnIns.Removing;
using ForeverAtlas.Progression.Reputation.TurnIns.Saving;
using ForeverAtlas.Progression.EncounterPrep.Removing;
using ForeverAtlas.Progression.EncounterPrep.Saving;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Progression.Reputation.Progress;

using ForeverAtlas.Agenda.Reminders.Reassigning;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Farming.Sessions.Noting;

namespace ForeverAtlas.Workspaces.Changes.Journal;

/// <summary>
/// What an undo reads beyond the change lists: the workspace, single read models by key, and the number of mail
/// routing rules. When several changes are undone together (ADR 0189), <see cref="Apply"/> folds each decided
/// event in, so a later decision sees the ledger state, characters and rule count the earlier ones leave.
/// </summary>
internal sealed class UndoReads(WorkspaceId workspaceId, WorkspaceContents workspace, IDecisionReads reads, IReadModels models,
    IEventLog? log = null, IEventTypes? eventTypes = null)
{
    AddonSetupVault? _setupVault;
    bool _readSetupVault;
    readonly Dictionary<Guid, CharacterDetail?> _characters = [];
    readonly Dictionary<Guid, LedgerEntry?> _ledgerEntries = [];
    readonly Dictionary<Guid, ReputationState?> _reputation = [];
    readonly Dictionary<Guid, CharacterGearPlan?> _gear = [];
    readonly Dictionary<Guid, FarmSession?> _sessions = [];
    readonly Dictionary<Guid, CharacterTalentPlans?> _talentPlans = [];
    readonly Dictionary<Guid, CharacterRosterPlan?> _rosterPlans = [];
    readonly Dictionary<Guid, CharacterSpecializations?> _specializations = [];
    AuthoredFarmRouteBook? _farmRoutes;
    bool _readFarmRoutes;
    LevelingTargetBook? _levelingTargets;
    bool _readLevelingTargets;
    EncounterPrepBook? _encounterNotes;
    bool _readEncounterNotes;
    TurnInRecipeBook? _turnIns;
    bool _readTurnIns;
    int? _rules;
    int _rulesDelta;

    internal WorkspaceId WorkspaceId { get; } = workspaceId;
    internal WorkspaceContents Workspace { get; } = workspace;

    internal async Task<CharacterDetail?> Character(Guid id)
    {
        if (!_characters.TryGetValue(id, out var character))
            _characters[id] = character = (await reads.Get<CharacterDetail>(id)).Instance;
        return character;
    }

    internal async Task<LedgerEntry?> Ledger(Guid id)
    {
        if (!_ledgerEntries.TryGetValue(id, out var entry))
            _ledgerEntries[id] = entry = (await reads.Get<LedgerEntry>(id)).Instance;
        return entry;
    }

    internal async Task<WatchlistGroups?> WatchGroups(Guid id) => (await reads.Get<WatchlistGroups>(id)).Instance;

    internal async Task<WatchlistEntry?> Watched(Guid id) => (await reads.Get<WatchlistEntry>(id)).Instance;

    internal async Task<CharacterTimer?> Timer(Guid id) => (await reads.Get<CharacterTimer>(id)).Instance;

    internal async Task<StreamChanges?> Journal(Guid streamId) => (await reads.Get<StreamChanges>(streamId)).Instance;

    internal async Task<ReputationState?> Reputation(Guid id)
    {
        if (!_reputation.TryGetValue(id, out var state)) _reputation[id] = state = (await reads.Get<ReputationState>(id)).Instance;
        return state;
    }

    internal async Task<CharacterGearPlan?> Gear(Guid id)
    {
        if (!_gear.TryGetValue(id, out var state)) _gear[id] = state = (await reads.Get<CharacterGearPlan>(id)).Instance;
        return state;
    }

    internal async Task<FarmSession?> Session(Guid id)
    {
        if (!_sessions.TryGetValue(id, out var state)) _sessions[id] = state = (await reads.Get<FarmSession>(id)).Instance;
        return state;
    }

    internal async Task<CharacterRosterPlan?> AltPlan(Guid id)
    {
        if (!_rosterPlans.TryGetValue(id, out var state)) _rosterPlans[id] = state = (await reads.Get<CharacterRosterPlan>(id)).Instance;
        return state;
    }

    internal async Task<CharacterTalentPlans?> TalentPlans(Guid id)
    {
        if (!_talentPlans.TryGetValue(id, out var state)) _talentPlans[id] = state = (await reads.Get<CharacterTalentPlans>(id)).Instance;
        return state;
    }

    internal async Task<CharacterSpecializations?> Specializations(Guid id)
    {
        if (!_specializations.TryGetValue(id, out var state)) _specializations[id] = state = (await reads.Get<CharacterSpecializations>(id)).Instance;
        return state;
    }

    internal async Task<AuthoredFarmRouteBook?> FarmRoutes()
    {
        if (!_readFarmRoutes)
        {
            _farmRoutes = (await reads.Get<AuthoredFarmRouteBook>(WorkspaceId.Value)).Instance;
            _readFarmRoutes = true;
        }
        return _farmRoutes;
    }

    internal async Task<LevelingTargetBook?> LevelingTargets()
    {
        if (!_readLevelingTargets)
        {
            _levelingTargets = (await reads.Get<LevelingTargetBook>(WorkspaceId.Value)).Instance;
            _readLevelingTargets = true;
        }
        return _levelingTargets;
    }

    internal async Task<EncounterPrepBook?> EncounterNotes()
    {
        if (!_readEncounterNotes)
        {
            _encounterNotes = (await reads.Get<EncounterPrepBook>(WorkspaceId.Value)).Instance;
            _readEncounterNotes = true;
        }
        return _encounterNotes;
    }

    internal async Task<AddonSetupVault?> SetupVault()
    {
        if (!_readSetupVault)
        {
            _setupVault = (await reads.Get<AddonSetupVault>(WorkspaceId.Value)).Instance;
            _readSetupVault = true;
        }
        return _setupVault;
    }

    internal Task<AddonSetupDetails?> SetupRevision(Guid entry, ulong revision) => log is not null && eventTypes is not null
        ? AddonSetupUndo.Revision(log, eventTypes, WorkspaceId, entry, revision)
        : Task.FromResult<AddonSetupDetails?>(null);

    internal async Task<TurnInRecipeBook?> TurnIns()
    {
        if (!_readTurnIns)
        {
            _turnIns = (await reads.Get<TurnInRecipeBook>(WorkspaceId.Value)).Instance;
            _readTurnIns = true;
        }
        return _turnIns;
    }

    // The count is a query over the stored rules, not a guarded decision read (ADR 0202, limits).
    internal async Task<int> Rules() =>
        (_rules ??= (await models.Current<MailRoutingRule>(rule => rule.WorkspaceId == WorkspaceId)).Count) + _rulesDelta;

    /// <summary>
    /// Folds an event the undo will append into what later decisions read: character events with the reducers of
    /// <see cref="CharacterDetail"/>, GDKP events with the reducers of <see cref="LedgerEntry"/>, and rule changes into the count.
    /// </summary>
    /// <param name="streamId">The stream the event goes to.</param>
    /// <param name="appended">The event.</param>
    /// <returns>Awaitable task.</returns>
    internal async Task Apply(Guid streamId, object appended)
    {
        switch (appended)
        {
            case ReputationTurnInSaved turnInSaved:
                _turnIns = TurnInRecipeBook.Reduce(turnInSaved, await TurnIns());
                break;
            case ReputationTurnInRemoved turnInRemoved:
                _turnIns = TurnInRecipeBook.Reduce(turnInRemoved, await TurnIns());
                break;
            case LevelingTargetSet set:
                _levelingTargets = LevelingTargetBook.Reduce(set, await LevelingTargets());
                break;
            case LevelingTargetCleared cleared:
                _levelingTargets = LevelingTargetBook.Reduce(cleared, await LevelingTargets());
                break;
            case EncounterPrepNoteSaved saved:
                _encounterNotes = EncounterPrepBook.Reduce(saved, await EncounterNotes());
                break;
            case EncounterPrepNoteRemoved removed:
                _encounterNotes = EncounterPrepBook.Reduce(removed, await EncounterNotes());
                break;
            case AddonSetupRestored restored:
                _setupVault = AddonSetupVault.Reduce(restored, await SetupVault(), EventContext.EmptyWithEventSourceId(WorkspaceId));
                break;
            case AddonSetupRemoved removed:
                _setupVault = AddonSetupVault.Reduce(removed, await SetupVault());
                break;
            case FarmRouteCurrentVersionRestored restored:
                _farmRoutes = AuthoredFarmRouteBook.Reduce(restored, await FarmRoutes(), EventContext.EmptyWithEventSourceId(WorkspaceId));
                break;
            case FarmSessionRouteVersionLinked linked:
                _sessions[streamId] = FarmSession.Reduce(linked, await Session(streamId));
                break;
            case FarmSessionNoteRemoved note:
                _sessions[streamId] = FarmSession.Reduce(note, await Session(streamId));
                break;
            case ReputationGoalRestored reputation:
                _reputation[streamId] = ReputationState.Reduce(reputation, await Reputation(streamId), EventContext.EmptyWithEventSourceId(new ChangeStreamId(streamId)));
                break;
            case GearGoalSlotRestored gear:
                _gear[streamId] = CharacterGearPlan.Reduce(gear, await Gear(streamId), EventContext.EmptyWithEventSourceId(new ChangeStreamId(streamId)));
                break;
            case RosterPlanRestored restored:
                _rosterPlans[streamId] = CharacterRosterPlan.Reduce(restored, await AltPlan(streamId), EventContext.EmptyWithEventSourceId(new ChangeStreamId(streamId)));
                break;
            case TalentPlanChangeRestored talentPlan:
                _talentPlans[streamId] = CharacterTalentPlans.Reduce(talentPlan, await TalentPlans(streamId), EventContext.EmptyWithEventSourceId(new ChangeStreamId(streamId)));
                break;
            case ProfessionSpecializationRecorded recorded:
                _specializations[streamId] = CharacterSpecializations.Reduce(recorded, await Specializations(streamId), EventContext.EmptyWithEventSourceId(new ChangeStreamId(streamId)));
                break;
            case ProfessionSpecializationCleared cleared:
                _specializations[streamId] = CharacterSpecializations.Reduce(cleared, await Specializations(streamId));
                break;
            case LedgerEntryVoided or GdkpCashRevised or GdkpCashUnvoided:
                _ledgerEntries[streamId] = FoldLedger(appended, await Ledger(streamId));
                break;
            case MailRoutingRuleRemoved: _rulesDelta--; break;
            case MailRoutingRuleRestored: _rulesDelta++; break;
            case CharacterRestored restored: _characters[streamId] = CharacterDetail.Reduce(restored, await Character(streamId)); break;
            case CharacterIdentityReleased released: _characters[streamId] = CharacterDetail.Reduce(released, await Character(streamId)); break;
            case CharacterRolesSet set: _characters[streamId] = CharacterDetail.Reduce(set, await Character(streamId)); break;
            case TrackedWeaponTypeSet set: _characters[streamId] = CharacterDetail.Reduce(set, await Character(streamId)); break;
            case SectionSourcePreferenceSet set: _characters[streamId] = CharacterDetail.Reduce(set, await Character(streamId)); break;
        }
    }

    static LedgerEntry? FoldLedger(object appended, LedgerEntry? entry) => appended switch
    {
        LedgerEntryVoided voided => LedgerEntry.Reduce(voided, entry),
        GdkpCashRevised revised => LedgerEntry.Reduce(revised, entry),
        GdkpCashUnvoided unvoided => LedgerEntry.Reduce(unvoided, entry),
        _ => entry
    };
}

/// <summary>
/// Decides the undo of one change recorded on a stream of its own (ADR 0202): the single event that writes the
/// earlier authored state back to that stream, or the reason it is refused. It follows the rule of ADR 0179: the
/// earlier state is put back exactly or nothing is written.
/// </summary>
internal static class StreamUndo
{
    internal static async Task<(object? Compensation, UndoProblem? Problem)> Decide(StreamChanges journal, StreamChange change, UndoReads reads, DateTimeOffset now)
    {
        var availability = journal.AvailabilityOf(change, now);
        if (Unavailable(availability, change.GdkpAfter is not null) is { } unavailable) return (null, unavailable);
        if (change.Kind is RecentChangeKind.GdkpCashRecorded or RecentChangeKind.GdkpCashRevised or RecentChangeKind.GdkpCashVoided)
            return await UndoGdkp(journal.Id.Value, change, reads);
        if (change.TurnIn is { } turnIn) return await UndoTurnIn(journal.Id.Value, turnIn, reads);
        if (change.LevelingTarget is { } target) return await LevelingTargetUndo.Decide(journal.Id.Value, target, reads);
        if (change.EncounterPrep is { } encounter) return await UndoEncounter(journal.Id.Value, encounter, reads);
        if (change.AddonSetup is { } setup)
            return journal.Id.Value == reads.WorkspaceId.Value ? await AddonSetupUndo.Decide(setup, reads) : (null, UndoProblem.StateChanged);
        if (change.Kind is RecentChangeKind.TimerRedated or RecentChangeKind.TimerDismissed)
            return await UndoTimer(journal, change, reads);
        if (change.FarmRoute is { } route)
            return journal.Id.Value == reads.WorkspaceId.Value && (await reads.FarmRoutes())?.Find(route.RouteId) is { } history &&
                history.CurrentVersionId == route.After && (route.Before is null || history.Versions.Any(version => version.Id == route.Before))
                ? (new FarmRouteCurrentVersionRestored(route.RouteId, route.Before), null) : (null, UndoProblem.StateChanged);
        if (change.FarmSessionRoute is { } link)
            return await reads.Session(journal.Id.Value) is { IsSample: false, CharacterId: { } owner } linkedSession &&
                linkedSession.WorkspaceId == reads.WorkspaceId && reads.Workspace.CharacterIds.Contains(owner.Value) &&
                linkedSession.AuthoredRouteVersionId == link.After && (link.Before is null || (await reads.FarmRoutes())?.HasVersion(link.Before.Value) == true)
                ? (new FarmSessionRouteVersionLinked(link.Before), null) : (null, UndoProblem.StateChanged);
        if (change.FarmNote is { } note)
            return await reads.Session(journal.Id.Value) is { } session && session.WorkspaceId == reads.WorkspaceId &&
                note.Index >= 0 && session.Notes.ElementAtOrDefault(note.Index) == note.Note
                ? (new FarmSessionNoteRemoved(note.Index), null) : (null, UndoProblem.StateChanged);
        if (change.Specialization is { } specialization) return await UndoSpecialization(journal.Id.Value, specialization, reads);
        if (change.TalentPlan is { } talentPlan) return await UndoTalentPlan(journal.Id.Value, talentPlan, reads);
        if (change.Kind == RecentChangeKind.WatchlistGroupChanged) return await UndoWatchlistGroup(journal, change, reads);
        if (change.Kind == RecentChangeKind.WatchlistItemOrganized) return await UndoWatchlistItem(journal, change, reads);
        if (change.Kind is RecentChangeKind.RosterPlanSet or RecentChangeKind.RosterPlanCleared)
            return await UndoRosterPlan(journal, change, reads);
        if (change.Reputation is not null || change.Gear is not null) return await UndoCharacterGoal(journal.Id.Value, change, reads);
        var (compensation, problem) = await DecideOther(journal, change, reads);
        return (compensation, problem is null ? null : new UndoProblem(problem));
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoTimer(StreamChanges journal, StreamChange change, UndoReads reads)
    {
        var current = await reads.Timer(journal.Id.Value);
        if (change.Prior.Timer is not { Source: TimerSource.Manual, IsRemoved: false } prior || current is null || current != journal.State.Timer ||
            current.WorkspaceId != reads.WorkspaceId || !reads.Workspace.CharacterIds.Contains(prior.CharacterId.Value) ||
            await reads.Character(prior.CharacterId.Value) is not { RetiredAt: null })
            return (null, UndoProblem.StateChanged);
        return (new CharacterTimerSet(prior.WorkspaceId, prior.CharacterId, prior.Kind, prior.Label, prior.SharedGroup,
            prior.ReadyAt, prior.Source, prior.RecordedAt), null);
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoWatchlistGroup(StreamChanges journal, StreamChange change, UndoReads reads)
    {
        var part = change.Touches.Single();
        var current = await reads.WatchGroups(journal.Id.Value);
        if (current is null || current.WorkspaceId != reads.WorkspaceId) return (null, UndoProblem.StateChanged);
        var before = change.Prior.WatchGroups?.FirstOrDefault(group => StreamChanges.WatchlistGroupPart(group.Id) == part);
        var after = journal.State.WatchGroups?.FirstOrDefault(group => StreamChanges.WatchlistGroupPart(group.Id) == part);
        if ((before ?? after) is not { } changed || current.Groups.FirstOrDefault(group => group.Id == changed.Id) != after)
            return (null, UndoProblem.StateChanged);
        if (before is not null && !WatchlistGroups.CanSet(current.Groups, before.Id, before.Name))
            return (null, new("The earlier group no longer fits within the group limit or its name is now in use."));
        return (new WatchlistGroupChanged(reads.WorkspaceId, changed.Id, before?.Name), null);
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoWatchlistItem(StreamChanges journal, StreamChange change, UndoReads reads)
    {
        var current = await reads.Watched(journal.Id.Value);
        var before = change.Prior.WatchedItem;
        if (current is null || current.WorkspaceId != reads.WorkspaceId || !StreamChanges.SameWatchlistItem(current, journal.State.WatchedItem) ||
            (before is null && (current.AlertAboveCopper is not null || current.AlertBelowCopper is not null)))
            return (null, UndoProblem.StateChanged);
        return (new WatchlistItemOrganized(reads.WorkspaceId, current.MarketKey, current.ItemId,
            before is null ? null : before.Organization ?? WatchlistOrganization.Empty), null);
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoTurnIn(Guid streamId, ReputationTurnInChange change, UndoReads reads)
    {
        if (streamId != reads.WorkspaceId.Value || reads.Workspace.IsDemo) return (null, UndoProblem.StateChanged);
        var book = await reads.TurnIns();
        if (book?.Find(change.FactionId) != change.After) return (null, UndoProblem.StateChanged);
        if (change.After is null && book?.Recipes.Length >= TurnInRecipeBook.MaximumEntries)
            return (null, UndoProblem.StateChanged);
        return (change.Before is { } before ? new ReputationTurnInSaved(reads.WorkspaceId, before)
            : new ReputationTurnInRemoved(reads.WorkspaceId, change.FactionId), null);
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoEncounter(Guid streamId, EncounterPrepChange change, UndoReads reads)
    {
        if (streamId != reads.WorkspaceId.Value || reads.Workspace.IsDemo) return (null, UndoProblem.StateChanged);
        var book = await reads.EncounterNotes();
        if (book?.Find(change.Key) != change.After ||
            (change.After is null && change.Before is not null && book?.Entries.Length >= EncounterPrepBook.MaximumEntries))
            return (null, UndoProblem.StateChanged);
        return (change.Before is { } before ? new EncounterPrepNoteSaved(reads.WorkspaceId, before)
            : new EncounterPrepNoteRemoved(reads.WorkspaceId, change.Key), null);
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoRosterPlan(StreamChanges journal, StreamChange change, UndoReads reads)
    {
        var id = journal.Id.Value;
        if (!RosterPlan.CanEdit(reads.WorkspaceId, new(id), await reads.Character(id), reads.Workspace))
            return (null, new(RosterPlan.CharacterUnavailable));
        var current = await reads.AltPlan(id);
        if (current is null || current.WorkspaceId != reads.WorkspaceId || !current.Plan.SameAs(journal.State.AltPlan))
            return (null, UndoProblem.StateChanged);
        return (new RosterPlanRestored(reads.WorkspaceId, change.Prior.AltPlan ?? RosterPlan.Empty), null);
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoSpecialization(Guid id, SpecializationChange change, UndoReads reads)
    {
        if (!CharacterSpecializations.IsActive(reads.WorkspaceId, new(id), await reads.Character(id), reads.Workspace))
            return (null, new("Choose an active character in this workspace."));
        var current = await reads.Specializations(id);
        if (current?.Find(change.ProfessionKey) != change.After ||
            (change.After is null && change.Before is not null && current?.Entries.Length >= CharacterSpecializations.MaximumEntries))
            return (null, UndoProblem.StateChanged);
        return (change.Before is { } before ? new ProfessionSpecializationRecorded(reads.WorkspaceId, before)
            : new ProfessionSpecializationCleared(reads.WorkspaceId, change.ProfessionKey), null);
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoTalentPlan(Guid id, TalentPlanChange change, UndoReads reads)
    {
        if (!TalentBuildCharacter.IsActive(reads.WorkspaceId, new(id), await reads.Character(id), reads.Workspace))
            return (null, new(TalentBuildCharacter.NotAvailable));
        var plans = await reads.TalentPlans(id);
        if (plans is null || plans.TargetBuildId != change.NextTarget || !TalentBuild.Same(plans.Find(change.BuildId), change.After))
            return (null, UndoProblem.StateChanged);
        return (new TalentPlanChangeRestored(reads.WorkspaceId, change.BuildId, change.Before, change.PriorTarget), null);
    }

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoCharacterGoal(Guid id, StreamChange change, UndoReads reads)
    {
        if (await reads.Character(id) is not { RetiredAt: null } character || character.WorkspaceId != reads.WorkspaceId)
            return (null, new("Character not found in this workspace."));
        if (change.Reputation is { } reputation && StreamChanges.ReputationGoalFor(await reads.Reputation(id), reputation.Faction) == reputation.After)
            return (new ReputationGoalRestored(reputation.Faction, reputation.Before), null);
        if (change.Gear is { } gear && StreamChanges.GearGoalsFor(await reads.Gear(id), gear.Slot).SequenceEqual(gear.After))
            return (new GearGoalSlotRestored(gear.Slot, gear.Before), null);
        return (null, UndoProblem.StateChanged);
    }

    static async Task<(object? Compensation, string? Problem)> DecideOther(StreamChanges journal, StreamChange change, UndoReads reads)
    {
        var prior = change.Prior;
        var current = journal.State;
        return change.Kind switch
        {
            RecentChangeKind.ReminderCharacterChanged when prior.Reminder is { } before && current.Reminder is { CompletedAt: null } =>
                await UndoReminderOwner(before.CharacterId, reads),
            RecentChangeKind.ReminderCreated when current.Reminder is not null => (new ReminderCreationUndone(), null),
            RecentChangeKind.ReminderSnoozed or RecentChangeKind.ReminderCompleted or RecentChangeKind.ReminderAdvanced
                when prior.Reminder is { CompletedAt: null } before && current.Reminder is not null =>
                (new ReminderChangeUndone(before.DueAt, before.SnoozedUntil), null),

            RecentChangeKind.WeekBlockPlaced when current.Block is not null => (new WeekBlockRemoved(), null),
            RecentChangeKind.WeekBlockMoved when prior.Block is { } before && current.Block is not null =>
                (new WeekBlockMoved(before.Day, before.StartMinute, before.Minutes), null),
            RecentChangeKind.WeekBlockRemoved when prior.Block is { } before && current.Block is null => RestoreBlock(before, reads),

            RecentChangeKind.MailRuleDefined when current.Rule is not null => (new MailRoutingRuleRemoved(), null),
            RecentChangeKind.MailRuleUpdated when prior.Rule is { } before && current.Rule is not null =>
                (new MailRoutingRuleUpdated(before.Name, before.Match, before.ItemIds, before.PlanId, before.DestinationId, before.KeepOnSource, before.Priority), null),
            RecentChangeKind.MailRuleRemoved when prior.Rule is { } before && current.Rule is null => await RestoreRule(before, reads),

            // A reserve that was never set is the same as a cleared one: no quantity and no earmark.
            RecentChangeKind.ItemReserveSet when current.Reserve is { } reserve =>
                (new ItemReserveSet(reads.WorkspaceId, reserve.ItemId, prior.Reserve?.Quantity ?? 0, prior.Reserve?.Earmark ?? string.Empty), null),

            RecentChangeKind.RestockProfileSaved when current.Restock is { } profile => await UndoRestock(prior, profile.CharacterId, reads),

            RecentChangeKind.CharacterRolesSet => await UndoRoles(journal, prior.Roles ?? [], reads),
            RecentChangeKind.TrackedWeaponTypeChanged => await UndoTrackedWeaponType(journal, prior.TrackedWeaponType, reads),
            RecentChangeKind.SectionSourcePinned or RecentChangeKind.SectionSourcePinCleared when change.PinnedSection is { } section =>
                await UndoSectionSourcePin(journal, prior.SourcePin(section), section, reads),
            RecentChangeKind.CharacterArchived => await UndoArchive(journal, reads),

            RecentChangeKind.AuctionPostingRuleChanged => UndoPostingRule(change, current),
            RecentChangeKind.AuctionBuyRuleChanged => UndoBuyRule(change, current),
            _ => UndoSellPreference(change)
        };
    }

    static (object? Compensation, string? Problem) UndoPostingRule(StreamChange change, AuthoredState current)
    {
        var scope = PostingRuleScope.FromKey(change.Touches.Single());
        var before = change.Prior.PostingRules?.FirstOrDefault(rule => rule.Scope == scope);
        if (before is null) return (new AuctionPostingRuleRemoved(scope), null);
        if (current.PostingRules is { Length: >= PostingRule.MaximumRules } rules && !rules.Any(rule => rule.Scope == scope))
            return (null, "The workspace is at its posting-rule limit.");
        return (new AuctionPostingRuleSet(before), null);
    }

    static (object? Compensation, string? Problem) UndoBuyRule(StreamChange change, AuthoredState current)
    {
        var scope = PostingRuleScope.FromKey(change.Touches.Single());
        var before = change.Prior.BuyRules?.FirstOrDefault(rule => rule.Scope == scope);
        if (before is null) return (new AuctionBuyRuleRemoved(scope), null);
        if (current.BuyRules is { Length: >= BuyRule.MaximumRules } rules && !rules.Any(rule => rule.Scope == scope))
            return (null, "The workspace is at its buy-rule limit.");
        return (new AuctionBuyRuleSet(before), null);
    }

    static (object? Compensation, string? Problem) UndoSellPreference(StreamChange change) => change.Kind switch
    {
        RecentChangeKind.SellKeepAdded or RecentChangeKind.SellKeepRemoved when change.ItemId is { } itemId =>
            (new SellKeepItemChanged(itemId, change.Kind == RecentChangeKind.SellKeepRemoved), null),
        RecentChangeKind.AuctionFeeAssumptionsChanged when change.Prior.AuctionAssumptions is { } before => (new AuctionFeeAssumptionsSet(before), null),
        RecentChangeKind.AuctionFeeAssumptionsChanged => (new AuctionFeeAssumptionsCleared(), null),
        _ => (null, "That change cannot be undone.")
    };

    static async Task<(object? Compensation, string? Problem)> UndoReminderOwner(CharacterId? owner, UndoReads reads) =>
        owner is null || (reads.Workspace.CharacterIds.Contains(owner.Value) &&
            await reads.Character(owner.Value) is { RetiredAt: null } member && member.WorkspaceId == reads.WorkspaceId)
            ? (new ReminderCharacterChanged(owner), null)
            : (null, "The earlier character is not active in this workspace.");

    static UndoProblem? Unavailable(UndoAvailability availability, bool isGdkp) => availability switch
    {
        UndoAvailability.Available => null,
        UndoAvailability.Undone => new("That change was already undone."),
        UndoAvailability.Superseded => isGdkp ? UndoProblem.Superseded : new(UndoProblem.Superseded.Message),
        UndoAvailability.NotSupported => new("This kind of change cannot be undone here. Make the change by hand instead."),
        UndoAvailability.Expired => new($"Only changes from the last {RecentChanges.UndoWindow.Days} days can be undone."),
        _ => isGdkp ? UndoProblem.StateChanged : new(UndoProblem.StateChanged.Message)
    };

    static async Task<(object? Compensation, UndoProblem? Problem)> UndoGdkp(Guid streamId, StreamChange change, UndoReads reads)
    {
        var current = await reads.Ledger(streamId);
        if (!MatchesGdkp(current, change.GdkpAfter, reads.WorkspaceId)) return (null, UndoProblem.StateChanged);
        if (change.Kind == RecentChangeKind.GdkpCashRecorded) return (new LedgerEntryVoided(), null);
        if (change.Prior.Gdkp is not { } before) return (null, UndoProblem.GdkpPriorMissing);
        if (!await CanRestoreGdkpOwner(before.CharacterId, reads)) return (null, UndoProblem.GdkpOwnerGone);

        if (change.Kind == RecentChangeKind.GdkpCashVoided) return (new GdkpCashUnvoided(), null);
        if (before.Description is not { } raid) return (null, UndoProblem.GdkpPriorMissing);
        return (new GdkpCashRevised(before.CharacterId, new(raid), new(GdkpRaidDate.FromLedgerDate(before.HappenedAt)),
            before.Direction, before.Amount), null);
    }

    static bool MatchesGdkp(LedgerEntry? current, LedgerEntry? expected, WorkspaceId workspace) =>
        current is { Category: LedgerCategory.Gdkp } && current.WorkspaceId == workspace && current == expected;

    static async Task<bool> CanRestoreGdkpOwner(CharacterId? owner, UndoReads reads)
    {
        if (owner is null) return true;
        if (!reads.Workspace.CharacterIds.Contains(owner.Value)) return false;
        var character = await reads.Character(owner.Value);
        return character is { RetiredAt: null } && character.WorkspaceId == reads.WorkspaceId;
    }

    // As when placing: a block for a character outside the roster could not be exported and imported again.
    static (object? Compensation, string? Problem) RestoreBlock(WeekBlock before, UndoReads reads) =>
        before.CharacterId is { } owner && !reads.Workspace.CharacterIds.Contains(owner.Value)
            ? (null, "The character this block was planned for is no longer in this workspace. Place the block again instead.")
            : (new WeekBlockRestored(before.WorkspaceId, before.CharacterId, before.Kind, before.Title, before.Day, before.StartMinute, before.Minutes,
                before.Source, before.SourceId, before.PlacedAt), null);

    static async Task<(object? Compensation, string? Problem)> RestoreRule(MailRoutingRule before, UndoReads reads)
    {
        if (await reads.Rules() >= MailRoutingLimits.MaxRulesPerWorkspace)
            return (null, $"A workspace holds at most {MailRoutingLimits.MaxRulesPerWorkspace} routing rules. Remove one first.");

        return (new MailRoutingRuleRestored(before.WorkspaceId, before.Name, before.Match, before.ItemIds, before.PlanId, before.DestinationId,
            before.KeepOnSource, before.Priority, before.DefinedAt), null);
    }

    static async Task<(object? Compensation, string? Problem)> UndoRestock(AuthoredState prior, CharacterId characterId, UndoReads reads)
    {
        if (!reads.Workspace.CharacterIds.Contains(characterId.Value) || await reads.Character(characterId.Value) is null)
            return (null, "The character of this restock profile is no longer in this workspace.");

        return (new RestockProfileSaveUndone(reads.WorkspaceId, characterId, prior.Restock?.Items ?? [], prior.Restock?.SavedAt), null);
    }

    // As when setting roles: only an active character of the workspace has roles to set.
    static async Task<(object? Compensation, string? Problem)> UndoRoles(StreamChanges journal, CharacterRole[] before, UndoReads reads)
    {
        var character = await reads.Character(journal.Id.Value);
        if (character is not { RetiredAt: null } || character.WorkspaceId != reads.WorkspaceId)
            return (null, "That character is archived or linked to another. Restore it first.");
        if (!(character.Roles ?? []).SequenceEqual(journal.State.Roles ?? []))
            return (null, "The roles of that character are no longer as this change left them.");

        return (new CharacterRolesSet(before), null);
    }

    static async Task<(object? Compensation, string? Problem)> UndoTrackedWeaponType(StreamChanges journal, string? before, UndoReads reads)
    {
        var character = await reads.Character(journal.Id.Value);
        if (character is not { RetiredAt: null } || character.WorkspaceId != reads.WorkspaceId)
            return (null, "That character is archived or linked to another. Restore it first.");
        if (character.TrackedWeaponType != journal.State.TrackedWeaponType)
            return (null, "The tracked weapon type is no longer as this change left it.");

        return (new TrackedWeaponTypeSet(before), null);
    }

    static async Task<(object? Compensation, string? Problem)> UndoSectionSourcePin(
        StreamChanges journal, string? before, SourcedSection section, UndoReads reads)
    {
        var character = await reads.Character(journal.Id.Value);
        if (character is not { RetiredAt: null } || character.WorkspaceId != reads.WorkspaceId)
            return (null, "That character is archived or linked to another. Restore it first.");
        if (character.CandidateSources().Pinned(section) != journal.State.SourcePin(section))
            return (null, "The source pin is no longer as this change left it.");

        return (new SectionSourcePreferenceSet(section, before), null);
    }

    static async Task<(object? Compensation, string? Problem)> UndoArchive(StreamChanges journal, UndoReads reads)
    {
        var character = await reads.Character(journal.Id.Value);
        if (character is null || character.WorkspaceId != reads.WorkspaceId) return (null, "That character is no longer in this workspace.");
        if (character.ArchivedAt is null) return (null, "That character is not archived.");

        return (new CharacterRestored(reads.WorkspaceId), null);
    }
}
