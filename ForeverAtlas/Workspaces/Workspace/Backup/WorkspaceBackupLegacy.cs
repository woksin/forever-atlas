using ForeverAtlas.Workspaces.Workspace.Import;

namespace ForeverAtlas.Workspaces.Workspace.Backup;

/// <summary>The frozen owner manifest of the sections that moved into their slices: the legacy positions the discovered sections keep
/// (restore, compare, admission, typed and not-merged slots), the names a discovered section must own exactly once, and the sections whose
/// merge comparison stays central. The central code that once handled these names is gone; only this table, the frozen cap rows and the
/// startup catalog check read it.</summary>
internal static class WorkspaceBackupLegacy
{
    /// <summary>The envelope. These stay central: they produce the character remap, the item catalog and the archive state every
    /// section consumes. A discovered section may depend on them but never take their name.
    /// characterIdentityDecisions restores at slot 15 in a merge and 390 in a new import, so it carries no single position.</summary>
    internal static readonly string[] CoreNames =
    [
        "schemaVersion", "isDemo", "accountExports", "characterIdentities", "characterIdentityDecisions",
        // currencyHistory reads the routed account-page balances, so it stays central whole (D-A+) and keeps its NotMerged slot below.
        "currencyHistory"
    ];

    /// <summary>Sections whose merge comparison stays central: they may declare no merge groups, and the central compare reads and writes
    /// their value as JSON.</summary>
    internal static readonly string[] CentralComparisons = ["farmSessions", "opportunityLedgerLinks"];

    /// <summary>Sections that shared builder state and so are owned together: a dependent is never owned before its provider.
    /// farmSessions feeds journalNotes and the farm route links; gdkpCash feeds the opportunity ledger links through the
    /// restored opportunity cash map; goldGoals and accountGoals feed placeNotes through the restored goal state.</summary>
    internal static readonly string[][] ReleaseGroups =
    [
        ["farmRoutes", "farmSessions", "journalNotes", "gdkpCash", "opportunityPlans", "opportunityLedgerLinks"],
        ["goldGoals", "accountGoals", "placeNotes"],
        ["watchlistGroups", "watchlist"]
    ];

