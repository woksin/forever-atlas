using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Characters.WeaponSkills.Observing;
using ForeverAtlas.Progression.Gear.ItemSets.Observing;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Agenda.Repeatables.Observing;
using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Characters.Preparation;
using ForeverAtlas.Progression.Quests.RewardChoices;
using ForeverAtlas.Farming.Gathering.Observing;
using ForeverAtlas.Progression.Quests.ItemNeeds;
using ForeverAtlas.Workshop.Enchanting.Yields;
using ForeverAtlas.Characters.Pets.Roster;
using ForeverAtlas.Progression.Sightings.Observing;
using ForeverAtlas.Progression.Instances.Recaps;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Selling.PostingRules;
using System.Text.Json;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Agenda.GuildPoints.Listing;
using ForeverAtlas.Agenda.PlayWindows;
using ForeverAtlas.Agenda.SoftReserves.Listing;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Characters.Identity.Dismissing;
using ForeverAtlas.Characters.Roster.Currencies.History;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.RosterPlan;
using ForeverAtlas.Characters.Talents;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Progression.Quests.Watching;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Professions.Matrix.SkillLines;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Today.Planning;

namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>
/// How much one workspace export file may hold (ADR 0136). Every array section has a cap, and the caps are checked on
/// the parsed JSON before any section is turned into objects, so an oversized section is never materialized.
/// </summary>
public static class WorkspaceImportLimits
{
    internal const int MaxSections = 128;

    /// <summary>Account snapshots and catalog, timer, loot log and client observation pages together.</summary>
    public const int MaxAccountExports = 1024;

    /// <summary>Characters in one account snapshot, as the account importer allows.</summary>
    public const int MaxCharactersPerAccountExport = 200;

    /// <summary>Characters in the whole file, which also bounds every section that has one entry per character.</summary>
    public const int MaxCharacters = 5000;

    /// <summary>Four sections per character can have a pinned source (ADR 0151).</summary>
    public const int MaxSectionSourcePreferences = MaxCharacters * 4;

    public const int MaxDropTargets = 500;

    /// <summary>Hand-count rows of one drop target; the export writes one per character and day.</summary>
    public const int MaxAttemptRowsPerDropTarget = 5000;

    public const int MaxRestockItemsPerProfile = 100;

    /// <summary>Deal kinds a thresholds entry may name.</summary>
    public const int MaxDealKinds = 32;

    /// <summary>Open collection targets, as the command allows.</summary>
    public const int MaxCollectionGoals = 200;

    /// <summary>Open reputation goals in the file: one per character and faction, so bounded by the characters.</summary>
    public const int MaxReputationGoals = 10_000;

    /// <summary>Open gear upgrade goals in the file: at most one per character and slot (19 slots).</summary>
    public const int MaxGearUpgradeGoals = 20_000;

    /// <summary>Open reminders in the file. The command has no cap, so this one is the import's own.</summary>
    public const int MaxReminders = 5000;

    /// <summary>Planned week blocks in the file. The command has no cap, so this one is the import's own.</summary>
    public const int MaxWeekBlocks = 5000;

    /// <summary>Items kept from selling. The command has no cap, so this one is the import's own.</summary>
    public const int MaxSellKeepItems = 5000;

    /// <summary>Watched items across all market scopes. The command has no cap, so this one is the import's own.</summary>
    public const int MaxWatchlistEntries = 5000;

    /// <summary>Ranked price sources; the registry holds far fewer providers than this.</summary>
    public const int MaxPriceSources = 32;

    /// <summary>Longest market key a watchlist entry may name (region, ruleset and auction house).</summary>
    public const int MaxMarketKeyLength = 200;

    /// <summary>Events one import may append. The import is one append, so this bounds it.</summary>
    public const int MaxEvents = 100_000;

    /// <summary>Most saved production plans in one file (ADR 0200). A workspace has no cap of its own; archived plans are not exported.</summary>
    public const int MaxProductionPlans = 1000;

    /// <summary>Active GDKP entries one file can restore (ADR 0208).</summary>
    public const int MaxGdkpCash = 5000;

    /// <summary>Completed own mail transfers one backup can restore.</summary>
    public const int MaxLootAddonCharacters = MaxCharacters;
    public const int MaxOwnMailTransfers = 5000;

