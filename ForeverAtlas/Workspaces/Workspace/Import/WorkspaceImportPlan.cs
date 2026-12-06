using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.DropAttempts;
using ForeverAtlas.Farming.DropAttempts.Defining;
using ForeverAtlas.Farming.DropAttempts.MarkingObtained;
using ForeverAtlas.Farming.DropAttempts.RecordingAttempts;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Defining;
using ForeverAtlas.Inventory.Restock;
using ForeverAtlas.Inventory.Restock.Profile;
using ForeverAtlas.Market.Deals.Excluding;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.BuyRules.Setting;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Deals.Setting;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Progression.Gear.GearSets.Importing;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>What one section of the file contributes to the new workspace.</summary>
/// <param name="Section">Stable section code, see <see cref="WorkspaceImportSections"/>.</param>
/// <param name="Restored">Entries that will be recorded.</param>
/// <param name="Skipped">Entries left out; each one is explained by a warning.</param>
public record WorkspaceImportSection(string Section, int Restored, int Skipped);

/// <summary>Entries that are valid but cannot be restored in a new workspace.</summary>
/// <param name="Code">Stable reason code, see <see cref="WorkspaceImportWarnings"/>.</param>
/// <param name="Count">How many entries the reason applies to.</param>
public record WorkspaceImportWarning(string Code, int Count);

public static class WorkspaceImportSections
{
    public const string Characters = "characters";
    public const string ItemCatalog = "itemCatalog";
    public const string WorldBuffTimers = "worldBuffTimers";
    public const string EventCalendar = "eventCalendar";
    public const string ApiCapabilities = "apiCapabilities";

    public const string LootLog = "lootLog";
    public const string DropTargets = "dropTargets";
    public const string GearSets = "gearSets";
    public const string RestockProfiles = "restockProfiles";
    public const string ConsumableGroups = "consumableGroups";
    internal const string ConsumableGroupMembers = "consumableGroupMembers";
    public const string RestockTemplates = "restockTemplates";
    internal const string RestockTemplateItems = "restockTemplateItems";
    public const string MailRoutingRules = "mailRoutingRules";
    public const string DealPreferences = "dealPreferences";
    public const string BuyRules = "buyRules";
    public const string NotificationDelivery = "notificationDelivery";
    public const string GoldGoals = "goldGoals";
    public const string CollectionGoals = "collectionGoals";
    public const string ReputationGoals = "reputationGoals";
    public const string GearUpgradeGoals = "gearUpgradeGoals";
    public const string ProfessionSpecializations = "professionSpecializations";
    public const string TalentPlans = "talentPlans";
    public const string RosterPlans = "rosterPlans";
    public const string AccountGoals = "accountGoals";
    public const string Reminders = "reminders";
    public const string SellPreferences = "sellPreferences";
    public const string PostingRules = "postingRules";
    public const string Watchlist = "watchlist";
    public const string WatchlistGroups = "watchlistGroups";
    public const string WantedItems = "wantedItems";
    public const string GearTargets = "gearTargets";
    public const string PriceSourcePreferences = "priceSourcePreferences";
    public const string PlanningPreferences = "planningPreferences";
    public const string LevelingPreferences = "levelingPreferences";
    public const string AccessibilityPreferences = "accessibilityPreferences";
    public const string WeeklyReflections = "weeklyReflections";
    public const string GoalDeadlineLead = "goalDeadlineLead";
    public const string WeekBlocks = "weekBlocks";
    public const string SectionSourcePreferences = "sectionSourcePreferences";
    public const string CharacterIdentityDecisions = "characterIdentityDecisions";
    public const string CharacterRoles = "characterRoles";
    public const string TrackedWeaponTypes = "trackedWeaponTypes";
    public const string CharacterGoldReserves = "characterGoldReserves";

    /// <summary>Saved production plans, restored as the dated advice they were (ADR 0200).</summary>
    public const string ProductionPlans = "productionPlans";

    /// <summary>The longest list of lines in one saved production plan. Only the export names it, when a plan is too long to import.</summary>
    internal const string ProductionPlanLines = "productionPlanLines";

    /// <summary>Retained currency balance observations, replayed with their observed times (ADR 0200).</summary>
    public const string CurrencyHistory = "currencyHistory";

    /// <summary>Active manual GDKP movements (ADR 0208).</summary>
    public const string GdkpCash = "gdkpCash";

    public const string LootAddonHistory = "lootAddonHistory";
    public const string OwnMailTransfers = "ownMailTransfers";

    public const string CombatLogs = "combatLogs";

    /// <summary>Player-entered place notes (ADR 0209).</summary>
    public const string PlaceNotes = "placeNotes";

    public const string JournalNotes = "journalNotes";

    /// <summary>The optional player-entered holiday bonus week note (ADR 0214).</summary>
    public const string PvpBonusWeekNote = "pvpBonusWeekNote";
    public const string PrepWindows = "prepWindows";

    /// <summary>The player's stated weekly play windows (ADR 0262).</summary>
    public const string PlayWindows = "playWindows";

    public const string FarmSessions = "farmSessions";
    public const string FarmRoutes = "farmRoutes";
    public const string AddonSetupVault = "addonSetupVault";
    public const string OpportunityPlans = "opportunityPlans";
    public const string OpportunityLedgerLinks = "opportunityLedgerLinks";

    internal const string FarmSessionFacts = "farmSessionFacts";

    public const string SoftReserves = "softReserves";
    public const string EncounterPrepNotes = "encounterPrepNotes";