    // Restore: index in the step list of WorkspaceImportPlan.Builder (Plan ~359-365) times ten, counting accounts as 0 and identities as 10.
    //   levelingTargets restores in the AddFeatureSections slot (260) between levelingPreferences and accessibilityPreferences.
    // Compare: order of the Compare* calls in WorkspaceMerge (~838-1460) times ten from 70 (characters..lootLog take 10..60 as accountExports).
    //   levelingTargets compares at 210 (after rosterPlans, before accountGoals); postingRules is a group of sellPreferences at 250.
    // Admission: order of the checks in Merging.cs 113-149: talentPlans, levelingTargets (20), rosterPlans, professionSpecializations, watchlist.
    // Shape: the raw array check in WorkspaceImportFile.Refuse (108-109) runs before the discovered sections' own validation (levelingTargets 20).
    // Typed: order of the post-deserialize Valid checks in WorkspaceImportFile.Refuse (114-137).
    // currencyHistory, ownMailTransfers, lootAddonHistory and journalNotes have no compare step of their own; NotMerged is their slot
    // in the list of sections a merge reports as not merged (WorkspaceMerge.NotMergedSections).
    static readonly Dictionary<string, WorkspaceBackupPosition> Positions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["dropTargets"] = new(20, 70, -1, -1, -1),
        ["gearSets"] = new(30, 80, -1, -1, -1),
        ["restockProfiles"] = new(40, 90, -1, -1, -1),
        ["restockTemplates"] = new(50, 430, -1, -1, -1),
        ["consumableGroups"] = new(60, 420, -1, -1, 40),
        ["mailRoutingRules"] = new(70, 100, -1, -1, -1),
        ["dealPreferences"] = new(80, 110, -1, -1, -1),
        ["buyRules"] = new(90, 120, -1, -1, -1),
        ["notificationDelivery"] = new(100, 130, -1, -1, -1),
        ["goldGoals"] = new(110, 140, -1, -1, -1),
        ["collectionGoals"] = new(120, 150, -1, -1, -1),
        ["reputationGoals"] = new(130, 160, -1, -1, -1),
        ["gearUpgradeGoals"] = new(140, 170, -1, -1, -1),
        ["talentPlans"] = new(150, 190, 10, -1, 30),
        ["rosterPlans"] = new(160, 200, 30, -1, 50),
        ["professionSpecializations"] = new(170, 180, 40, -1, 20),
        ["accountGoals"] = new(180, 220, -1, -1, -1),
        ["reminders"] = new(190, 230, -1, -1, -1),
        ["sellPreferences"] = new(200, 240, -1, -1, -1),
        ["watchlistGroups"] = new(210, 260, -1, -1, -1),
        ["watchlist"] = new(220, 270, 50, -1, -1),
        ["priceSourcePreferences"] = new(230, 280, -1, -1, -1),
        ["planningPreferences"] = new(240, 290, -1, -1, -1),
        ["levelingPreferences"] = new(250, 300, -1, -1, -1),
        ["accessibilityPreferences"] = new(270, 310, -1, -1, -1),
        ["goalDeadlineLead"] = new(280, 320, -1, -1, -1),
        ["weekBlocks"] = new(290, 370, -1, -1, -1),
        ["sectionSourcePreferences"] = new(300, 350, -1, -1, -1),
        ["characterRoles"] = new(310, 390, -1, -1, -1),
        ["trackedWeaponTypes"] = new(320, 400, -1, -1, 10),
        ["characterGoldReserves"] = new(330, 410, -1, -1, -1),
        ["productionPlans"] = new(340, 380, -1, -1, -1),
        ["currencyHistory"] = new(350, -1, -1, -1, -1, 10),
        ["gdkpCash"] = new(360, 460, -1, -1, -1),
        ["ownMailTransfers"] = new(370, -1, -1, -1, -1, 20),
        ["lootAddonHistory"] = new(380, -1, -1, -1, 110, 30),
        ["wantedItems"] = new(400, 440, -1, -1, -1),
        ["gearTargets"] = new(410, 450, -1, -1, -1),
        ["placeNotes"] = new(420, 580, -1, -1, -1),
        ["pvpBonusWeekNote"] = new(430, 330, -1, -1, -1),
        ["combatLogs"] = new(440, 470, -1, -1, -1),
        ["prepWindows"] = new(450, 550, -1, -1, -1),
        ["addonSetupVault"] = new(460, 500, -1, -1, 60),
        ["farmRoutes"] = new(470, 480, -1, -1, 70),
        ["farmSessions"] = new(480, 520, -1, -1, -1),
        ["journalNotes"] = new(490, -1, -1, -1, -1, 40),
        ["encounterPrepNotes"] = new(500, 490, -1, -1, 90),
        ["reputationTurnIns"] = new(510, 510, -1, 10, 80),
        ["softReserves"] = new(520, 560, -1, -1, 100),
        ["guildPoints"] = new(530, 570, -1, -1, 120),
        ["playWindows"] = new(540, 340, -1, -1, -1),
        ["opportunityPlans"] = new(550, 530, -1, -1, -1),
        ["opportunityLedgerLinks"] = new(560, 540, -1, -1, -1),
        ["weeklyReflections"] = new(570, 360, -1, -1, -1),
    };

    /// <summary>Every non-core name a discovered section must own, in restore order; each has exactly one discovered owner.</summary>
    internal static IEnumerable<string> ReleasableNames => Positions.Keys.Where(name => !IsCore(name));

    /// <summary>Whether the name belongs to the envelope.</summary>
    internal static bool IsCore(string name) => CoreNames.Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>The legacy position of a non-core name, or false for a name the table does not know.</summary>
    internal static bool TryGet(string name, out WorkspaceBackupPosition position) => Positions.TryGetValue(name, out position);

    /// <summary>The legacy position of a non-core name.</summary>
    internal static WorkspaceBackupPosition Of(string name) => Positions[name];

    /// <summary>The order of the legacy cap at the path, ten times its index in the cap list, so a section's rule sits where the legacy one did.</summary>
    internal static int CapOrder(params string[] path) => WorkspaceImportLimits.LegacyCapIndex(path) * 10;
}