    /// <summary>Most lines of one kind in a saved production plan: craft steps, transfers, purchases, notes, reagents or step inputs.</summary>
    public const int MaxProductionPlanLines = 5000;

    /// <summary>Own-character sessions in one backup.</summary>
    public const int MaxFarmSessions = 1000;

    /// <summary>Journal facts after the start, including repeated recordings and valuation decisions.</summary>
    public const int MaxFarmSessionFacts = 2000;

    const string Any = "*";

    // Parents come before their children, so a child is only walked under a parent that passed its own cap.
    static readonly (string[] Path, int Cap)[] _caps =
    [
        (["accountExports"], MaxAccountExports),
        (["accountExports", Any, "characters"], MaxCharactersPerAccountExport),
        .. AccountSnapshotCaps(),
        (["characterIdentities"], MaxCharacters),
        (["dropTargets"], MaxDropTargets),
        (["dropTargets", Any, "manualAttempts"], MaxAttemptRowsPerDropTarget),
        (["gearSets"], MaxCharacters),
        (["gearSets", Any, "sets"], GearSetFile.MaxSets),
        (["gearSets", Any, "sets", Any, "slots"], GearSetFile.HighestSlot + 1),
        (["restockProfiles"], MaxCharacters),
        (["restockProfiles", Any, "items"], MaxRestockItemsPerProfile),
        (["consumableGroups"], ConsumableGroup.MaximumGroups),
        (["consumableGroups", Any, "itemIds"], ConsumableGroup.MaximumMembers),
        (["restockTemplates"], RestockTemplateBook.MaximumTemplates),
        (["restockTemplates", Any, "items"], RestockTemplateBook.MaximumItemsPerTemplate),
        (["mailRoutingRules"], MailRoutingLimits.MaxRulesPerWorkspace),
        (["mailRoutingRules", Any, "itemIds"], MailRoutingLimits.MaxItemsPerRule),
        (["goldGoals"], GoldGoalBook.MaximumGoals),
        (["collectionGoals"], MaxCollectionGoals),
        (["reputationGoals"], MaxReputationGoals),
        (["gearUpgradeGoals"], MaxGearUpgradeGoals),
        (["rosterPlans"], MaxCharacters),
        (["rosterPlans", Any, "plan", "professions"], RosterPlan.MaximumSkillsPerGroup),
        (["rosterPlans", Any, "plan", "secondarySkills"], RosterPlan.MaximumSkillsPerGroup),
        (["rosterPlans", Any, "plan", "roles"], CharacterRolesSet.MaximumRoles),
        (["talentPlans"], MaxCharacters),
        (["professionSpecializations"], MaxCharacters),
        (["professionSpecializations", Any, "entries"], CharacterSpecializations.MaximumEntries),
        (["talentPlans", Any, "builds"], CharacterTalentPlans.MaximumBuilds),
        (["talentPlans", Any, "builds", Any, "talents"], PlannedTalent.MaximumEntries),
        (["accountGoals"], GoalTree.MaximumGoals),
        (["accountGoals", Any, "owners"], GoalTree.MaximumOwners),
        (["accountGoals", Any, "dependsOn"], GoalTree.MaximumDependencies),
        (["reminders"], MaxReminders),
        (["weekBlocks"], MaxWeekBlocks),
        (["sellPreferences", "keepItemIds"], MaxSellKeepItems),
        (["sellPreferences", "postingRules"], PostingRule.MaximumRules),
        (["watchlist"], MaxWatchlistEntries),
        (["watchlist", Any, "organization", "groupIds"], WatchlistOrganization.MaximumGroupsPerItem),
        (["watchlist", Any, "organization", "tags"], WatchlistOrganization.MaximumTagsPerItem),
        (["watchlistGroups"], WatchlistGroups.MaximumGroups),
        (["wantedItems"], WantedList.MaximumItems),
        (["softReserves"], SoftReserveBook.MaximumEntries),
        (["encounterPrepNotes"], EncounterPrepBook.MaximumEntries),
        (["reputationTurnIns"], TurnInRecipeBook.MaximumEntries),
        (["guildPoints"], GuildPointsBook.MaximumEntries),
        (["playWindows"], PlayWindowRules.MaximumWindows),
        (["gearTargets"], GearTargetList.MaximumTargets),
        (["placeNotes"], PlaceNoteBook.MaximumNotes),
        (["journalNotes"], JournalNoteBook.MaximumNotes),
        (["journalNotes", Any, "details", "tags"], JournalNoteDetails.MaxTags),
        (["priceSourcePreferences", "sources"], MaxPriceSources),
        (["planningPreferences", "avoidedKinds"], ActivityKinds.All.Length),
        (["planningPreferences", "preferredKinds"], ActivityKinds.All.Length),
        (["levelingPreferences"], MaxCharacters),
        (["sectionSourcePreferences"], MaxSectionSourcePreferences),
        (["characterRoles"], MaxCharacters),
        (["trackedWeaponTypes"], MaxCharacters),
        (["characterRoles", Any, "roles"], CharacterRolesSet.MaximumRoles),
        (["characterGoldReserves"], MaxCharacters),
        (["productionPlans"], MaxProductionPlans),
        (["gdkpCash"], MaxGdkpCash),
        (["opportunityLedgerLinks"], MaxEvents),
        (["opportunityPlans"], PlanInputs.MaxPlans),
        (["opportunityPlans", Any, "itemClaims"], PlanInputs.MaxItemClaims),
        (["ownMailTransfers"], MaxOwnMailTransfers),
        (["lootAddonHistory"], MaxLootAddonCharacters),
        (["lootAddonHistory", Any, "entries"], CharacterLootAddonHistory.MaxEntries),
        (["ownMailTransfers", Any, "receipt", "items"], OwnMailReceipt.MaximumItems),
        (["addonSetupVault"], AddonSetupDetails.MaximumEntries),
        (["farmRoutes"], AuthoredFarmRouteBook.MaximumRoutes),
        (["farmRoutes", Any, "versions"], AuthoredFarmRoute.MaximumVersions),
        (["farmRoutes", Any, "versions", Any, "definition", "zones"], FarmRouteDefinition.MaximumZones),
        (["farmRoutes", Any, "versions", Any, "definition", "waypoints"], FarmRouteDefinition.MaximumWaypoints),
        (["farmSessions"], MaxFarmSessions),
        (["farmSessions", Any, "facts"], MaxFarmSessionFacts),
        (["farmSessions", Any, "facts", Any, "data", "valuation", "prices"], MaxFarmSessionFacts),
        (["farmSessions", Any, "facts", Any, "data", "movement", "rows"], 6),
        (["combatLogs"], CombatLogCapture.MaximumFiles),
        (["combatLogs", Any, "deaths"], CombatLogCapture.MaximumFacts),
        (["combatLogs", Any, "raids"], CombatLogCapture.MaximumRaids),
        (["combatLogs", Any, "raids", Any, "characterIds"], CombatLogCapture.MaximumCharacters),
        (["combatLogs", Any, "raids", Any, "uses"], CombatLogCapture.MaximumFacts),
        (["combatLogs", Any, "raids", Any, "attempts"], CombatLogCapture.MaximumFacts),
        (["productionPlans", Any, "stepInputs"], MaxProductionPlanLines),
        // A step is a purchase, a transfer or a craft, so there are at most three lists of them to tick off.
        (["productionPlans", Any, "completedSteps"], MaxProductionPlanLines * 3),
        (["productionPlans", Any, "snapshot", "reagents"], MaxProductionPlanLines),
        (["productionPlans", Any, "snapshot", "plan", "craftSteps"], MaxProductionPlanLines),
        (["productionPlans", Any, "snapshot", "plan", "transfers"], MaxProductionPlanLines),
        (["productionPlans", Any, "snapshot", "plan", "shopping"], MaxProductionPlanLines),
        (["productionPlans", Any, "snapshot", "plan", "assumptions"], MaxProductionPlanLines),
        (["productionPlans", Any, "snapshot", "plan", "blockers"], MaxProductionPlanLines),
        (["currencyHistory"], MaxCharacters),
        (["currencyHistory", Any, "snapshots"], CharacterCurrencyHistory.MaximumSnapshots),
        (["currencyHistory", Any, "snapshots", Any, "balances"], ExportedCurrencyBalances.MaximumBalances),
        (["characterIdentityDecisions", "links"], MaxCharacters),
        (["characterIdentityDecisions", "dismissed"], DismissCharacterLinkSuggestion.MaximumDismissed),
        (["characterIdentityDecisions", "archived"], MaxCharacters),
        (["dealPreferences", "excludedItemIds"], DealPreferences.MaximumExcludedItems),
        (["buyRules"], BuyRule.MaximumRules),
        (["dealPreferences", "thresholds", "kinds"], MaxDealKinds)
    ];