    /// <summary>The workspace's authored reputation turn-in recipes.</summary>
    public const string ReputationTurnIns = "reputationTurnIns";
    public const string GuildPoints = "guildPoints";
}

public static class WorkspaceImportWarnings
{
    public const string ProfessionSpecializationsCharacterUnavailable = "professionSpecializationsCharacterUnavailable";
    public const string FarmSessionRouteUnavailable = "farmSessionRouteUnavailable";
    public const string TalentPlansCharacterUnavailable = "talentPlansCharacterUnavailable";
    public const string RosterPlanCharacterUnavailable = "rosterPlanCharacterUnavailable";

    /// <summary>A gear set list names a character that is not in the file, or that more than one account in the file has.</summary>
    public const string GearSetsCharacterNotFound = "gearSetsCharacterNotFound";

    /// <summary>A restock profile belongs to a character the file does not identify.</summary>
    public const string RestockCharacterNotFound = "restockCharacterNotFound";

    /// <summary>A mail routing rule sends to a character the file does not identify.</summary>
    public const string MailDestinationNotFound = "mailDestinationNotFound";

    /// <summary>A mail routing rule follows a saved production plan; saved plans are not in the file.</summary>
    public const string MailRuleNeedsSavedPlan = "mailRuleNeedsSavedPlan";

    /// <summary>Hand-counted drop attempts or an obtained mark were kept, without the character the file does not identify.</summary>
    public const string DropAttemptCharacterNotFound = "dropAttemptCharacterNotFound";

    /// <summary>A gold, reputation, gear upgrade or account goal is for a character the file does not have.</summary>
    public const string GoalCharacterNotFound = "goalCharacterNotFound";

    public const string PlaceNoteGoalNotFound = "placeNoteGoalNotFound";

    /// <summary>An account goal sits under, or waits on, an account goal that was left out.</summary>
    public const string AccountGoalLinkedToLeftOut = "accountGoalLinkedToLeftOut";

    /// <summary>An account goal measures a gold goal that was left out.</summary>
    public const string AccountGoalGoldGoalLeftOut = "accountGoalGoldGoalLeftOut";

    /// <summary>A reminder is about a character the file does not identify.</summary>
    public const string ReminderCharacterNotFound = "reminderCharacterNotFound";

    /// <summary>A planned week block is for a character the file does not identify.</summary>
    public const string WeekBlockCharacterNotFound = "weekBlockCharacterNotFound";

    public const string WantedItemOwnerUnavailable = "wantedItemOwnerUnavailable";

    public const string GuildPointsCharacterUnavailable = "guildPointsCharacterUnavailable";

    public const string OpportunityLedgerLinkUnavailable = "opportunityLedgerLinkUnavailable";
    public const string OpportunityPlanRestoredStale = "opportunityPlanRestoredStale";
    public const string OpportunityClaimCharacterUnavailable = "opportunityClaimCharacterUnavailable";
    public const string GearTargetCharacterUnavailable = "gearTargetCharacterUnavailable";

    /// <summary>A merge left out a wanted item: the item is not in the workspace's observed catalog and is not being merged with it (ADR 0191).</summary>
    public const string WantedItemNotInCatalog = "wantedItemNotInCatalog";

    /// <summary>A merge left out a restock template: one of its items is not in the workspace's observed catalog and is not being merged with it (ADR 0191).</summary>
    public const string RestockTemplateItemNotInCatalog = "restockTemplateItemNotInCatalog";

    /// <summary>A merge left out a planned week block: the workspace archived its character or linked it into another (ADR 0191).</summary>
    public const string WeekBlockCharacterRetired = "weekBlockCharacterRetired";

    /// <summary>A merge left out role assignments: the workspace archived the character (ADR 0191).</summary>
    public const string CharacterRolesCharacterRetired = "characterRolesCharacterRetired";

    /// <summary>A merge left out a gold reserve: the workspace archived the character (ADR 0191).</summary>
    public const string CharacterGoldReserveCharacterRetired = "characterGoldReserveCharacterRetired";

    /// <summary>A merge left out an identity decision: the workspace already holds it, or it names an entry the workspace linked into another (ADR 0191).</summary>
    public const string IdentityDecisionNotApplicable = "identityDecisionNotApplicable";

    /// <summary>Leveling preferences are for a character the file does not identify.</summary>
    public const string LevelingCharacterNotFound = "levelingCharacterNotFound";

    /// <summary>A pinned section source is for a character the file does not identify.</summary>
    public const string SectionSourceCharacterNotFound = "sectionSourceCharacterNotFound";

    /// <summary>An identity link, dismissed suggestion or archive mark names a character the file does not identify.</summary>
    public const string IdentityDecisionCharacterNotFound = "identityDecisionCharacterNotFound";

    /// <summary>Assigned roles belong to a character the file does not identify.</summary>
    public const string CharacterRolesCharacterNotFound = "characterRolesCharacterNotFound";
    public const string TrackedWeaponTypeCharacterUnavailable = "trackedWeaponTypeCharacterUnavailable";
    public const string CharacterGoldReserveCharacterNotFound = "characterGoldReserveCharacterNotFound";

    /// <summary>A saved production plan names a character the file does not identify, so it is left out whole (ADR 0200).</summary>
    public const string ProductionPlanCharacterNotFound = "productionPlanCharacterNotFound";

    /// <summary>A merge left out a saved production plan: a character it names is archived or linked into another here (ADR 0200).</summary>
    public const string ProductionPlanCharacterRetired = "productionPlanCharacterRetired";