    const int Rows = ImportAccountExportValidator.MaximumSectionRows;

    // The nested arrays of an account snapshot. Backups retain the stricter general section row cap on quest lists.
    static (string[] Path, int Cap)[] AccountSnapshotCaps()
    {
        string[] snapshot = ["accountExports", Any];
        string[] sections = ["accountExports", Any, "characters", Any, "sections"];
        (string[] Path, int Cap) Under(string[] parent, string name, int cap) => ([.. parent, name], cap);
        string[] Section(string name) => [.. sections, name];
        return
        [
            Under(snapshot, "items", ItemInfoObservation.MaximumRows),
            ([.. snapshot, "eventCalendar", "rows"], ExportedEventCalendar.MaximumRows),
            ([.. snapshot, "apiCapabilities", "rows"], ExportedApiCapabilities.MaximumRows),
            ([.. snapshot, "worldBuffTimers", "events"], ExportedWorldBuffTimers.MaximumEvents),
            ([.. snapshot, "lootLog", "windows"], LootLogExport.MaximumRows),
            ([.. snapshot, "lootLog", "windows", Any, "sources"], LootWindowObservation.MaximumRows),
            ([.. snapshot, "lootLog", "windows", Any, "sources", Any, "items"], LootWindowObservation.MaximumRows),
            Under(Section("bags"), "items", Rows),
            ([.. Section("bags"), "capacity", "containers"], StorageCapacityObservation.MaximumContainers),
            Under(Section("bank"), "items", Rows),
            ([.. Section("bank"), "capacity", "containers"], StorageCapacityObservation.MaximumContainers),
            Under(Section("mail"), "items", Rows),
            Under(Section("mail"), "mails", MailExpiry.MaximumRows),
            Under(Section("auctions"), "listings", Rows),
            Under(Section("equipment"), "slots", Rows),
            Under(Section("equipment"), "emptySlots", ExportedEquipment.MaximumObservedSlots),
            Under(Section("professions"), "skills", Rows),
            ([.. Section("professions"), "skills", Any, "knownRecipeIds"], Rows),
            Under(Section("currency"), "currencies", ExportedCurrencyBalances.MaximumBalances),
            Under(Section("currencyBalances"), "balances", ExportedCurrencyBalances.MaximumBalances),
            (Section("flightMaps"), ExportedFlightMap.MaximumZones),
            ([.. Section("flightMaps"), Any, "nodes"], ExportedFlightMap.MaximumNodes),
            Under(Section("quests"), "completed", Rows),
            Under(Section("quests"), "active", Rows),
            Under(Section("quests"), "activeNames", Rows),
            Under(Section("reputation"), "factions", Rows),
            Under(Section("reputation"), "standings", 200),
            Under(Section("attunements"), "attunements", Rows),
            Under(Section("companions"), "ids", ExportedCollectionIds.MaximumIds),
            Under(Section("titles"), "ids", ExportedCollectionIds.MaximumIds),
            Under(Section("toys"), "ids", ExportedCollectionIds.MaximumIds),
            Under(Section("mounts"), "ownedMountJournalIds", ExportedMountJournal.MaximumIds),
            Under(Section("lockouts"), "instances", 100),
            Under(Section("ownLoot"), "rows", ExportedOwnLoot.MaximumRows),
            Under(Section("auctionMail"), "records", ExportedAuctionMail.MaximumRecords),
            Under(Section("specSnapshot"), "pointsByTree", ExportedSpecSnapshot.MaximumTrees),
            Under(Section("observerErrors"), "rows", ExportedObserverErrors.MaximumRows),
            Under(Section("talents"), "tabs", ExportedTalents.MaximumTabs),
            ([.. Section("talents"), "tabs", Any, "talents"], ObservedTalentTab.MaximumTalents),
            Under(Section("repeatableQuests"), "rows", ExportedRepeatableQuests.MaximumRows),
            Under(Section("questItemNeeds"), "rows", ExportedQuestItemNeeds.MaximumRows),
            Under(Section("gatheringNodes"), "rows", ExportedGatheringNodes.MaximumRows),
            ([.. Section("gatheringNodes"), "rows", Any, "items"], GatheringNodeReceipt.MaximumItems),
            Under(Section("questRewardOffers"), "rows", ExportedQuestRewardOffers.MaximumRows),
            ([.. Section("questRewardOffers"), "rows", Any, "choices"], QuestRewardOffer.MaximumChoices),
            Under(Section("rareSightings"), "rows", ExportedRareSightings.MaximumRows),
            ([.. Section("hunterPets"), "stable", "pets"], ExportedHunterPets.MaximumRows),
            Under(Section("disenchantYields"), "rows", ExportedDisenchantYields.MaximumRows),
            ([.. Section("disenchantYields"), "rows", Any, "materials"], ExportedDisenchantYields.MaximumMaterials),
            Under(Section("instanceRecaps"), "rows", ExportedInstanceRecaps.MaximumRows),
            ([.. Section("instanceRecaps"), "rows", Any, "loot"], ExportedInstanceRecaps.MaximumLoot),
            ([.. Section("instanceRecaps"), "rows", Any, "encounters"], ExportedInstanceRecaps.MaximumEncounters),
            Under(Section("instanceEntries"), "entries", ExportedInstanceEntries.MaximumEntries),
            Under(Section("recipes"), "books", ExportedRecipes.MaximumBooks),
            ([.. Section("recipes"), "books", Any, "recipes"], ExportedRecipes.MaximumRecipes),
            ([.. Section("recipes"), "books", Any, "recipes", Any, "reagents"], ExportedRecipes.MaximumReagents),
            Under(Section("recipeBands"), "scans", ExportedRecipes.MaximumBooks),
            ([.. Section("recipeBands"), "scans", Any, "readings"], ExportedRecipes.MaximumRecipes),
            Under(Section("worldBuffs"), "buffs", ExportedWorldBuffs.MaximumBuffs),
            Under(Section("activeBuffs"), "buffs", ExportedActiveBuffs.MaximumBuffs),
            Under(Section("personalWorldBuffs"), "rows", ExportedPersonalWorldBuffs.MaximumRows),
            Under(Section("playedTime"), "snapshots", ExportedPlayedTime.MaximumEntries),
            Under(Section("xpGains"), "spans", ExportedXpGains.MaximumSpans),
            ([.. Section("xpGains"), "spans", Any, "gains"], ExportedXpGains.MaximumGainsPerSpan),
            Under(Section("deaths"), "records", ExportedDeaths.MaximumEntries),
            Under(Section("guildBank"), "tabs", ExportedGuildBank.MaximumTabs),
            ([.. Section("guildBank"), "tabs", Any, "stacks"], GuildBankTab.MaximumSlots),
            Under(Section("trainerVisits"), "visits", ExportedTrainerVisits.MaximumVisits),
            Under(Section("professionSkillLines"), "lines", ExportedProfessionSkillLines.MaximumLines),
            Under(Section("weaponSkillLines"), "lines", ExportedWeaponSkillLines.MaximumLines),
            Under(Section("itemSetProgress"), "sets", ExportedItemSetProgress.MaximumSets),
            ([.. Section("itemSetProgress"), "sets", Any, "members"], ObservedItemSet.MaximumMembers),
            ([.. Section("itemSetProgress"), "sets", Any, "bonuses"], ObservedItemSet.MaximumBonuses),
            ([.. Section("itemSetProgress"), "sets", Any, "pieces"], ObservedItemSet.MaximumMembers),
            Under(Section("recipeVendorSightings"), "vendors", ExportedRecipeVendorSightings.MaximumVendors),
            ([.. Section("recipeVendorSightings"), "vendors", Any, "items"], ExportedRecipeVendorSightings.MaximumItems),
            Under(Section("recipeVendorSightings"), "merchants", ExportedRecipeVendorSightings.MaximumVendors),
            ([.. Section("recipeVendorSightings"), "merchants", Any, "items"], ExportedRecipeVendorSightings.MaximumItems),
            ([.. Section("trainerVisits"), "visits", Any, "services"], ExportedTrainerVisits.MaximumServices),
            Under(Section("watchedQuests"), "watches", ExportedWatchedQuests.MaximumWatches),
            Under(Section("watchedQuests"), "rows", ExportedWatchedQuests.MaximumWatches),
            Under(Section("outgoingMail"), "records", ExportedOutgoingMail.MaximumRecords),
            ([.. Section("outgoingMail"), "records", Any, "items"], ObservedOutgoingMail.MaximumItems),
            ([.. Section("foreverProgression"), "challenges", "rows"], LegacyChallengeObservation.MaximumRows),
            ([.. Section("foreverProgression"), "libraryBooks", "rows"], LibraryBookObservation.MaximumRows)
        ];
    }

    /// <summary>The first section of the file that holds more than is imported, or null when every section is within its cap.</summary>
    /// <param name="root">The file's root object.</param>
    public static string? Exceeded(JsonElement root) => Exceeded(root, []);

    /// <summary>The first section of the file that holds more than is imported, counting the caps discovered sections declare
    /// among the legacy ones: a rule sits before the first legacy cap whose index times ten is greater than its order.</summary>
    /// <param name="root">The file's root object.</param>
    /// <param name="rules">The cap rules of the discovered sections; their paths are reported like the legacy ones.</param>
    public static string? Exceeded(JsonElement root, IEnumerable<BackupCapRule> rules)
    {
        var discovered = rules.OrderBy(rule => rule.Order).ToArray();
        var next = 0;
        for (var index = 0; index < _caps.Length; index++)
        {
            for (; next < discovered.Length && discovered[next].Order < index * 10; next++)
                if (Over(root, discovered[next].Path, discovered[next].Limit) is { } early) return early;
            if (Over(root, _caps[index].Path, _caps[index].Cap) is { } legacy) return legacy;
        }

        for (; next < discovered.Length; next++)
            if (Over(root, discovered[next].Path, discovered[next].Limit) is { } late) return late;

        return Lengths(root, ["accountExports", Any, "characters"], 0).Sum(length => (long)length) > MaxCharacters ? "accountExports.characters" : null;
    }