    /// <summary>Currency history is for a character the file does not identify.</summary>
    public const string CombatLogCharacterUnavailable = "combatLogCharacterUnavailable";

    public const string GdkpCashCharacterUnavailable = "gdkpCashCharacterUnavailable";

    public const string CurrencyHistoryCharacterNotFound = "currencyHistoryCharacterNotFound";

    /// <summary>A farm session was skipped because its owner is no longer an active own character.</summary>
    public const string FarmSessionCharacterUnavailable = "farmSessionCharacterUnavailable";

    /// <summary>
    /// A currency history observation would stand as the character's current balances in place of the ones the file
    /// gives, so it is left out: replaying history never changes what a character holds now (ADR 0200).
    /// </summary>
    public const string CurrencyHistoryNewerThanBalances = "currencyHistoryNewerThanBalances";
}

/// <summary>
/// Everything one workspace export file records in a new workspace, decided before anything is appended (ADR 0136).
/// The preview and the import build the same plan from the same file, so the preview shows exactly what is committed.
/// </summary>
/// <param name="WorkspaceId">The new workspace. It follows from the file, so the same file always names the same workspace.</param>
/// <param name="Events">Every event of the import, appended together.</param>
/// <param name="Sections">Counts per section, in file order.</param>
/// <param name="Warnings">Why entries were left out.</param>
/// <param name="UnknownSections">Sections of the file this version does not handle.</param>
public sealed partial record WorkspaceImportPlan(
    WorkspaceId WorkspaceId,
    IReadOnlyList<EventForEventSourceId> Events,
    WorkspaceImportSection[] Sections,
    WorkspaceImportWarning[] Warnings,
    string[] UnknownSections)
{
    const string Invalid = "is not something Forever Atlas would have exported, so nothing was imported.";

    /// <summary>The workspace a file is imported into. Importing the same file again finds this workspace instead of making another.</summary>
    /// <param name="fingerprint">The file's fingerprint.</param>
    public static WorkspaceId WorkspaceFor(string fingerprint) =>
        new(ObservationIdentifier.For("workspace-import", WorkspaceId.NotSet, fingerprint));

    /// <summary>
    /// Plans the import. One invalid entry refuses the whole file; an entry that is valid but cannot be mapped to the
    /// new workspace is left out and counted in a warning.
    /// </summary>
    /// <param name="document">The file as read.</param>
    /// <param name="name">Name of the new workspace.</param>
    /// <param name="refusal">Why the file was refused, when it was.</param>
    /// <param name="providers">The price sources this installation can rank. A file with a price source section is refused without them.</param>
    /// <returns>The plan, or null when the file was refused.</returns>
    public static WorkspaceImportPlan? Build(WorkspaceImportDocument document, WorkspaceName name, out string? refusal, MarketProviderRegistry? providers = null) =>
        BuildForDestination(document, new WorkspaceImportDestination(name), out refusal, providers);

    internal static WorkspaceImportPlan? BuildForDestination(WorkspaceImportDocument document, WorkspaceImportDestination destination, out string? refusal,
        MarketProviderRegistry? providers)
    {
        var builder = new Builder(WorkspaceFor(document.Fingerprint), document.Export, providers,
            indexedGdkpCashIds: destination.Existing?.GdkpCashIds, farmSessionKeys: destination.FarmSessions, translators: document.Translators);
        refusal = builder.Plan(destination.Name);
        return refusal is null
            ? new WorkspaceImportPlan(builder.Workspace, builder.Events, [.. builder.Sections], [.. builder.Warnings.Select(pair => new WorkspaceImportWarning(pair.Key, pair.Value))], document.UnknownSections)
            : null;
    }

    /// <summary>
    /// Whether importing the file into a new workspace would record more events than one import holds
    /// (<see cref="WorkspaceImportLimits.MaxEvents"/>). The export asks before it hands a file out (ADR 0200): the
    /// count is the builder's own, so the export and the import cannot disagree about it.
    /// </summary>
    /// <param name="document">The file as read.</param>
    /// <param name="providers">The price sources this installation can rank.</param>
    /// <returns>True when the import would refuse the file for its event count.</returns>
    internal static bool ExceedsEventBudget(WorkspaceImportDocument document, MarketProviderRegistry? providers)
    {
        var builder = new Builder(WorkspaceFor(document.Fingerprint), document.Export, providers, translators: document.Translators);
        // The builder checks the budget after each section, so it only ever stops above the cap for that reason.
        builder.Plan(WorkspaceImportReading.PreviewName);
        return builder.Events.Count > WorkspaceImportLimits.MaxEvents;
    }

    /// <summary>
    /// Plans what a file adds to a workspace that already exists (ADR 0161). The file's sections have been reduced to the
    /// entries to record; <paramref name="seed"/> carries what the workspace already holds, so entries are placed among it.
    /// No workspace is created, and the plan's <see cref="WorkspaceId"/> is the existing workspace.
    /// </summary>
    /// <param name="export">The entries to record, as file sections.</param>
    /// <param name="seed">What the existing workspace holds.</param>
    /// <param name="refusal">Why the entries were refused, when they were.</param>
    /// <param name="providers">The price sources this installation can rank.</param>
    /// <returns>The plan, or null when the entries were refused.</returns>
    internal static WorkspaceImportPlan? BuildInto(WorkspaceExport export, WorkspaceMergeSeed seed, out string? refusal, MarketProviderRegistry? providers = null, IWorkspaceBackupSection[]? translators = null)
    {
        var builder = new Builder(seed.Workspace, export, providers, seed, seed.GdkpCashIds, farmSessionKeys: seed.FarmSessions, translators: translators);
        refusal = builder.Plan(WorkspaceImportReading.PreviewName);
        return refusal is null
            ? new WorkspaceImportPlan(builder.Workspace, builder.Events, [.. builder.Sections], [.. builder.Warnings.Select(pair => new WorkspaceImportWarning(pair.Key, pair.Value))], [])
            : null;
    }

    sealed partial class Builder(WorkspaceId workspace, WorkspaceExport export, MarketProviderRegistry? providers, WorkspaceMergeSeed? seed = null,
        Guid[]? indexedGdkpCashIds = null, FarmSessionBackupKeys? farmSessionKeys = null, IWorkspaceBackupSection[]? translators = null)
    {
        readonly MarketProviderRegistry? _providers = providers;
        readonly Dictionary<Guid, CharacterId> _characters = [];
        readonly Dictionary<string, HashSet<CharacterId>> _charactersByKey = new(StringComparer.Ordinal);
        readonly Dictionary<Guid, WorkspaceItemInfoEntry> _itemInfo = [];
        readonly HashSet<Guid> _lootWindows = [];
        SpecSnapshotIndexEntry[]? _specSnapshots;
        readonly HashSet<Guid> _indexedGdkpCash = [.. indexedGdkpCashIds ?? []];
        readonly HashSet<CharacterId> _present = [];
        // Links the player confirmed in the existing workspace (ADR 0160). A new workspace has none yet.
        readonly Func<CharacterId, CharacterId> _route = IdentityRoutes.Resolver(seed?.IdentityRoutes);
        readonly Dictionary<Guid, CharacterId?> _keyedByOldId = [];
        readonly HashSet<CharacterId> _identified = [];
        // Old ids of characters the existing workspace linked into another (ADR 0160). An entry for one lands on the
        // kept character; what must not move there is left out (ADR 0191). A new workspace has none.
        readonly HashSet<Guid> _linkedAway = [];
        int _items;
        int _timers;
        int _loot;
        WorkspaceClientObservations _observations = seed?.ClientObservations ?? WorkspaceClientObservations.Empty;
        int _calendar;
        int _capabilities;

        public WorkspaceId Workspace => workspace;
        public List<EventForEventSourceId> Events { get; } = [];
        public List<WorkspaceImportSection> Sections { get; } = [];
        public SortedDictionary<string, int> Warnings { get; } = new(StringComparer.Ordinal);

        public string? Plan(WorkspaceName name)
        {
            if (seed is null) Events.Add(new(workspace, new WorkspaceCreated(name, false)));
            else Seed(seed);
            // A merge resolves the identity decisions it takes first, so nothing is entered for a character the same
            // merge archives or links away (ADR 0191). A new workspace restores each character's entries as they were.
            Func<string?>[] first = seed is null ? [] : [AddIdentityDecisions];
            Func<string?>[] late = seed is null ? [AddIdentityDecisions] : [];
            Func<string?>[] sections =
            [
                AddAccounts, AddIdentities, .. first, AddDropTargets, AddGearSets, AddRestockProfiles, AddRestockTemplates, AddConsumableGroups, AddMailRoutingRules,
                AddDealPreferences, AddBuyRules, AddNotificationDelivery, AddGoldGoals, AddCollectionGoals, AddReputationGoals, AddGearUpgradeGoals, AddTalentPlans, AddRosterPlans, AddProfessionSpecializations,
                AddAccountGoals, AddReminders, AddSellPreferences, AddWatchlistGroups, AddWatchlist, AddPriceSourcePreferences, AddPlanningPreferences,
                AddLevelingPreferences, AddFeatureSections, AddAccessibilityPreferences, AddGoalDeadlineLead, AddWeekBlocks, AddSectionSourcePreferences,
                AddCharacterRoles, AddTrackedWeaponTypes, AddCharacterGoldReserves, AddProductionPlans, AddCurrencyHistory, AddGdkpCash, AddOwnMailTransfers, AddLootAddonHistory, .. late, AddWantedItems, AddGearTargets, AddPlaceNotes, AddPvpBonusWeekNote,
                AddCombatLogs, AddPrepWindows, AddAddonSetupVault, AddFarmRoutes, AddFarmSessions, AddJournalNotes, AddEncounterPrepNotes, AddReputationTurnIns, AddSoftReserves, AddGuildPoints, AddPlayWindows, AddOpportunityPlans, AddOpportunityLedgerLinks
            ];
            return sections.Select(add => add() ?? TooManyEvents()).FirstOrDefault(refusal => refusal is not null);
        }

        // Merging into an existing workspace starts from what it holds: its characters, and what its imports already indexed.
        void Seed(WorkspaceMergeSeed merge)
        {
            foreach (var (identity, id) in merge.Characters)
            {
                // A linked alias is the character it was linked to (ADR 0160): nothing is placed on the retired one.
                var kept = _route(id);
                _present.Add(kept);
                if (!_charactersByKey.TryGetValue(identity.Key, out var sameKey)) _charactersByKey[identity.Key] = sameKey = [];
                sameKey.Add(kept);
            }

            // What the workspace already decided (ADR 0160, ADR 0191): nothing is linked across these links, and
            // nothing that needs an active character is placed on an archived one.
            foreach (var route in merge.IdentityRoutes ?? [])
            {
                _linkedAliases.Add(new CharacterId(route.AliasCharacterId));
                _linkedKept.Add(new CharacterId(route.KeptCharacterId));
            }

            foreach (var id in merge.ArchivedCharacters ?? []) _archived.Add(new CharacterId(id));
            foreach (var entry in merge.ItemInfo) _itemInfo[entry.Id] = entry;
            _lootWindows.UnionWith(merge.LootWindowIds);
            _specSnapshots = merge.SpecSnapshots;
            _skippedGoldGoals.UnionWith(merge.WithheldGoldGoals);
        }

        // An existing workspace keeps the id it gave a character; a new one derives the id as the account importer
        // does. Either way a linked alias stands for the character it was linked to (ADR 0160), also when the
        // workspace still lists the alias, so nothing that depends on the character is placed on a retired one.
        CharacterId CharacterFor(AccountAlias alias, SourceCharacterKey key) => _route(Unrouted(alias, key));

        CharacterId Unrouted(AccountAlias alias, SourceCharacterKey key) =>
            seed is not null && seed.Characters.TryGetValue((alias.Value, key.Value), out var live) ? live : CharacterId.For(workspace, alias, key);

        // Whether the character an entry of the file lands on is off the roster of the existing workspace: the
        // workspace archived it, or this merge archives it or links it away. A character the workspace linked away
        // before is never landed on; IsLinkedAway tells that of the entry's old id. Never so for a new workspace.
        bool IsRetiredHere(CharacterId character) => seed is not null && (_archived.Contains(character) || _linkedAliases.Contains(character));

        bool IsLinkedAway(Guid? oldId) => oldId is { } old && _linkedAway.Contains(old);

        // The part of a derived id that names the file's entry. A merge adds the file's fingerprint, so that an entry
        // merged again from a later export never lands on the stream of one the player has since closed or removed.
        string Old(Guid id) => seed is null ? id.ToString("N") : seed.Salt + id.ToString("N");

        // The import is one append; the sections that can grow check this as they go, every section when it is done.
        string? TooManyEvents() => Events.Count > WorkspaceImportLimits.MaxEvents
            ? $"The file would record more than {WorkspaceImportLimits.MaxEvents} events, which is more than one import can hold. Nothing was imported."
            : null;

        // Observed facts go through the account importer unchanged: what it would refuse, the workspace import refuses.
        string? AddAccounts()
        {
            var accounts = export.AccountExports;
            if (accounts is null || accounts.Length > WorkspaceImportLimits.MaxAccountExports) return $"The account snapshots section {Invalid}";
            var validator = new ImportAccountExportValidator(workspaceSnapshot: true);
            var batches = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 0; index < accounts.Length; index++)
            {
                var command = new ImportAccountExport(workspace, accounts[index]);
                if (!Importable(validator, command) || !batches.Add(command.Export.BatchId)) return $"Account snapshot {index + 1} {Invalid}";
                AddAccount(command);
                if (TooManyEvents() is { } tooMany) return tooMany;
            }

            if (_present.Count > WorkspaceImportLimits.MaxCharacters) return $"The account snapshots section {Invalid}";
            Sections.Add(new(WorkspaceImportSections.Characters, _present.Count, 0));
            if (_items > 0) Sections.Add(new(WorkspaceImportSections.ItemCatalog, _items, 0));
            if (_timers > 0) Sections.Add(new(WorkspaceImportSections.WorldBuffTimers, _timers, 0));
            if (_loot > 0) Sections.Add(new(WorkspaceImportSections.LootLog, _loot, 0));
            AddClientObservationSections();
            return null;
        }

        void AddClientObservationSections()
        {
            if (_calendar > 0) Sections.Add(new(WorkspaceImportSections.EventCalendar, seed is null ? _observations.Calendar.Length : _calendar, 0));
            if (_capabilities > 0) Sections.Add(new(WorkspaceImportSections.ApiCapabilities, seed is null ? _observations.Capabilities.Length : _capabilities, 0));
        }

        static bool Importable(ImportAccountExportValidator validator, ImportAccountExport command) =>
            command.Export is not null && validator.Validate(command).IsValid && command.Export.AccountAlias.Value is not null &&
            command.Export.Characters.All(character => character.SourceCharacterKey.Value is not null);

        void AddAccount(ImportAccountExport command)
        {
            // The decision the importer would read from the workspace: what earlier snapshots in this file already indexed.
            // A merge also hands it the confirmed links, so observations of a linked alias are recorded on the kept character.
            var decision = new ImportAccountExport.ImportWorkspaceDecision(true, [.. _itemInfo.Values], [.. _lootWindows],
                seed?.IdentityRoutes, _observations, seed is not null, _specSnapshots);
            foreach (var @event in command.Translate(decision))
            {
                Events.Add(@event);
                Index(@event.Event);
            }

            _timers += command.Export.WorldBuffTimers?.Events.Count() ?? 0;
            foreach (var key in command.Export.Characters.Select(character => character.SourceCharacterKey))
            {
                var direct = CharacterId.For(workspace, command.Export.AccountAlias, key);
                var id = _route(direct);
                if (direct != id && Guid.TryParseExact(key.Value, "N", out var linkedAway)) _linkedAway.Add(linkedAway);
                _present.Add(id);
                if (!_charactersByKey.TryGetValue(key.Value, out var sameKey)) _charactersByKey[key.Value] = sameKey = [];
                sameKey.Add(id);
                // A character first seen without a source key is exported under its old workspace identity. When two
                // accounts in the file carry that key the old identity stands for neither.
                if (Guid.TryParseExact(key.Value, "N", out var oldId) && !_keyedByOldId.TryAdd(oldId, id) && _keyedByOldId[oldId] != id)
                    _keyedByOldId[oldId] = null;
            }
        }

        void Index(object recorded)
        {
            switch (recorded)
            {
                case WorkspaceImportIndexed indexed:
                    _specSnapshots = SpecSnapshotChanges.Apply(_specSnapshots, indexed.SpecSnapshots);
                    break;
                case WorkspaceItemInfoIndexed indexed:
                    foreach (var entry in indexed.Items) _itemInfo[entry.Id] = entry;
                    break;
                case LootWindowObserved:
                    _loot++;
                    break;
                case WorkspaceLootWindowsIndexed windows:
                    _lootWindows.UnionWith(windows.Ids);
                    break;
                case EventCalendarObserved calendar:
                    _observations = _observations.Apply(calendar);
                    _calendar += calendar.Rows.Length;
                    break;
                case ApiCapabilitiesObserved capabilities:
                    _observations = _observations.Apply(capabilities);
                    _capabilities += capabilities.Rows.Length;
                    break;
                case ItemInfoObserved:
                    _items++;
                    break;
            }
        }

        // Ids in the other sections are the old workspace's. Only characters that are in this file get a new id, and
        // the file must say one thing: an old id that stands for two characters, or two old ids for one, refuses it.
        string? AddIdentities()
        {
            var named = new HashSet<Guid>();
            foreach (var identity in export.CharacterIdentities ?? [])
            {
                if (identity is not { AccountAlias.Value: not null, CharacterKey.Value: not null } || identity.CharacterId == Guid.Empty ||
                    !named.Add(identity.CharacterId))
                    return $"The character identities section {Invalid}";
                var id = CharacterFor(identity.AccountAlias, identity.CharacterKey);
                // An entry the existing workspace linked into another shares the kept character with that character's
                // own row, and with other entries linked into it. The link explains it, so the file still says one thing.
                var linkedAway = Unrouted(identity.AccountAlias, identity.CharacterKey) != id;
                if (linkedAway) _linkedAway.Add(identity.CharacterId);
                if (!_present.Contains(id)) continue;
                var keyedAsAnother = _keyedByOldId.TryGetValue(identity.CharacterId, out var keyed) && keyed != id;
                if (keyedAsAnother || (!linkedAway && !_identified.Add(id))) return $"The character identities section {Invalid}";
                _characters[identity.CharacterId] = id;
            }

            return null;
        }

        // Without an identity row, the old id a character was exported under still names it, unless a row gave that
        // character to another old id.
        CharacterId? Character(Guid? oldId)
        {
            if (oldId is not { } old) return null;
            if (_characters.TryGetValue(old, out var mapped)) return mapped;
            return _keyedByOldId.GetValueOrDefault(old) is { } keyed && !_identified.Contains(keyed) ? keyed : null;
        }

        // The character an entry of the B-388 sections is for. A merge only takes the file's own word for it, an
        // identity row, so the preview and the builder agree on which character of the workspace that is (ADR 0191).
        CharacterId? Entered(Guid? oldId) => seed is null || (oldId is { } old && _characters.ContainsKey(old)) ? Character(oldId) : null;

        string? AddFeatureSections()
        {
            foreach (var section in translators ?? [])
            {
                if (export.FeatureSections.FirstOrDefault(pair => string.Equals(pair.Key, section.Name, StringComparison.OrdinalIgnoreCase)).Value is not { ValueKind: not System.Text.Json.JsonValueKind.Undefined } value) continue;
                try
                {
                    var plan = section.Restore(value, workspace, id => Entered(id) is { } owner && !IsRetiredHere(owner) && (seed is null || !IsLinkedAway(id)) ? owner : null);
                    Events.AddRange(plan.Events);
                    Sections.Add(new(section.Name, plan.Events.Count, plan.Skipped));
                    if (plan.Skipped > 0) Warnings[plan.MissingReferenceCode] = plan.Skipped;
                }
                catch (System.Text.Json.JsonException) { return $"The {section.Name} section {Invalid}"; }
            }
            return null;
        }

        string? AddDropTargets()
        {
            if (export.DropTargets is not { } targets) return null;
            if (targets.Length > WorkspaceImportLimits.MaxDropTargets) return $"The drop targets section {Invalid}";
            var seen = new HashSet<Guid>();
            var validator = new DefineDropTargetValidator();
            foreach (var target in targets)
            {
                if (target is not { Name: not null, ManualAttempts: not null } || target.Id == Guid.Empty || !seen.Add(target.Id))
                    return $"A drop target {Invalid}";
                var define = new DefineDropTarget(workspace, target.ItemId, target.Name, target.Basis, target.InstanceName,
                    target.RouteId is null ? null : new FarmRouteId(target.RouteId), target.Area, target.EstimatedChance, target.CountFrom);
                if (!validator.Validate(define).IsValid) return $"The drop target \"{Shown(target.Name)}\" {Invalid}";
                DropTargetId id = ObservationIdentifier.For("imported-drop-target", workspace, Old(target.Id));
                Events.AddRange(define.Handle(id).Item2.Select(@event => At(@event, target.DefinedAt)));
                if (PlanManualAttempts(id, target.ManualAttempts) is not { } attempts) return $"The drop target \"{Shown(target.Name)}\" {Invalid}";
                Events.AddRange(attempts);
                if (TooManyEvents() is { } tooMany) return tooMany;

                if (target.ManuallyObtainedAt is { } obtainedAt)
                    Events.Add(new(id, new DropTargetMarkedObtained(KnownOrNobody(target.ManuallyObtainedBy), obtainedAt)) { Occurred = obtainedAt });
                else if (target.ManuallyObtainedBy is not null)
                    return $"The drop target \"{Shown(target.Name)}\" {Invalid}";
            }

            if (targets.Length > 0) Sections.Add(new(WorkspaceImportSections.DropTargets, targets.Length, 0));
            return null;
        }

        // Null when the rows are not ones the screen could have produced. The read model keeps one row per character and
        // UTC day, so that is what is recorded: rows are summed per character as mapped here (unidentified characters
        // count together, as nobody's) and day, and each character's running total must stay within what
        // RecordDropAttempts allows after every day. A correction can therefore not borrow from another character.
        EventForEventSourceId[]? PlanManualAttempts(DropTargetId id, DropTargetManualAttemptsExport[] rows)
        {
            const int most = int.MaxValue / 2;
            if (rows.Length > WorkspaceImportLimits.MaxAttemptRowsPerDropTarget ||
                rows.Any(row => row is null || row.Count == 0 || row.Count is < -most or > most))
                return null;

            // At most 5000 rows of at most 2^30 each: the sums cannot leave a long.
            var days = rows.Select(row => (Character: KnownOrNobody(row.CharacterId), row.At, row.Count))
                .GroupBy(row => (row.Character, Day: row.At.UtcDateTime.Date))
                .Select(day => (day.Key.Character, At: day.Max(row => row.At), Count: day.Sum(row => (long)row.Count)))
                .OrderBy(day => day.At).ToArray();
            var totals = new Dictionary<Guid, long>();
            foreach (var (character, _, count) in days)
            {
                var by = character?.Value ?? Guid.Empty;
                var total = totals[by] = totals.GetValueOrDefault(by) + count;
                if (count is < -most or > most || total is < 0 or > most) return null;
            }

            return [.. days.Where(day => day.Count != 0).Select(day =>
                new EventForEventSourceId(id, new DropAttemptsRecorded(day.Character, (int)day.Count)) { Occurred = day.At })];
        }

        // The count and the mark are the player's own and are kept; only who they were for is lost.
        CharacterId? KnownOrNobody(Guid? oldId)
        {
            var mapped = Character(oldId);
            if (oldId is not null && mapped is null) Warn(WorkspaceImportWarnings.DropAttemptCharacterNotFound);
            return mapped;
        }

        string? AddGearSets()
        {
            if (export.GearSets is not { } rows) return null;
            int restored = 0, skipped = 0;
            foreach (var row in rows)
            {
                if (row is not { CharacterKey.Value: not null, Sets: { Length: > 0 and <= GearSetFile.MaxSets } } || !row.Sets.All(ValidGearSet))
                    return $"The gear sets section {Invalid}";
                if (!_charactersByKey.TryGetValue(row.CharacterKey.Value, out var owners) || owners.Count != 1)
                {
                    skipped += row.Sets.Length;
                    Warn(WorkspaceImportWarnings.GearSetsCharacterNotFound);
                    continue;
                }

                // One observation per addon, as the gear set import records them; a later one replaces that addon's sets.
                foreach (var source in row.Sets.GroupBy(set => set.Source).OrderBy(group => group.Key))
                {
                    Events.Add(new(owners.Single(), new GearSetsObserved(workspace, source.Key, source.Max(set => set.ObservedAt),
                        [.. source.Select(set => new ObservedGearSet(set.Name, set.Slots))])) { Occurred = source.Max(set => set.ImportedAt) });
                }

                restored += row.Sets.Length;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.GearSets, restored, skipped));
            return null;
        }

        static bool ValidGearSet(GearSet? set) => set is { Name.Length: > 0 and <= GearSetFile.MaxNameLength, Slots.Length: > 0 and <= GearSetFile.HighestSlot + 1 } &&
            Enum.IsDefined(set.Source) && !set.Name.Any(char.IsControl) &&
            set.Slots.All(slot => slot is { Slot: >= 0 and <= GearSetFile.HighestSlot, ItemId: null or > 0 }) &&
            set.Slots.Select(slot => slot.Slot).Distinct().Count() == set.Slots.Length;

        string? AddRestockProfiles()
        {
            if (export.RestockProfiles is not { } profiles) return null;
            int restored = 0, skipped = 0;
            var validator = new SaveRestockProfileValidator();
            var seen = new HashSet<Guid>();
            var owners = new HashSet<CharacterId>();
            foreach (var profile in profiles)
            {
                if (profile is not { Items: not null } || profile.Items.Any(item => item is null) || !seen.Add(profile.CharacterId))
                    return $"The restock profiles section {Invalid}";
                var items = profile.Items.Select(item => new RestockTargetInput(item.ItemId, item.ItemName, item.TargetQuantity, item.Note)).ToArray();
                // The rows are checked even when the character is unknown, so a bad file is refused, not half read.
                var owner = Character(profile.CharacterId);
                if (!validator.Validate(new SaveRestockProfile(workspace, [owner ?? CharacterId.New()], items)).IsValid)
                    return $"The restock profiles section {Invalid}";
                if (owner is null)
                {
                    skipped++;
                    Warn(WorkspaceImportWarnings.RestockCharacterNotFound);
                    continue;
                }

                // A character has one profile; two profiles for one character would leave whichever came last.
                if (!owners.Add(owner)) return $"The restock profiles section {Invalid}";
                Events.Add(new(RestockProfileId.For(workspace, owner), new RestockProfileSaved(workspace, owner, [.. items.Select(item => item.ToTarget())])) { Occurred = profile.SavedAt });
                restored++;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.RestockProfiles, restored, skipped));
            return null;
        }

        string? AddMailRoutingRules()
        {
            if (export.MailRoutingRules is not { } rules) return null;
            if (rules.Length > MailRoutingLimits.MaxRulesPerWorkspace) return $"The mail routing rules section {Invalid}";
            int restored = 0, skipped = 0;
            var validator = new DefineMailRoutingRuleValidator();
            var seen = new HashSet<Guid>();
            foreach (var rule in rules)
            {
                if (rule is null || rule.Id == Guid.Empty || !seen.Add(rule.Id)) return $"A mail routing rule {Invalid}";
                var destination = Character(rule.DestinationId);
                var define = new DefineMailRoutingRule(workspace, rule.Name, rule.Match, rule.ItemIds,
                    rule.PlanId is { } planId ? new Workshop.Production.PlanId(planId) : null, destination ?? CharacterId.New(), rule.KeepOnSource, rule.Priority);
                if (rule.DestinationId == Guid.Empty || !validator.Validate(define).IsValid)
                    return $"The mail routing rule \"{Shown(rule.Name)}\" {Invalid}";
                if (rule.Match == MailRoutingMatch.SavedPlanInputs || destination is null)
                {
                    skipped++;
                    Warn(rule.Match == MailRoutingMatch.SavedPlanInputs
                        ? WorkspaceImportWarnings.MailRuleNeedsSavedPlan : WorkspaceImportWarnings.MailDestinationNotFound);
                    continue;
                }

                MailRoutingRuleId id = ObservationIdentifier.For("imported-mail-routing-rule", workspace, Old(rule.Id));
                Events.AddRange(define.Handle(new(MailRoutingLimits.MaxRulesPerWorkspace - restored), id).Item2.Select(@event => At(@event, rule.DefinedAt)));
                restored++;
            }

            if (restored + skipped > 0) Sections.Add(new(WorkspaceImportSections.MailRoutingRules, restored, skipped));
            return null;
        }

        string? AddBuyRules()
        {
            if (export.BuyRules is not { Length: > 0 } rules) return null;
            if (rules.Length > BuyRule.MaximumRules || rules.Any(rule => rule is not { IsValid: true }) ||
                rules.Select(rule => rule.Scope).Distinct().Count() != rules.Length)
                return "The file has invalid or duplicate deal watch buy rules.";

            var id = DealPreferencesId.For(workspace);
            Events.AddRange(rules.Select(rule => new EventForEventSourceId(id, new AuctionBuyRuleSet(rule))));
            Sections.Add(new(WorkspaceImportSections.BuyRules, rules.Length, 0));
            return null;
        }

        string? AddDealPreferences()
        {
            if (export.DealPreferences is not { } preferences) return null;
            if (preferences is not { Thresholds: { Kinds: not null } thresholds, ExcludedItemIds: { Length: <= Market.Deals.Preferences.DealPreferences.MaximumExcludedItems } excluded } ||
                excluded.Any(itemId => itemId <= 0) || excluded.Distinct().Count() != excluded.Length)
                return $"The deal preferences section {Invalid}";
            var set = new SetDealThresholds(workspace, thresholds.BelowTypicalPercent, thresholds.MaxScanAgeHours, thresholds.ShowStale,
                thresholds.MinimumHistorySamples, thresholds.MinimumConfidence, thresholds.MinimumProfitCopper, thresholds.Kinds);
            if (!new SetDealThresholdsValidator().Validate(set).IsValid) return $"The deal preferences section {Invalid}";
            var id = DealPreferencesId.For(workspace);
            // A merge that only adds excluded items leaves the workspace's thresholds as they are.
            if (seed is not { KeepDealThresholds: true }) Events.Add(set.Handle(id));
            Events.AddRange(excluded.Select(itemId => new SetDealItemExclusion(workspace, itemId, true).Handle(id)));
            Sections.Add(new(WorkspaceImportSections.DealPreferences, 1 + excluded.Length, 0));
            return null;
        }

        string? AddNotificationDelivery()
        {
            if (export.NotificationDelivery is not { } delivery) return null;
            var set = new SetNotificationDeliveryPreferences(workspace, delivery.QuietEnabled, delivery.StartMinute, delivery.EndMinute,
                delivery.DaysMask, delivery.GroupingEnabled);
            if (!new SetNotificationDeliveryPreferencesValidator().Validate(set).IsValid) return $"The notification delivery section {Invalid}";
            Events.Add(new(workspace, new NotificationDeliveryPreferencesSet(set.QuietEnabled, set.StartMinute, set.EndMinute, set.DaysMask, set.GroupingEnabled)));
            Sections.Add(new(WorkspaceImportSections.NotificationDelivery, 1, 0));
            return null;
        }

        void Warn(string code) => Warnings[code] = Warnings.GetValueOrDefault(code) + 1;

        // Entered text keeps the time it was entered, as the read models show it.
        static EventForEventSourceId At(EventForEventSourceId @event, DateTimeOffset occurred) =>
            new(@event.EventSourceId, @event.Event) { Occurred = occurred };

        // Refusals quote the file; keep the quote short and on one line.
        static string Shown(string? text) =>
            string.Concat((text ?? string.Empty).Where(character => !char.IsControl(character)).Take(60));
    }
}