    /// <summary>The index in the cap list of the one row with the path; throws when the path is missing or appears twice.</summary>
    /// <param name="path">Property names from the root; "*" stands for every element of an array.</param>
    internal static int LegacyCapIndex(string[] path)
    {
        var found = Enumerable.Range(0, _caps.Length).Where(index => _caps[index].Path.SequenceEqual(path, StringComparer.Ordinal)).ToArray();
        return found.Length == 1
            ? found[0]
            : throw new InvalidOperationException($"The legacy cap '{string.Join('.', path)}' {(found.Length == 0 ? "does not exist" : "is not unique")}.");
    }

    /// <summary>Requires a released section to repeat every legacy cap of its name exactly: the same path, the legacy limit and the legacy order.
    /// A missing or changed replacement fails at startup rather than silently disabling a cap.</summary>
    /// <param name="section">The section's name, the first part of the legacy cap paths.</param>
    /// <param name="rules">The cap rules the section declares.</param>
    internal static void RequireOwnedCaps(string section, IEnumerable<BackupCapRule> rules)
    {
        var declared = rules.ToArray();
        for (var index = 0; index < _caps.Length; index++)
        {
            var (path, cap) = _caps[index];
            if (!path[0].Equals(section, StringComparison.OrdinalIgnoreCase)) continue;
            var matching = declared.Where(rule => rule.Path.SequenceEqual(path, StringComparer.Ordinal)).ToArray();
            if (matching.Length != 1 || matching[0].Limit != cap || matching[0].Order != index * 10)
                throw new InvalidOperationException($"The backup section '{section}' does not repeat the legacy cap '{string.Join('.', path.Where(part => part != Any))}' exactly.");
        }
    }

    static string? Over(JsonElement root, string[] path, int cap) =>
        Lengths(root, path, 0).Any(length => length > cap) ? string.Join('.', path.Where(part => part != Any)) : null;

    // Every property that the reader could bind to the name is followed, so a second spelling of a name is counted too.
    static IEnumerable<int> Lengths(JsonElement node, string[] path, int index)
    {
        if (index == path.Length) return node.ValueKind == JsonValueKind.Array ? [node.GetArrayLength()] : [];
        if (path[index] == Any)
            return node.ValueKind == JsonValueKind.Array ? node.EnumerateArray().SelectMany(child => Lengths(child, path, index + 1)) : [];
        return node.ValueKind == JsonValueKind.Object
            ? node.EnumerateObject().Where(property => property.Name.Equals(path[index], StringComparison.OrdinalIgnoreCase))
                .SelectMany(property => Lengths(property.Value, path, index + 1))
            : [];
    }
}
