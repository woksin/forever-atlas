using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using System.Globalization;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Selling.PostingRules;
using System.Text.Json;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using System.Text.Json.Nodes;
using ForeverAtlas.Settings.SetupVault;
using ForeverAtlas.Settings.SetupVault.Listing;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Agenda.GuildPoints.Listing;
using ForeverAtlas.Agenda.SoftReserves.Listing;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Accounts.Import.Importing;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Identity.Dismissing;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Notifications.Delivery.Preferences;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Workspaces.Workspace.Exporting;

namespace ForeverAtlas.Workspaces.Workspace.Import;

/// <summary>What the player chooses for one section of a file merged into an existing workspace (ADR 0161).</summary>
public enum WorkspaceMergeChoice
{
    /// <summary>Record nothing from the section.</summary>
    Skip = 0,

    /// <summary>Observed data: import what is new or different through the account importer, where the newest observation stands.</summary>
    Import = 1,

    /// <summary>Entries with an id of their own: add the ones the workspace does not have. Entries that differ keep the workspace's version.</summary>
    AddNew = 2,

    /// <summary>Settings: add what the workspace does not have and keep its own where the two differ.</summary>
    KeepCurrent = 3,

    /// <summary>
    /// Settings: add what the workspace does not have and take the file's where the two differ. Offered only for a
    /// setting the merge command reads as a guarded model, so the workspace's value cannot change unseen before the append.
    /// </summary>
    TakeIncoming = 4
}

/// <summary>The choice for one section.</summary>
/// <param name="Section">Stable section code, see <see cref="WorkspaceImportSections"/>.</param>
/// <param name="Choice">What to do with the section.</param>
public record WorkspaceMergeSectionChoice(string Section, WorkspaceMergeChoice Choice);

/// <summary>How one section of the file compares to the workspace, by identity (ADR 0161).</summary>
/// <param name="Section">Stable section code, see <see cref="WorkspaceImportSections"/>.</param>
/// <param name="New">Entries the workspace does not have.</param>
/// <param name="Identical">Entries the workspace has with the same content.</param>
/// <param name="Conflicting">Entries the workspace has with different content.</param>
/// <param name="Choices">The choices the section allows.</param>
/// <param name="Suggested">The choice that adds what is new and changes nothing the workspace holds.</param>
/// <param name="AlreadyMerged">This section of this file was merged into the workspace before; it is not merged again.</param>
/// <param name="Blocked">The section cannot be merged into this workspace; a warning says why.</param>
/// <param name="Writes">Entries the merge would record for this section with the previewed choices, as the merge itself plans them. Zero for a skipped section.</param>
/// <param name="LeftOut">Entries the previewed choices hand over that the merge would leave out; the warnings say why.</param>
/// <param name="OverLimit">What the workspace holds plus what the file adds passes the section's cap, so only skip is offered (ADR 0191).</param>
/// <param name="Limit">The cap, when the section is over it.</param>
public record WorkspaceMergeSection(
    string Section, int New, int Identical, int Conflicting, IEnumerable<WorkspaceMergeChoice> Choices, WorkspaceMergeChoice Suggested,
    bool AlreadyMerged, bool Blocked, int Writes = 0, int LeftOut = 0, bool OverLimit = false, int? Limit = null);

/// <summary>What the given choices would do, planned by the same code that applies a merge (ADR 0191).</summary>
/// <param name="Sections">The comparison per section, in file order, with what the choices would record.</param>
/// <param name="Warnings">Why a section is blocked, and why the choices leave entries out.</param>
/// <param name="Refusal">Why the merge as a whole would be refused with these choices, when it would.</param>
public sealed record WorkspaceMergeReading(WorkspaceMergeSection[] Sections, WorkspaceImportWarning[] Warnings, string? Refusal);

public static class WorkspaceMergeWarnings
{
    /// <summary>The workspace has characters without an account alias, so the file's characters cannot be matched to them.</summary>
    public const string LiveCharacterWithoutAccount = "mergeLiveCharacterWithoutAccount";

    /// <summary>The file has characters without an account alias, so they cannot be matched to the workspace's.</summary>
    public const string FileCharacterWithoutAccount = "mergeFileCharacterWithoutAccount";

    /// <summary>Matching characters in the file and the workspace have different rulesets or known realms.</summary>
    public const string RulesetMismatch = "mergeRulesetMismatch";
}

/// <summary>
/// What an existing workspace holds, for placing a file's entries among it (ADR 0161).
/// </summary>
/// <param name="Workspace">The existing workspace.</param>
/// <param name="Salt">Added to derived ids: the file's fingerprint, so an entry of a later file never lands on an earlier entry's stream. A section is merged from a file once, so the same id is never written twice.</param>
/// <param name="Characters">The workspace's characters by account alias and source key.</param>
/// <param name="ItemInfo">Catalog observations the workspace has indexed.</param>
/// <param name="LootWindowIds">Loot windows the workspace has indexed.</param>
/// <param name="GoldGoals">The file's gold goals the workspace already holds, by the file's id.</param>
/// <param name="FileGoldGoals">Every gold goal the file holds, by the file's id.</param>
/// <param name="WithheldGoldGoals">The file's gold goals that are not in the workspace and are not being added.</param>
/// <param name="AccountGoals">The file's account goals the workspace already holds, by the file's id.</param>
/// <param name="Tree">The workspace's goal tree.</param>
/// <param name="KeepDealThresholds">The workspace's deal thresholds stay; only excluded items are added.</param>
/// <param name="IdentityRoutes">Links the player confirmed in the workspace (ADR 0160); observations of a linked alias are recorded on the kept character.</param>
/// <param name="ArchivedCharacters">Characters the workspace holds as archived, so nothing that needs an active character is placed on one (ADR 0191).</param>
/// <param name="GdkpCashIds">GDKP entry streams the workspace has already indexed, including removed entries.</param>
/// <param name="ClientObservations">Dated calendar sightings and API probe intervals already indexed.</param>
/// <param name="SpecSnapshots">The protected character spec snapshot index for the account importer.</param>
/// <param name="CombatLogIds">Receipt streams the workspace has indexed, including those not yet projected.</param>
/// <param name="FarmSessions">Portable and native farm session stream IDs already held by the workspace.</param>
/// <param name="CharacterScopes">The existing characters' rulesets and observation times before restoring links.</param>
internal sealed record WorkspaceMergeSeed(
    WorkspaceId Workspace,
    string Salt,
    IReadOnlyDictionary<(string Alias, string Key), CharacterId> Characters,
    WorkspaceItemInfoEntry[] ItemInfo,
    Guid[] LootWindowIds,
    IReadOnlyDictionary<Guid, GoldGoalId> GoldGoals,
    HashSet<Guid> FileGoldGoals,
    Guid[] WithheldGoldGoals,
    IReadOnlyDictionary<Guid, AccountGoalId> AccountGoals,
    GoalTree Tree,
    bool KeepDealThresholds,
    CharacterIdentityRoute[]? IdentityRoutes = null,
    Guid[]? ArchivedCharacters = null,
    Guid[]? GdkpCashIds = null,
    WorkspaceClientObservations? ClientObservations = null,
    SpecSnapshotIndexEntry[]? SpecSnapshots = null,
    Guid[]? CombatLogIds = null,
    FarmSessionBackupKeys? FarmSessions = null,
    IReadOnlyDictionary<CharacterId, (GameRuleset Ruleset, DateTimeOffset ObservedAt)>? CharacterScopes = null,
    string[]? OpportunityCandidates = null,
    OpportunityLinkTargets? OpportunityLinks = null, AuthoredFarmRoute[]? FarmRoutes = null, AuthoredFarmRoute[]? IncomingFarmRoutes = null,
    WatchlistGroup[]? WatchGroups = null,
    AddonSetupExport[]? AddonSetupVault = null);

/// <summary>
/// What the merge reads of the workspace through the command pipeline. In the merge command these are injected, so
/// Chronicle refuses the append when one of them changed after it was read.
/// </summary>
/// <param name="Contents">The workspace's index, or null when there is no such workspace.</param>
/// <param name="Ledger">The files merged into the workspace before.</param>
/// <param name="Tree">The workspace's goal tree.</param>
/// <param name="GoldGoals">The workspace's open gold goals.</param>
/// <param name="CollectionGoals">The workspace's collection goals.</param>
/// <param name="Delivery">The workspace's notification delivery settings.</param>
/// <param name="Planning">The workspace's planning preferences.</param>
/// <param name="Accessibility">The workspace's accessibility preferences.</param>
/// <param name="DeadlineLead">The workspace's goal deadline lead.</param>
/// <param name="Wanted">The workspace's wanted items (ADR 0191).</param>
/// <param name="Identities">The workspace's confirmed links and dismissed link suggestions (ADR 0191).</param>
/// <param name="RestockTemplates">The workspace's restock templates (ADR 0185, ADR 0191).</param>
/// <param name="Places">The workspace’s place note book (ADR 0209).</param>
/// <param name="BonusWeekNote">The workspace’s PvP bonus-week note.</param>
/// <param name="GearTargets">The workspace’s gear target list (ADR 0221).</param>
/// <param name="PrepWindows">The workspace’s saved event prep windows (ADR 0222).</param>
/// <param name="FarmSessions">The guarded index of sessions restored or merged from backups (ADR 0226).</param>
/// <param name="SoftReserves">The workspace’s own-character soft-reserve memos (ADR 0230).</param>
/// <param name="GuildPoints">The workspace’s player-entered guild points history (ADR 0254).</param>
/// <param name="Reflections">The workspace’s private weekly reflections (ADR 0301).</param>
/// <param name="EncounterNotes">The destination encounter note book (ADR 0339).</param>
/// <param name="TurnIns">The destination reputation turn-in recipe book (ADR 0346).</param>
internal sealed record WorkspaceMergeGuards(
    WorkspaceContents? Contents, WorkspaceMergeLedger? Ledger, GoalTree? Tree, GoldGoalBook? GoldGoals, CollectionGoalBook? CollectionGoals,
    NotificationDeliveryPreferences? Delivery, PlanningPreferences? Planning, AccessibilityPreferences? Accessibility, GoalDeadlineLead? DeadlineLead,
    WantedList? Wanted, CharacterIdentityLedger? Identities, RestockTemplateBook? RestockTemplates, PlaceNoteBook? Places = null,
    PvpBonusWeekNote? BonusWeekNote = null, GearTargetList? GearTargets = null, PrepWindowBook? PrepWindows = null, FarmSessionBackupIndex? FarmSessions = null, SoftReserveBook? SoftReserves = null,
    GuildPointsBook? GuildPoints = null, PlayWindowAvailability? PlayWindows = null, WeeklyReflectionBook? Reflections = null, AuthoredFarmRouteBook? FarmRoutes = null,
    ConsumableGroupBook? ConsumableGroups = null,
    EncounterPrepBook? EncounterNotes = null,
    AddonSetupVault? SetupVault = null,
    TurnInRecipeBook? TurnIns = null)
{
    /// <summary>
    /// The goals and the workspace-wide settings as these models hold them, in place of what the advisory read of
    /// the workspace found. Only a setting taken from here offers to replace the workspace's value with the file's.
    /// </summary>
    /// <param name="live">The workspace as the export reader describes it.</param>
    /// <returns>The same workspace with its goal sections and guarded settings taken from the guarded models.</returns>
    public WorkspaceExport Over(WorkspaceExport live) => live with
    {
        NotificationDelivery = Delivery is null ? null : NotificationDeliveryExport.From(Delivery),
        PlanningPreferences = PlanningPreferencesExport.From(Planning),
        AccessibilityPreferences = AccessibilityPreferencesExport.From(Accessibility),
        GoalDeadlineLead = GoalDeadlineLeadExport.From(DeadlineLead),
        GoldGoals = [.. (GoldGoals?.Goals ?? []).OrderBy(goal => goal.SetAt).ThenBy(goal => goal.Id.Value).Select(GoldGoalExport.From)],
        CollectionGoals = [.. (CollectionGoals?.Targets ?? []).OrderBy(target => target.Kind).ThenBy(target => target.CollectibleId.Value).Select(CollectionGoalExport.From)],
        AccountGoals = [.. (Tree?.Goals ?? []).OrderBy(goal => goal.DefinedAt).ThenBy(goal => goal.Id.Value).Select(AccountGoalExport.From)],
        WantedItems = Wanted?.Items is { Length: > 0 } wanted
            ? [.. wanted.OrderBy(item => item.OwnerId.Value).ThenBy(item => item.ItemId)
                .Select(item => new WantedItemExport(item.OwnerId.Value, item.ItemId, item.TargetCopper, item.Note))]
            : null,
        GearTargets = GearTargetExport.From(GearTargets),
        FarmRoutes = FarmRoutes?.Routes,
        AddonSetupVault = AddonSetupExport.From(SetupVault),
        PlaceNotes = PlaceNoteExport.From(Places, (Tree?.Goals ?? []).Select(goal => goal.Id.Value)),
        WeeklyReflections = Reflections?.Weeks,
        PvpBonusWeekNote = PvpBonusWeekNoteExport.From(BonusWeekNote),
        PrepWindows = PrepWindowExport.From(PrepWindows),
        SoftReserves = SoftReserveExport.From(SoftReserves),
        EncounterPrepNotes = EncounterPrepNoteBackup.From(EncounterNotes),
        ReputationTurnIns = TurnInRecipeBackup.From(TurnIns),
        GuildPoints = GuildPointExport.From(GuildPoints),
        PlayWindows = PlayWindowExport.From(PlayWindows),
        CharacterIdentityDecisions = Decisions(live.CharacterIdentityDecisions?.Archived),
        RestockTemplates = RestockTemplates?.Templates is { Length: > 0 } templates
            ? [.. templates.OrderBy(template => template.Id.Value).Select(RestockTemplateExport.From)]
            : null,
        ConsumableGroups = ConsumableGroups?.Groups is { Length: > 0 } groups
            ? [.. groups.OrderBy(group => group.Id.Value).Select(ConsumableGroupExport.From)]
            : null
    };

    // Links and dismissed suggestions are recorded on the workspace and come from the guarded ledger, every one of
    // them, so the dismissed count is the one the live command checks. Archive marks are recorded per character and
    // stay as the advisory read found them.
    CharacterIdentityDecisionsExport? Decisions(ArchivedCharacterExport[]? archived)
    {
        IdentityLinkExport[] links = [.. (Identities?.Links ?? []).Select(link => new IdentityLinkExport(link.KeptCharacterId, link.AliasCharacterId, link.LinkedAt))];
        IdentityDismissalExport[] dismissed = [.. (Identities?.Dismissed ?? []).Select(pair => new IdentityDismissalExport(pair.EarlierCharacterId, pair.LaterCharacterId))];
        return links.Length + dismissed.Length + (archived?.Length ?? 0) == 0 ? null : new(links, dismissed, archived);
    }
}

/// <summary>What a merge records.</summary>
/// <param name="Events">Every event of the merge, appended together. The last one is the ledger entry.</param>
/// <param name="Sections">The sections that record something.</param>
/// <param name="Warnings">Why entries were left out.</param>
/// <param name="NotMergedSections">Sections the file holds that a merge does not take in this version.</param>
public sealed record WorkspaceMergePlan(
    IReadOnlyList<EventForEventSourceId> Events, WorkspaceMergedSection[] Sections, WorkspaceImportWarning[] Warnings, string[] NotMergedSections);

/// <summary>
/// A workspace export file compared to an existing workspace (ADR 0161). Both sides are read as the portable file
/// describes a workspace, and rows are matched by natural key: rows with equal content pair off first, a remaining
/// row of the file conflicts when an unpaired row of the workspace shares its key, and is new otherwise. The comparison ignores
/// incidental timestamps and ids but keeps PvP capture times, which date weekly progress. Preview and merge use the same rules.
/// </summary>
internal sealed class WorkspaceMerge
{
    const char Separator = '\u001f';
    static readonly WorkspaceMergeChoice[] _skipOnly = [WorkspaceMergeChoice.Skip];
    static readonly WorkspaceMergeChoice[] _observed = [WorkspaceMergeChoice.Skip, WorkspaceMergeChoice.Import];
    static readonly WorkspaceMergeChoice[] _entries = [WorkspaceMergeChoice.Skip, WorkspaceMergeChoice.AddNew];
    // A setting the comparison reads as an advisory snapshot only adds what the workspace lacks: replacing a value
    // that may have changed since it was read would overwrite an edit unseen.
    static readonly WorkspaceMergeChoice[] _settings = [WorkspaceMergeChoice.Skip, WorkspaceMergeChoice.KeepCurrent];
    // The workspace's value comes from a model the merge command guards (see WorkspaceMergeGuards), so it can be replaced.
    static readonly WorkspaceMergeChoice[] _guardedSettings = [WorkspaceMergeChoice.Skip, WorkspaceMergeChoice.KeepCurrent, WorkspaceMergeChoice.TakeIncoming];

    readonly WorkspaceId _workspace;
    readonly WorkspaceImportDocument _document;
    readonly WorkspaceExport _file;
    readonly WorkspaceExport _live;
    readonly WorkspaceContents _contents;
    readonly GoalTree _tree;
    readonly WorkspaceMergeLedger? _ledger;
    readonly FarmSessionBackupKeys _farmSessions;
    readonly OpportunityLinkTargets _opportunityLinks;
    readonly JsonSerializerOptions _json;
    readonly Side _theirs;
    readonly Side _ours;
    readonly Dictionary<Guid, ExportedCharacterIdentity> _fileIdentities = [];
    readonly Dictionary<(string Alias, string Key), CharacterId> _liveCharacters;
    readonly IReadOnlyDictionary<CharacterId, string?> _liveRealms;
    readonly Func<CharacterId, CharacterId> _route;
    readonly HashSet<Guid> _archivedHere;
    readonly List<Part> _parts = [];
    readonly List<WorkspaceImportWarning> _warnings = [];
    readonly Dictionary<Guid, GoldGoalId> _heldGoldGoals = [];
    readonly Dictionary<Guid, AccountGoalId> _heldAccountGoals = [];
    readonly List<Guid> _newGoldGoals = [];

    internal WorkspaceMerge(
        WorkspaceId workspace, WorkspaceImportDocument document, WorkspaceExport live, WorkspaceContents contents, GoalTree? tree,
        WorkspaceMergeLedger? ledger, JsonSerializerOptions json, FarmSessionBackupKeys farmSessions, IReadOnlyDictionary<CharacterId, string?> liveRealms,
        OpportunityLinkTargets? opportunityLinks = null)
    {
        _workspace = workspace;
        _document = document;
        _file = document.Export;
        _live = live;
        _contents = contents;
        _tree = tree ?? new GoalTree(workspace, [], false);
        _ledger = ledger;
        _farmSessions = farmSessions;
        _opportunityLinks = opportunityLinks ?? OpportunityLinkTargets.Empty;
        _liveRealms = liveRealms;
        _json = json;
        _theirs = new(_file);
        _ours = new(_live);
        foreach (var identity in _file.CharacterIdentities ?? []) _fileIdentities.TryAdd(identity.CharacterId, identity);
        _liveCharacters = LiveCharacters();
        _route = IdentityRoutes.Resolver(contents.IdentityRoutes);
        _archivedHere = [.. (_live.CharacterIdentityDecisions?.Archived ?? []).Select(mark => mark.CharacterId)];
        Compare();
    }

    enum RowState
    {
        New,
        Identical,
        Conflicting,

        // Another row of the file lands on the same entry of the workspace and stands instead. Shown with the
        // differing rows and never recorded.
        Shadowed
    }

    /// <summary>Sections of the file the importer does not handle.</summary>
    public string[] UnknownSections => _document.UnknownSections;

    internal bool WatchGroupsMatch(WatchlistGroups? current) =>
        (current?.Groups ?? []).OrderBy(group => group.Id).SequenceEqual(_live.WatchlistGroups ?? []);

    /// <summary>
    /// Sections a new-workspace import restores and a merge does not take. For currency history (ADR 0200), the workspace
    /// keeps a fixed number of observations per character and reads them unguarded, so replaying a file's into it
    /// could push out the workspace's own or replace the balances a character holds now.
    /// </summary>
    public string[] NotMergedSections =>
    [
        .. _file.CurrencyHistory is { Length: > 0 } ? new[] { WorkspaceImportSections.CurrencyHistory } : [],
        .. _file.OwnMailTransfers is { Length: > 0 } ? new[] { WorkspaceImportSections.OwnMailTransfers } : [],
        .. _file.LootAddonHistory is { Length: > 0 } ? new[] { WorkspaceImportSections.LootAddonHistory } : [],
        .. _file.JournalNotes is { Length: > 0 } ? new[] { WorkspaceImportSections.JournalNotes } : []
    ];

    /// <summary>
    /// The comparison per section, with what the given choices would record. The counts of what is written and left
    /// out come from the plan a merge with the same choices applies, so the preview and the merge cannot disagree:
    /// an entry whose catalog import is skipped, a row for a character the same merge retires and a repeated week
    /// block are not counted as written. A section the file does not hold is not listed.
    /// </summary>
    /// <param name="choices">The choice per section code, or null for the suggested choices.</param>
    /// <param name="providers">The price sources this installation can rank.</param>
    /// <returns>The sections, the warnings and why the merge would be refused as a whole, if it would.</returns>
    public WorkspaceMergeReading Read(IReadOnlyDictionary<string, WorkspaceMergeChoice>? choices, MarketProviderRegistry? providers)
    {
        var asked = choices ?? SuggestedChoices();
        // A choice the merge refuses for its own section (not offered, merged before, blocked, over the cap) is shown
        // on that section and records nothing, as skip does.
        var applied = new Dictionary<string, WorkspaceMergeChoice>(StringComparer.Ordinal);
        foreach (var part in _parts)
        {
            var choice = asked.GetValueOrDefault(part.Section, WorkspaceMergeChoice.Skip);
            if (choice != WorkspaceMergeChoice.Skip && Refusal(part, choice) is null) applied[part.Section] = choice;
        }

        var plan = Planned(applied, providers, out var refusal);
        var written = (plan?.Sections ?? []).ToLookup(section => section.Section, StringComparer.Ordinal);
        return new([.. _parts.Select(Section)], [.. _warnings, .. (plan?.Warnings ?? [])], refusal);

        WorkspaceMergeSection Section(Part part)
        {
            var recorded = written[part.Section].FirstOrDefault();
            var over = OverLimit(part);
            return new(part.Section, part.New, part.Identical, part.Conflicting, over ? _skipOnly : part.Choices, Suggested(part), Held(part), part.Blocked,
                recorded?.Entries ?? 0, recorded?.Skipped ?? 0, over, over ? part.Cap : null);
        }
    }

    /// <summary>
    /// Reads the file and the workspace and compares them. The file must first pass everything a new-workspace import
    /// checks, so a file that could not be imported on its own is never merged in part.
    /// </summary>
    /// <param name="workspace">The existing workspace.</param>
    /// <param name="content">The file's text.</param>
    /// <param name="guards">What the command pipeline read of the workspace. Its goals stand in for the reader's.</param>
    /// <param name="reader">Reads the rest of the workspace as the export describes it. This read is advisory.</param>
    /// <param name="models">Live farm session journals; the backup index also holds unprojected restores.</param>
    /// <param name="json">The serializer options the export was written with.</param>
    /// <param name="providers">The price sources this installation can rank.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The comparison, or why there is none.</returns>
    public static async Task<(WorkspaceMerge? Merge, string? Refusal)> ReadAsync(
        WorkspaceId workspace, string? content, WorkspaceMergeGuards guards,
        WorkspaceExportReader reader, IReadModels models, JsonSerializerOptions json, MarketProviderRegistry providers, CancellationToken cancellationToken)
    {
        var contents = guards.Contents;
        if (workspace is null || contents is not { IsDeleted: false } || contents.Id != workspace) return (null, "Choose an existing workspace to merge the file into.");
        // A demo workspace holds labelled demo data only; a player's file is not mixed into it.
        if (contents.IsDemo) return (null, "A demo workspace cannot take a merge. Choose a real workspace.");
        if (WorkspaceImportFile.Read(content, json, out var refusal, reader.Sections) is not { } document) return (null, refusal);
        if (WorkspaceImportPlan.Build(document, WorkspaceImportReading.PreviewName, out refusal, providers) is null) return (null, refusal);
        if ((await reader.ReadAsync(workspace.Value, cancellationToken)).Export is not { } live) return (null, "Choose an existing workspace to merge the file into.");
        var farmSessions = document.Export.FarmSessions is { Length: > 0 }
            ? await FarmSessionBackupKeys.ReadAsync(workspace, models, guards.FarmSessions, cancellationToken)
            : FarmSessionBackupKeys.Empty;
        var liveRealms = await ReadLiveRealms(workspace, document.Export, models, cancellationToken);
        var opportunityLinks = document.Export.OpportunityLedgerLinks is { Length: > 0 }
            ? await ReadOpportunityLinkTargets(workspace, document, models, guards.FarmSessions, cancellationToken) : null;
        return (new WorkspaceMerge(workspace, document, guards.Over(live), contents, guards.Tree, guards.Ledger, json, farmSessions, liveRealms, opportunityLinks), null);
    }

    static async Task<Dictionary<CharacterId, string?>> ReadLiveRealms(
        WorkspaceId workspace, WorkspaceExport file, IReadModels models, CancellationToken cancellationToken)
    {
        // Workspace exports do not include the live client build. Read it only when the file has realm evidence.
        if (!file.AccountExports.SelectMany(account => account.Characters).Any(character => !string.IsNullOrWhiteSpace(NormalizedRealm(character)))) return [];
        var characters = await models.Current<CharacterDetail>(character => character.WorkspaceId == workspace && character.ClientBuild != null)
            .WaitAsync(cancellationToken);
        return characters.DistinctBy(character => character.Id).ToDictionary(character => character.Id, character => character.ClientBuild?.NormalizedRealm);
    }

    /// <summary>The choices that add what is new and change nothing the workspace holds.</summary>
    public IReadOnlyDictionary<string, WorkspaceMergeChoice> SuggestedChoices() =>
        _parts.ToDictionary(part => part.Section, Suggested, StringComparer.Ordinal);

    /// <summary>
    /// Plans the merge for the given choices. Nothing is removed from the workspace: a choice selects which of the
    /// file's entries are recorded, and those go through the same builder a new-workspace import uses.
    /// </summary>
    /// <param name="choices">The choice per section code. A section not named is skipped.</param>
    /// <param name="providers">The price sources this installation can rank.</param>
    /// <param name="refusal">Why the merge was refused, when it was.</param>
    /// <returns>The plan, or null when the merge was refused.</returns>
    public WorkspaceMergePlan? Plan(IReadOnlyDictionary<string, WorkspaceMergeChoice> choices, MarketProviderRegistry? providers, out string? refusal)
    {
        if (Planned(choices, providers, out refusal) is not { } plan) return null;
        // Entries that were all left out are not a merge: the ledger only ever names a file that wrote something.
        if (plan.Sections.Sum(section => section.Entries) > 0) return plan;
        refusal = "These choices record nothing, so nothing was merged.";
        return null;
    }

    WorkspaceMergePlan? Planned(IReadOnlyDictionary<string, WorkspaceMergeChoice> choices, MarketProviderRegistry? providers, out string? refusal)
    {
        refusal = null;
        if (choices.Keys.FirstOrDefault(code => _parts.TrueForAll(part => part.Section != code)) is { } unknown)
        {
            refusal = $"The file has no section \"{Shown(unknown)}\" to merge. Nothing was merged.";
            return null;
        }

        var draft = new Draft(new WorkspaceExport(_file.SchemaVersion, false, [.. _file.AccountExports.Select(Emptied)], CharacterIdentities: _file.CharacterIdentities));
        var chosen = new List<(string Section, WorkspaceMergeChoice Choice)>();
        foreach (var part in _parts)
        {
            var choice = choices.GetValueOrDefault(part.Section, WorkspaceMergeChoice.Skip);
            if (choice == WorkspaceMergeChoice.Skip) continue;
            refusal = Refusal(part, choice);
            if (refusal is not null) return null;
            if (part.New + (choice is WorkspaceMergeChoice.TakeIncoming or WorkspaceMergeChoice.Import ? part.Conflicting : 0) == 0) continue;
            part.Write(draft, choice);
            chosen.Add((part.Section, choice));
        }

        return Build(draft, chosen, providers, out refusal);
    }

    string? Refusal(Part part, WorkspaceMergeChoice choice) => part switch
    {
        _ when !part.Choices.Contains(choice) => $"The section \"{part.Section}\" cannot be merged that way. Nothing was merged.",
        _ when Held(part) => $"The section \"{part.Section}\" of this file was merged into this workspace before. Skip it to merge the rest.",
        { Blocked: true } => $"The section \"{part.Section}\" cannot be merged into this workspace. Skip it to merge the rest.",
        _ when OverLimit(part) =>
            $"The section \"{part.Section}\" would hold {part.Live + part.Growth} entries, and a workspace holds at most {part.Cap}. Skip it to merge the rest.",
        _ => null
    };

    WorkspaceMergePlan? Build(Draft draft, List<(string Section, WorkspaceMergeChoice Choice)> chosen, MarketProviderRegistry? providers, out string? refusal)
    {
        // The file's fingerprint salts derived ids unless the section keeps a stable portable key, such as a farm
        // session ID. A section that wrote an entry is closed for the file (see the ledger).
        var salt = _document.Fingerprint;
        // A snapshot is one batch to the account importer. The file and the parts merged name the batch, so neither a
        // later merge of the other part of the same snapshot nor a later export lands on this batch's stream.
        var observed = string.Join('+', chosen.Select(section => section.Section).Where(code =>
            code is WorkspaceImportSections.Characters or WorkspaceImportSections.ItemCatalog or
                WorkspaceImportSections.EventCalendar or WorkspaceImportSections.ApiCapabilities or
                WorkspaceImportSections.WorldBuffTimers or WorkspaceImportSections.LootLog));
        var export = draft.Export with
        {
            AccountExports =
            [
                .. draft.Export.AccountExports
                    .Where(HasObservations)
                    .Select(account => account with { BatchId = $"merge:{salt}:{observed}:{account.BatchId}" })
            ]
        };
        var seed = new WorkspaceMergeSeed(
            _workspace, salt, _liveCharacters, _contents.ItemInfo ?? [], _contents.LootWindowIds ?? [], _heldGoldGoals,
            [.. (_file.GoldGoals ?? []).Select(goal => goal.Id)], draft.GoldGoalsAdded ? Array.Empty<Guid>() : _newGoldGoals.ToArray(), _heldAccountGoals, _tree,
            draft.KeepDealThresholds, _contents.IdentityRoutes,
            [.. _archivedHere], _contents.GdkpCashIds, _contents.ClientObservations, _contents.SpecSnapshots, CombatLogIds: _contents.CombatLogIds,
            FarmSessions: _farmSessions,
            CharacterScopes: export.CharacterIdentityDecisions?.Links is { Length: > 0 } ? LiveCharacterScopes() : null,
            OpportunityCandidates: [.. (_live.OpportunityPlans ?? []).Select(plan => plan.CandidateKey)], OpportunityLinks: _opportunityLinks,
            FarmRoutes: _live.FarmRoutes, IncomingFarmRoutes: _file.FarmRoutes,
            WatchGroups: _live.WatchlistGroups, AddonSetupVault: _live.AddonSetupVault);
        if (WorkspaceImportPlan.BuildInto(export, seed, out refusal, providers, _document.Translators) is not { } plan) return null;

        // The ledger names what the builder wrote, not what was chosen: an entry it left out is counted as left out.
        var written = plan.Sections.ToLookup(section => section.Section, StringComparer.Ordinal);
        var merged = chosen.Select(section => Recorded(section.Section, section.Choice, written[section.Section].FirstOrDefault(), export, draft))
            .Where(section => section.Entries + section.Skipped > 0).ToArray();
        // A skipped link can be retried after its missing endpoint is restored; don't close a section that wrote no link.
        var recorded = merged.Where(section => section.Section != WorkspaceImportSections.OpportunityLedgerLinks || section.Entries > 0).ToArray();
        return new(
            recorded.Length == 0 ? [] : [.. plan.Events, new(_workspace, new WorkspaceExportMerged(_document.Fingerprint, recorded))], merged, plan.Warnings, NotMergedSections);
    }

    static WorkspaceMergedSection Recorded(string section, WorkspaceMergeChoice choice, WorkspaceImportSection? written, WorkspaceExport export, Draft draft) => section switch
    {
        // The builder counts every character it knows of, the workspace's own included. The rows handed over are what was written.
        WorkspaceImportSections.Characters => new(section, choice, export.AccountExports.Sum(account => account.Characters.Count())),
        // The builder counts the thresholds as an entry also when the workspace keeps its own.
        WorkspaceImportSections.DealPreferences when draft.KeepDealThresholds =>
            new(section, choice, Math.Max(0, (written?.Restored ?? 0) - 1), written?.Skipped ?? 0),
        _ => new(section, choice, written?.Restored ?? 0, written?.Skipped ?? 0)
    };

    static bool HasObservations(AccountExport account) =>
        account.Characters.Any() || account.Items is { Length: > 0 } || HasClientObservations(account) ||
        account.WorldBuffTimers is not null || account.LootLog is not null;

    static bool HasClientObservations(AccountExport account) => account.EventCalendar is not null || account.ApiCapabilities is not null;

    static AccountExport Emptied(AccountExport account) => account with
    {
        Characters = Array.Empty<ExportedCharacter>(), Items = null, LootLog = null, WorldBuffTimers = null, EventCalendar = null, ApiCapabilities = null
    };

    static bool Taken(RowState state, WorkspaceMergeChoice choice) => state == RowState.New ||
        (state == RowState.Conflicting && choice is WorkspaceMergeChoice.TakeIncoming or WorkspaceMergeChoice.Import);

    static string Shown(string text) => string.Concat(text.Where(character => !char.IsControl(character)).Take(60));

    // Names are the same when they read the same: case and spacing do not make a second entry.
    static string Normalised(string? name) =>
        string.Join(' ', (name ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    static long? Instant(DateTimeOffset? at) => at?.ToUnixTimeMilliseconds();

    static string Text(params object?[] parts) => JsonSerializer.Serialize(parts);

    static bool IsWorkspaceAlias(string alias) =>
        alias.Length == 42 && alias.StartsWith("workspace-", StringComparison.Ordinal) && alias.Skip(10).All(Uri.IsHexDigit);

    static void StripObservationTimes(JsonNode? node)
    {
        switch (node)
        {
            case JsonObject item:
                foreach (var name in item.Select(pair => pair.Key).Where(name =>
                    name.Equals("observedAt", StringComparison.OrdinalIgnoreCase) || name.Equals("lastObservedAt", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("capacityObservedAt", StringComparison.OrdinalIgnoreCase)).ToArray())
                    item.Remove(name);
                foreach (var child in item.Select(pair => pair.Value).ToArray()) StripObservationTimes(child);
                break;
            case JsonArray array:
                foreach (var child in array) StripObservationTimes(child);
                break;
        }
    }

    static List<Matched<T>> Match<T>(IEnumerable<T> incoming, IEnumerable<T> live, Func<T, Side, string> key, Func<T, Side, string> content, Side theirs, Side ours)
        where T : class
    {
        var held = live.Select(row => (Row: row, Key: key(row, ours), Content: content(row, ours))).ToArray();
        var paired = new bool[held.Length];
        var byContent = new Dictionary<string, Queue<int>>(StringComparer.Ordinal);
        var byKey = new Dictionary<string, Queue<int>>(StringComparer.Ordinal);
        for (var index = 0; index < held.Length; index++)
        {
            Enqueue(byContent, held[index].Key + Separator + held[index].Content, index);
            Enqueue(byKey, held[index].Key, index);
        }

        var rows = incoming.Select(row => (Row: row, Key: key(row, theirs), Content: content(row, theirs))).ToArray();
        var result = new Matched<T>?[rows.Length];
        // Equal rows pair off first, so a changed row never takes the partner of an unchanged one.
        for (var index = 0; index < rows.Length; index++)
        {
            if (!byContent.TryGetValue(rows[index].Key + Separator + rows[index].Content, out var same) || same.Count == 0) continue;
            var partner = same.Dequeue();
            paired[partner] = true;
            result[index] = new(rows[index].Row, RowState.Identical, held[partner].Row);
        }

        for (var index = 0; index < rows.Length; index++)
        {
            if (result[index] is not null) continue;
            var partner = Unpaired(byKey.GetValueOrDefault(rows[index].Key), paired) is { } found ? held[found].Row : null;
            result[index] = new(rows[index].Row, partner is null ? RowState.New : RowState.Conflicting, partner);
        }

        return [.. result.Select(row => row!)];

        // The next live row with the key that no equal row of the file took.
        static int? Unpaired(Queue<int>? sameKey, bool[] paired)
        {
            while (sameKey is { Count: > 0 })
            {
                var candidate = sameKey.Dequeue();
                if (paired[candidate]) continue;
                paired[candidate] = true;
                return candidate;
            }

            return null;
        }

        static void Enqueue(Dictionary<string, Queue<int>> index, string key, int value)
        {
            if (!index.TryGetValue(key, out var queue)) index[key] = queue = new();
            queue.Enqueue(value);
        }
    }

    // What the workspace holds plus what the file would add, against the section's cap. The preview and the merge
    // both ask this, so a choice the preview offers is never refused for the cap.
    static bool OverLimit(Part part) => part.Live + part.Growth > part.Cap;

    bool Held(Part part) => _ledger?.Holds(_document.Fingerprint, part.Section) ?? false;

    WorkspaceMergeChoice Suggested(Part part) => part switch
    {
        // A link or an archive mark takes a character off the roster, so it is never chosen for the player (ADR 0191).
        { Section: WorkspaceImportSections.CharacterIdentityDecisions } => WorkspaceMergeChoice.Skip,
        _ when part.Blocked || Held(part) || OverLimit(part) => WorkspaceMergeChoice.Skip,
        _ when part.Choices == _observed && part.New + part.Conflicting > 0 => WorkspaceMergeChoice.Import,
        _ when part.Choices == _entries && part.New > 0 => WorkspaceMergeChoice.AddNew,
        _ when (part.Choices == _settings || part.Choices == _guardedSettings) && part.New > 0 => WorkspaceMergeChoice.KeepCurrent,
        _ => WorkspaceMergeChoice.Skip
    };

    Dictionary<(string Alias, string Key), CharacterId> LiveCharacters()
    {
        var characters = new Dictionary<(string Alias, string Key), CharacterId>();
        foreach (var identity in _live.CharacterIdentities ?? [])
            characters.TryAdd((identity.AccountAlias.Value, identity.CharacterKey.Value), new CharacterId(identity.CharacterId));
        return characters;
    }

    Dictionary<CharacterId, (GameRuleset Ruleset, DateTimeOffset ObservedAt)> LiveCharacterScopes()
    {
        var scopes = new Dictionary<CharacterId, (GameRuleset Ruleset, DateTimeOffset ObservedAt)>();
        foreach (var account in _live.AccountExports)
        {
            foreach (var character in account.Characters)
            {
                if (_liveCharacters.TryGetValue((account.AccountAlias.Value, character.SourceCharacterKey.Value), out var id))
                    scopes.TryAdd(id, (character.Ruleset ?? account.Game.Ruleset, character.ObservedAt));
            }
        }

        return scopes;
    }

    string Observation(object row)
    {
        var node = JsonSerializer.SerializeToNode(row, row.GetType(), _json);
        StripObservationTimes(node);
        return node?.ToJsonString() ?? "null";
    }

    // For dated readings, age is evidence even when the values did not change.
    string CharacterObservation(ExportedCharacter row)
    {
        var content = Observation(row);
        if (row.Sections?.Companions is { } companions) content = Text(content, companions.ObservedAt?.UtcTicks);
        if (row.Sections?.Titles is { } titles) content = Text(content, titles.ObservedAt?.UtcTicks);
        if (row.Sections?.Toys is { } toys) content = Text(content, toys.ObservedAt?.UtcTicks);
        if (row.Sections?.PvpProgress is { } pvp) content = Text(content, pvp.ObservedAt.UtcTicks);
        if (row.Sections?.AddonCost is { } cost) content = Text(content, cost.ObservedAt.UtcTicks);
        if (row.Sections?.Bags is { Capacity: not null } bags) content = Text(content, bags.CapacityDate?.UtcTicks);
        if (row.Sections?.Bank is { Capacity: not null } bank) content = Text(content, bank.CapacityDate?.UtcTicks);
        if (row.Sections?.Mail is { Mails: not null } inbox) content = Text(content, inbox.InboxDate?.UtcTicks);
        if (row.Sections?.GuildBank is { Tabs: { } tabs } guildBank)
            content = Text(content, guildBank.ObservedAt.UtcTicks, tabs.Select(tab => tab?.ObservedAt.UtcTicks).ToArray());
        if (row.Sections?.ClientBuild is { HardcoreActive: not null } build) content = Text(content, build.ObservedAt?.UtcTicks);
        if (row.Sections?.TrainerVisits is { } trainers) content = Text(content, trainers.ObservedAt.UtcTicks);
        if (row.Sections?.ProfessionSkillLines is { } lines) content = Text(content, lines.ObservedAt.UtcTicks);
        if (row.Sections?.ItemSetProgress is { } itemSets && itemSets.IsValid())
            content = Text(content, itemSets.Sets.Select(set => set.ObservedAt.UtcTicks).ToArray());
        return row.Sections?.WeaponSkillLines is { } skills ? Text(content, skills.ObservedAt.UtcTicks) : content;
    }

    string Setting(object value) => JsonSerializer.Serialize(value, value.GetType(), _json);

    void Rows<T>(
        string section, WorkspaceMergeChoice[] choices, IEnumerable<T>? incoming, IEnumerable<T>? live, Func<T, Side, string> key, Func<T, Side, string> content,
        Action<Draft, T[]> write, int cap = int.MaxValue, Action<List<Matched<T>>>? matched = null, bool blocked = false, Func<T, bool>? capped = null)
        where T : class
    {
        if (incoming is null) return;
        var held = (live ?? []).ToArray();
        var rows = Match(incoming, held, key, content, _theirs, _ours);
        if (rows.Count == 0) return;
        matched?.Invoke(rows);
        // The cap counts every entry of the section, or only the kind of entry it is a cap for.
        capped ??= _ => true;
        _parts.Add(new(
            section, choices, rows.Count(row => row.State == RowState.New), rows.Count(row => row.State == RowState.Identical),
            rows.Count(row => row.State is RowState.Conflicting or RowState.Shadowed), held.Count(capped),
            rows.Count(row => row.State == RowState.New && capped(row.Row)), cap, blocked,
            (draft, choice) => write(draft, [.. rows.Where(row => Taken(row.State, choice)).Select(row => row.Row)])));
    }

    // Where an entry for one of the file's characters is recorded in the workspace. A character the workspace linked
    // into another (ADR 0160) stands for the kept character, as every character lookup of the builder does.
    Landing Lands(Guid character)
    {
        if (!_fileIdentities.TryGetValue(character, out var identity)) return new Landing("?" + character.ToString("N"), false, null);
        var direct = _liveCharacters.TryGetValue((identity.AccountAlias.Value, identity.CharacterKey.Value), out var held)
            ? held : CharacterId.For(_workspace, identity.AccountAlias, identity.CharacterKey);
        var kept = _route(direct);
        return kept == direct
            ? new Landing(identity.AccountAlias.Value + Separator + identity.CharacterKey.Value, false, held?.Value)
            : new Landing(_ours.Who(kept.Value)!, true, kept.Value);
    }

    // Entries that belong to a character, one per character and detail. They are matched on the character they land
    // on in the workspace. When two rows of the file land on one character, because the workspace linked one of them
    // into the other, the kept character's own row stands and the other is shown as differing and never recorded.
    void Placed<T>(
        string section, WorkspaceMergeChoice[] choices, T[]? incoming, T[]? live, Func<T, Guid> character, Func<T, string> detail, Func<T, string> content,
        Action<Draft, T[]> write, int cap = int.MaxValue, bool skipRouted = false)
        where T : class
    {
        if (incoming is null) return;
        string Key(T row, Side side) => (ReferenceEquals(side, _theirs) ? Lands(character(row)).Name : side.Who(character(row))) + Separator + detail(row);
        var shadowed = Shadowed(incoming, row => Key(row, _theirs), row => Lands(character(row)).Routed);
        Rows(section, choices, incoming.Where(row => !shadowed.Contains(row)), live, Key, (row, _) => content(row), write, cap,
            rows =>
            {
                // A row for an archived character (or a linked-away one when routing is disallowed) is shown as differing.
                Differing(rows, row => Lands(character(row)) is var landing &&
                    ((skipRouted && landing.Routed) || (landing.LiveId is { } landed && _archivedHere.Contains(landed))));
                rows.AddRange(incoming.Where(shadowed.Contains).Select(row => new Matched<T>(row, RowState.Shadowed, null)));
            });
    }

    // The rows of the file that another row stands instead of: of two rows with one key, the one that is the kept
    // character's own stands, and otherwise the first.
    static HashSet<T> Shadowed<T>(T[] incoming, Func<T, string> key, Func<T, bool> routed)
        where T : class
    {
        var standing = new Dictionary<string, T>(StringComparer.Ordinal);
        var shadowed = new HashSet<T>(ReferenceEqualityComparer.Instance);
        foreach (var row in incoming)
        {
            var at = key(row);
            if (!standing.TryGetValue(at, out var first)) standing[at] = row;
            else if (routed(first) && !routed(row)) shadowed.Add(Replace(standing, at, row));
            else shadowed.Add(row);
        }

        return shadowed;

        static T Replace(Dictionary<string, T> standing, string at, T row)
        {
            var replaced = standing[at];
            standing[at] = row;
            return replaced;
        }
    }

    // New rows the builder will not record are shown as differing from the workspace, so the preview does not count
    // them as entries a merge adds.
    static void Differing<T>(List<Matched<T>> rows, Func<T, bool> leftOut)
        where T : class
    {
        for (var index = 0; index < rows.Count; index++)
        {
            if (rows[index].State == RowState.New && leftOut(rows[index].Row)) rows[index] = rows[index] with { State = RowState.Conflicting };
        }
    }

    // One entry for the whole workspace: new when the workspace never set it.
    void One<T>(string section, WorkspaceMergeChoice[] choices, T? incoming, T? live, Func<T, object> compared, Action<Draft, T> write)
        where T : class =>
        Rows(section, choices, incoming is null ? null : new[] { incoming }, live is null ? [] : new[] { live }, (_, _) => string.Empty,
            (row, _) => Setting(compared(row)), (draft, taken) => write(draft, taken[0]));

    void Compare()
    {
        foreach (var translator in _document.Translators)
        {
            if (!_file.FeatureSections.TryGetValue(translator.Name, out var file)) continue;
            var incoming = translator.Preview(file);
            var live = _live.FeatureSections.TryGetValue(translator.Name, out var held) ? translator.Preview(held) : [];
            void Write(Draft draft, BackupEntry[] taken) => draft.Export.FeatureSections[translator.Name] = translator.Merge(taken);
            if (incoming.All(row => row.Character.HasValue))
                Placed(translator.Name, _entries, incoming, live, row => row.Character!.Value, row => row.Key,
                    row => row.Content, Write, translator.MaximumEntries, skipRouted: true);
            else
                Rows(translator.Name, _entries, incoming, live, (row, _) => row.Key, (row, _) => row.Content, Write, translator.MaximumEntries);
        }
        CompareObserved();
        CompareClientObservations();
        CompareObservationLogs();
        CompareEntries();
        CompareGoals();
        ComparePreferences();
        ComparePlayerEntries();
        CompareGdkpCash();
        CompareCombatLogs();
        CompareFarmRoutes();
        Rows(WorkspaceImportSections.EncounterPrepNotes, _entries, _file.EncounterPrepNotes, _live.EncounterPrepNotes,
            (note, _) => note.Key.Trimmed().Id(), (note, _) => note.Trimmed().Text,
            (draft, taken) => draft.Export = draft.Export with { EncounterPrepNotes = taken }, EncounterPrepBook.MaximumEntries);
        CompareAddonSetupVault();
        Rows(WorkspaceImportSections.ReputationTurnIns, _entries, _file.ReputationTurnIns, _live.ReputationTurnIns,
            (recipe, _) => recipe.FactionId.ToString(CultureInfo.InvariantCulture), (recipe, _) => Setting(recipe.Trimmed()),
            (draft, taken) => draft.Export = draft.Export with { ReputationTurnIns = taken }, TurnInRecipeBook.MaximumEntries);
        CompareFarmSessions();
        CompareOpportunityPlans();
        CompareOpportunityLedgerLinks();
        Rows(WorkspaceImportSections.PrepWindows, _entries, _file.PrepWindows, _live.PrepWindows,
            (window, _) => window.Id.ToString("N"), (window, _) => Setting(window.Details.Normalized(window.Details.Calendar)),
            (draft, taken) => draft.Export = draft.Export with { PrepWindows = taken }, PrepWindowBook.MaximumWindows);
        Placed(WorkspaceImportSections.SoftReserves, _entries, _file.SoftReserves, _live.SoftReserves,
            reserve => reserve.Details.Key.OwnerId.Value,
            reserve => Setting(reserve.Details.Key.Identity() with { OwnerId = CharacterId.NotSet }),
            reserve => Setting(reserve with { Details = reserve.Details.Normalized() with
                { Key = reserve.Details.Key.Identity() with { OwnerId = CharacterId.NotSet } } }),
            (draft, taken) => draft.Export = draft.Export with { SoftReserves = taken }, SoftReserveBook.MaximumEntries);
        Placed(WorkspaceImportSections.GuildPoints, _entries, _file.GuildPoints, _live.GuildPoints,
            row => row.Balance.OwnerId.Value,
            row => Setting(new { Guild = row.Balance.GuildKey(), row.Balance.Kind, Value = row.Balance.Value.Value.ToString("G29", CultureInfo.InvariantCulture), Time = row.TypedAt.UtcTicks }),
            _ => string.Empty, (draft, taken) => draft.Export = draft.Export with { GuildPoints = taken }, GuildPointsBook.MaximumEntries);
        ComparePlaceNotes();
        CompareIdentityDecisions();
    }

    void CompareOpportunityPlans()
    {
        if (_file.OpportunityPlans is not { Length: > 0 } incoming) return;
        var live = (_live.OpportunityPlans ?? []).Select(plan => plan.CandidateKey).ToHashSet(StringComparer.Ordinal);
        var additions = incoming.Where(plan => plan is null || !live.Contains(plan.CandidateKey)).ToArray();
        // A candidate already adopted in the target cannot be adopted again, even if the file's state differs.
        _parts.Add(new(WorkspaceImportSections.OpportunityPlans, _entries, additions.Length, incoming.Length - additions.Length, 0,
            live.Count, additions.Length, PlanInputs.MaxPlans, false,
            (draft, _) => draft.Export = draft.Export with { OpportunityPlans = additions }));
    }

    static async Task<OpportunityLinkTargets> ReadOpportunityLinkTargets(WorkspaceId workspace, WorkspaceImportDocument document, IReadModels models,
        FarmSessionBackupIndex? farmSessions, CancellationToken cancellationToken)
    {
        var lines = await LedgerStatement.ReadLines(workspace, models, cancellationToken);
        var plans = await OpportunityPlans.Read(workspace, models).WaitAsync(cancellationToken);
        var portable = (farmSessions?.Entries ?? []).ToDictionary(entry => entry.StreamId, entry => entry.SessionId);
        var eligible = lines.Where(OpportunityLedgerCash.CanAttribute).ToArray();
        var cash = eligible.Select(line => line.Key).ToHashSet(StringComparer.Ordinal);
        var claims = plans.SelectMany(plan => plan.LedgerEntryIds.Select(key => (Key: key, plan.CandidateKey)))
            .DistinctBy(claim => claim.Key).ToDictionary(claim => claim.Key, claim => claim.CandidateKey, StringComparer.Ordinal);
        var targets = new OpportunityLinkTargets(cash, claims, new(StringComparer.Ordinal));
        if (document.Export.FarmSessions is { Length: > 0 } sessions) targets.MatchFarmCash(sessions, eligible, portable);
        foreach (var row in document.Export.GdkpCash ?? [])
        {
            var source = CashFlowKeys.Gdkp(row.Id);
            var target = CashFlowKeys.Gdkp(WorkspaceImportPlan.ImportedGdkpId(workspace, document.Fingerprint, row.Id));
            if (cash.Contains(target) && !cash.Contains(source)) targets.Aliases.TryAdd(source, target);
        }
        return targets;
    }

    void CompareOpportunityLedgerLinks()
    {
        if (_file.OpportunityLedgerLinks is not { Length: > 0 } incoming) return;
        var compared = incoming.Select(row => (Row: row, Owner: Owner(row))).ToArray();
        var available = compared.Where(pair => pair.Owner is null).Select(pair => pair.Row).ToArray();
        var identical = compared.Count(pair => pair.Owner == pair.Row.CandidateKey);
        _parts.Add(new(WorkspaceImportSections.OpportunityLedgerLinks, _entries, available.Length, identical,
            incoming.Length - available.Length - identical, _opportunityLinks.Claimed.Count, available.Length, WorkspaceImportLimits.MaxEvents,
            false, (draft, _) => draft.Export = draft.Export with { OpportunityLedgerLinks = available }));

        string? Owner(OpportunityLedgerLinkExport row) => _opportunityLinks.ExistingCash(row.LedgerEntryId) is { } target
            ? _opportunityLinks.Claimed.GetValueOrDefault(target) : null;
    }

    void CompareAddonSetupVault()
    {
        if (_file.AddonSetupVault is not { Length: > 0 } incoming) return;
        var live = (_live.AddonSetupVault ?? []).ToDictionary(entry => entry.Id);
        var additions = incoming.Where(entry => !live.ContainsKey(entry.Id)).ToArray();
        // Existing IDs are conflicts: merge is add-only and never compares opaque strings.
        var fitsBytes = live.Values.Sum(entry => entry.Details.ByteCount) + additions.Sum(entry => entry.Details.ByteCount) <= AddonSetupDetails.MaximumVaultBytes;
        _parts.Add(new(WorkspaceImportSections.AddonSetupVault, _entries, additions.Length, 0, incoming.Length - additions.Length,
            live.Count, additions.Length, AddonSetupDetails.MaximumEntries, _contents.IsDemo || !fitsBytes,
            (draft, _) => draft.Export = draft.Export with { AddonSetupVault = additions }));
    }

    void CompareFarmRoutes()
    {
        if (_file.FarmRoutes is not { Length: > 0 } incoming) return;
        var live = (_live.FarmRoutes ?? []).ToDictionary(route => route.Id);
        var heldVersions = live.Values.SelectMany(route => route.Versions).Select(version => version.Id).ToHashSet();
        var added = incoming.Where(route => !live.ContainsKey(route.Id) && !route.Versions.Any(version => heldVersions.Contains(version.Id))).ToArray();
        var same = incoming.Count(route => live.TryGetValue(route.Id, out var held) && FarmRouteBackup.SameHistory(route, held));
        _parts.Add(new(WorkspaceImportSections.FarmRoutes, _entries, added.Length, same, incoming.Length - added.Length - same,
            live.Values.Sum(route => route.Versions.Length), added.Sum(route => route.Versions.Length),
            AuthoredFarmRouteBook.MaximumTotalVersions, _contents.IsDemo,
            (draft, _) => draft.Export = draft.Export with { FarmRoutes = added }));
    }

    void CompareFarmSessions()
    {
        if (_file.FarmSessions is not { Length: > 0 } sessions) return;
        var candidates = sessions.Where(session => !_farmSessions.PortableIds.Contains(session.Id))
            .Select(session => (Session: session, Stream: FarmSessionBackupKeys.StreamFor(_workspace, session, FarmSessionOwner(session.CharacterId)).Value))
            .Where(candidate => !_farmSessions.StreamIds.Contains(candidate.Stream)).ToArray();
        var added = candidates.Select(candidate => candidate.Stream).Distinct().Count();
        _parts.Add(new(WorkspaceImportSections.FarmSessions, _entries, added, sessions.Length - added, 0,
            _farmSessions.OwnedCount, added, WorkspaceImportLimits.MaxFarmSessions, false,
            // Keep all candidates until the builder knows which owner entries the chosen merge actually records.
            (draft, _) => draft.Export = draft.Export with { FarmSessions = [.. candidates.Select(candidate => candidate.Session)] }));
    }

    CharacterId? FarmSessionOwner(Guid character)
    {
        var landing = Lands(character);
        if (landing.Routed || !_fileIdentities.TryGetValue(character, out var identity)) return null;
        return landing.LiveId is { } id ? new(id) : CharacterId.For(_workspace, identity.AccountAlias, identity.CharacterKey);
    }

    void ComparePlaceNotes()
    {
        static string? Coordinate(decimal? value) => value?.ToString("G29", System.Globalization.CultureInfo.InvariantCulture);
        static string Key(PlaceNoteExport note, Side side)
        {
            var details = note.Details.Normalized();
            var attachment = details.Attachment;
            return Text(Normalised(details.Zone.Value), Coordinate(details.X?.Value), Coordinate(details.Y?.Value), attachment?.Kind,
                attachment?.GoalId is { } goal ? side.Path(goal) : Normalised(attachment?.Key));
        }

        var ids = (_live.PlaceNotes ?? []).Select(note => note.Id).ToHashSet();
        Rows(WorkspaceImportSections.PlaceNotes, _entries, _file.PlaceNotes, _live.PlaceNotes, Key,
            (note, _) => note.Details.Note.Value.Trim(),
            (draft, taken) => draft.Export = draft.Export with { PlaceNotes = taken }, PlaceNoteBook.MaximumNotes,
            rows =>
            {
                for (var index = 0; index < rows.Count; index++)
                {
                    var row = rows[index];
                    var importedId = WorkspaceImportPlan.PlaceNoteFor(_workspace, _document.Fingerprint + row.Row.Id.ToString("N"));
                    if (row.State != RowState.Identical && ids.Contains(importedId.Value)) rows[index] = row with { State = RowState.Shadowed };
                }
            });
    }

    void CompareClientObservations()
    {
        var held = _contents.ClientObservations ?? WorkspaceClientObservations.Empty;
        var calendar = _file.AccountExports.SelectMany(account => account.EventCalendar?.Rows ?? []).DistinctBy(row => row.Key);
        Rows(WorkspaceImportSections.EventCalendar, _entries, calendar, held.Calendar,
            (row, _) => Text(row.Key.Day, row.Kind, row.Title, row.ReportedEndAt.ToUniversalTime()), (_, _) => string.Empty,
            (draft, rows) => AddPage(draft, new(ExportedEventCalendar.CurrentVersion, rows), null), ExportedEventCalendar.MaximumRows);

        var capabilities = _file.AccountExports.SelectMany(account => account.ApiCapabilities?.Rows ?? []).GroupBy(row => row.Key)
            .Select(rows => rows.Aggregate((first, next) => first.With(next)));
        var intervals = held.Capabilities.ToDictionary(row => row.Key);
        Rows(WorkspaceImportSections.ApiCapabilities, _observed, capabilities, held.Capabilities,
            (row, _) => Text(row.Group, row.State), (row, _) =>
                intervals.TryGetValue(row.Key, out var old) && !row.Extends(old) ? string.Empty : Text(row.FirstSeenAt, row.LastSeenAt),
            (draft, rows) => AddPage(draft, null, new(ExportedApiCapabilities.CurrentVersion, rows)));

        void AddPage(Draft draft, ExportedEventCalendar? sightings, ExportedApiCapabilities? probe)
        {
            var accounts = draft.Export.AccountExports;
            var at = Array.FindIndex(accounts, HasClientObservations);
            if (at >= 0)
            {
                var page = accounts[at];
                accounts[at] = page with { EventCalendar = sightings ?? page.EventCalendar, ApiCapabilities = probe ?? page.ApiCapabilities };
                return;
            }
            var source = _file.AccountExports.First(HasClientObservations);
            draft.Export = draft.Export with
            {
                AccountExports = [.. accounts, Emptied(source) with
                {
                    BatchId = $"client-observations:{source.BatchId}",
                    Source = source.Source with { Id = AccountExport.WorkspaceSnapshotSource },
                    EventCalendar = sightings,
                    ApiCapabilities = probe
                }]
            };
        }
    }

    void CompareObservationLogs()
    {
        static IEnumerable<TimerRow> Timers(WorkspaceExport export) => export.AccountExports.SelectMany((account, index) =>
            (account.WorldBuffTimers?.Events ?? []).Select(timer => new TimerRow(index, account.AccountAlias, timer with
            {
                Source = account.Source.Id?.Value == AccountExport.WorkspaceSnapshotSource ? timer.Source ?? account.Source.Id : account.Source.Id
            })));
        static (AccountAlias, SourceName?, string) TimerKey(TimerRow row) => (row.Alias, row.Timer.Source, row.Timer.RecordId);

        var live = Timers(_live).DistinctBy(TimerKey).ToArray();
        var incoming = Timers(_file).DistinctBy(TimerKey).ToArray();
        Rows(WorkspaceImportSections.WorldBuffTimers, _entries, incoming, live,
            (row, _) => Text(row.Alias.Value, row.Timer.Source?.Value, row.Timer.RecordId), (row, _) => Setting(row.Timer),
            (draft, taken) =>
            {
                foreach (var group in taken.GroupBy(row => row.Account))
                {
                    var page = draft.Export.AccountExports[group.Key];
                    draft.Export.AccountExports[group.Key] = page with { WorldBuffTimers = new([.. group.Select(row => row.Timer)]) };
                }
            });

        // The existing reducer evicts old timers at this cap. Refuse the whole section rather than losing any on merge.
        if (incoming.Length > 0)
        {
            var keys = live.Select(TimerKey).ToHashSet();
            var held = live.ToLookup(row => row.Alias);
            var largest = incoming.Where(row => !keys.Contains(TimerKey(row))).GroupBy(row => row.Alias)
                .Select(group => (Live: held[group.Key].Count(), Growth: group.Count()))
                .OrderByDescending(account => account.Live + account.Growth).FirstOrDefault();
            _parts[^1] = _parts[^1] with { Live = largest.Live, Growth = largest.Growth, Cap = ExportedWorldBuffTimers.MaximumEvents };
        }

        static IEnumerable<LootRow> Loot(WorkspaceExport export) => export.AccountExports.SelectMany((account, index) =>
            (account.LootLog?.Windows ?? []).Select(window => new LootRow(index, window))).DistinctBy(row => row.Window.RecordId, StringComparer.Ordinal);
        var indexed = (_contents.LootWindowIds ?? []).ToHashSet();
        Rows(WorkspaceImportSections.LootLog, _entries, Loot(_file), Loot(_live), (row, _) => row.Window.RecordId,
            (row, _) => Setting(row.Window), (draft, taken) =>
            {
                foreach (var group in taken.GroupBy(row => row.Account))
                {
                    var page = draft.Export.AccountExports[group.Key];
                    draft.Export.AccountExports[group.Key] = page with { LootLog = new(LootLogExport.CurrentVersion, [.. group.Select(row => row.Window)]) };
                }
            }, matched: rows => Differing(rows, row => indexed.Contains(LootWindowId.For(_workspace, row.Window.RecordId).Value)));
    }

    sealed record TimerRow(int Account, AccountAlias Alias, ObservedWorldBuffTimer Timer);

    sealed record LootRow(int Account, LootWindowObservation Window);

    void CompareObserved()
    {
        static IEnumerable<CharacterRow> Characters(WorkspaceExport export) => export.AccountExports.SelectMany((account, index) =>
            account.Characters.Select(character => new CharacterRow(index, account.AccountAlias.Value, character, character.Ruleset ?? account.Game.Ruleset)));
        static string CharacterKey(CharacterRow row) => row.Alias + Separator + row.Character.SourceCharacterKey.Value;
        static IEnumerable<ItemRow> Items(WorkspaceExport export) => export.AccountExports.SelectMany((account, index) =>
            (account.Items ?? []).Select(item => new ItemRow(index, item)));

        // A character without an account alias is exported under a stand-in alias that names its workspace, and the
        // account importer would make a second character of it. Characters are then not merged at all.
        var standIn = $"workspace-{_workspace.Value:N}";
        var liveUnplaced = (_live.CharacterIdentities ?? []).Count(identity => identity.AccountAlias.Value == standIn ||
            CharacterId.For(_workspace, identity.AccountAlias, identity.CharacterKey).Value != identity.CharacterId);
        var file = Characters(_file).ToArray();
        var live = Characters(_live).ToArray();
        var liveByKey = live.ToLookup(CharacterKey, StringComparer.Ordinal);
        var fileUnplaced = file.Count(row => IsWorkspaceAlias(row.Alias));
        var mismatched = file.Count(row => liveByKey[CharacterKey(row)].Any(held => HasDifferentScope(row, held)));
        if (file.Length > 0)
        {
            if (liveUnplaced > 0) _warnings.Add(new(WorkspaceMergeWarnings.LiveCharacterWithoutAccount, liveUnplaced));
            if (fileUnplaced > 0) _warnings.Add(new(WorkspaceMergeWarnings.FileCharacterWithoutAccount, fileUnplaced));
        }

        if (mismatched > 0) _warnings.Add(new(WorkspaceMergeWarnings.RulesetMismatch, mismatched));

        Rows(WorkspaceImportSections.Characters, _observed, file, live,
            (row, _) => CharacterKey(row), (row, _) => CharacterObservation(row.Character),
            (draft, taken) => Accounts(draft, taken, row => row.Account, (account, rows) => account with { Characters = rows.Select(row => row.Character).ToArray() }),
            WorkspaceImportLimits.MaxCharacters, blocked: liveUnplaced + fileUnplaced > 0 || mismatched > 0);
        Rows(WorkspaceImportSections.ItemCatalog, _observed, Items(_file), Items(_live),
            (row, _) => row.Item.ItemId.ToString(System.Globalization.CultureInfo.InvariantCulture), (row, _) => Observation(row.Item),
            (draft, taken) => Accounts(draft, taken, row => row.Account, (account, rows) => account with { Items = [.. rows.Select(row => row.Item)] }));

        static void Accounts<T>(Draft draft, T[] taken, Func<T, int> account, Func<AccountExport, T[], AccountExport> put)
        {
            var byAccount = taken.ToLookup(account);
            draft.Export = draft.Export with
            {
                AccountExports = [.. draft.Export.AccountExports.Select((export, index) => byAccount.Contains(index) ? put(export, [.. byAccount[index]]) : export)]
            };
        }
    }

    void CompareEntries()
    {
        Rows(WorkspaceImportSections.DropTargets, _entries, _file.DropTargets, _live.DropTargets,
            (target, _) => Normalised(target.Name),
            (target, side) => Text(target.ItemId, target.Name.Trim(), target.Basis, target.InstanceName, target.RouteId, target.Area, target.EstimatedChance,
                Instant(target.CountFrom),
                target.ManualAttempts.GroupBy(attempt => side.Who(attempt.CharacterId) ?? string.Empty).OrderBy(by => by.Key, StringComparer.Ordinal)
                    .Select(by => new object[] { by.Key, by.Sum(attempt => (long)attempt.Count) }).ToArray(),
                target.ManuallyObtainedAt is not null, side.Who(target.ManuallyObtainedBy)),
            (draft, taken) => draft.Export = draft.Export with { DropTargets = taken }, WorkspaceImportLimits.MaxDropTargets);

        // One entry per character and addon, as a gear set import replaces one addon's sets of one character.
        static IEnumerable<GearRow>? Gear(WorkspaceExport export) => export.GearSets?.SelectMany(owner =>
            owner.Sets.GroupBy(set => set.Source).Select(source => new GearRow(owner, source.Key, [.. source])));
        Rows(WorkspaceImportSections.GearSets, _settings, Gear(_file), Gear(_live),
            (row, _) => row.Owner.CharacterKey.Value + Separator + (int)row.Source,
            (row, _) => Text(row.Sets.OrderBy(set => set.Name, StringComparer.Ordinal)
                .Select(set => new object[] { set.Name, set.Slots.OrderBy(slot => slot.Slot).Select(slot => new object?[] { slot.Slot, slot.ItemId }).ToArray() }).ToArray()),
            (draft, taken) => draft.Export = draft.Export with
            {
                GearSets = [.. taken.GroupBy(row => row.Owner).Select(owner => owner.Key with { Sets = [.. owner.SelectMany(row => row.Sets)] })]
            });

        Rows(WorkspaceImportSections.RestockProfiles, _settings, _file.RestockProfiles, _live.RestockProfiles,
            (profile, side) => side.Who(profile.CharacterId)!,
            (profile, _) => Text(profile.Items.OrderBy(item => item.ItemId).Select(item => new object?[] { item.ItemId, item.ItemName, item.TargetQuantity, item.Note }).ToArray()),
            (draft, taken) => draft.Export = draft.Export with { RestockProfiles = taken });

        Rows(WorkspaceImportSections.MailRoutingRules, _entries, _file.MailRoutingRules, _live.MailRoutingRules,
            (rule, _) => Normalised(rule.Name),
            (rule, side) => Text(rule.Name.Trim(), rule.Match, rule.ItemIds.Order().ToArray(), rule.PlanId, side.Who(rule.DestinationId), rule.KeepOnSource, rule.Priority),
            (draft, taken) => draft.Export = draft.Export with { MailRoutingRules = taken }, MailRoutingLimits.MaxRulesPerWorkspace);

        // Thresholds are one entry; every excluded item is an entry of its own, which the workspace has or has not.
        static IEnumerable<Entry>? Deals(DealPreferencesExport? deals) => deals is null ? null :
            [new("thresholds", deals.Thresholds), .. deals.ExcludedItemIds.Select(itemId => new Entry("item", itemId))];
        Rows(WorkspaceImportSections.DealPreferences, _settings, Deals(_file.DealPreferences), Deals(_live.DealPreferences),
            (entry, _) => entry.Kind == "item" ? Setting(entry.Value) : entry.Kind, (entry, _) => Setting(entry.Value),
            (draft, taken) =>
            {
                draft.KeepDealThresholds = !taken.Any(entry => entry.Kind == "thresholds");
                draft.Export = draft.Export with
                {
                    DealPreferences = new(_file.DealPreferences!.Thresholds, [.. taken.Where(entry => entry.Kind == "item").Select(entry => (int)entry.Value)])
                };
            }, Market.Deals.Preferences.DealPreferences.MaximumExcludedItems + 1);

        Rows(WorkspaceImportSections.BuyRules, _settings, _file.BuyRules, _live.BuyRules,
            (rule, _) => rule.Scope.Key("buy"), (rule, _) => Setting(rule),
            (draft, taken) => draft.Export = draft.Export with { BuyRules = taken }, BuyRule.MaximumRules);

        One(WorkspaceImportSections.NotificationDelivery, _guardedSettings, _file.NotificationDelivery, _live.NotificationDelivery, delivery => delivery,
            (draft, delivery) => draft.Export = draft.Export with { NotificationDelivery = delivery });
    }

    void CompareGoals()
    {
        Rows(WorkspaceImportSections.GoldGoals, _entries, _file.GoldGoals, _live.GoldGoals,
            (goal, _) => Normalised(goal.Name),
            (goal, side) => Text(goal.Name.Trim(), goal.TargetCopper, side.Who(goal.CharacterId), Instant(goal.Deadline), goal.PaceWindowDays, goal.DailyMinutes),
            (draft, taken) =>
            {
                draft.GoldGoalsAdded = true;
                draft.Export = draft.Export with { GoldGoals = taken };
            },
            GoldGoalBook.MaximumGoals,
            rows =>
            {
                foreach (var row in rows)
                {
                    if (row.Live is null) _newGoldGoals.Add(row.Row.Id);
                    else _heldGoldGoals[row.Row.Id] = new(row.Live.Id);
                }
            });

        Rows(WorkspaceImportSections.CollectionGoals, _entries, _file.CollectionGoals, _live.CollectionGoals,
            (goal, _) => Text(goal.Kind, goal.CollectibleId),
            (goal, _) => Text(goal.BlockMinutes, goal.SharedRun, goal.ManuallyAcquiredAt is not null),
            (draft, taken) => draft.Export = draft.Export with { CollectionGoals = taken }, WorkspaceImportLimits.MaxCollectionGoals);

        Rows(WorkspaceImportSections.ReputationGoals, _settings, _file.ReputationGoals, _live.ReputationGoals,
            (goal, side) => Text(side.Who(goal.CharacterId), goal.Faction), (goal, _) => Text(goal.Target),
            (draft, taken) => draft.Export = draft.Export with { ReputationGoals = taken }, WorkspaceImportLimits.MaxReputationGoals);

        Rows(WorkspaceImportSections.GearUpgradeGoals, _settings, _file.GearUpgradeGoals, _live.GearUpgradeGoals,
            (goal, side) => Text(side.Who(goal.CharacterId), goal.Slot), (goal, _) => Text(goal.ItemId, goal.PathKey),
            (draft, taken) => draft.Export = draft.Export with { GearUpgradeGoals = taken }, WorkspaceImportLimits.MaxGearUpgradeGoals);

        Placed(WorkspaceImportSections.ProfessionSpecializations, _settings, _file.ProfessionSpecializations, _live.ProfessionSpecializations,
            row => row.CharacterId, _ => string.Empty, row => Text(row.CanonicalEntries()),
            (draft, taken) => draft.Export = draft.Export with { ProfessionSpecializations = taken }, WorkspaceImportLimits.MaxCharacters);

        Placed(WorkspaceImportSections.TalentPlans, _entries, _file.TalentPlans, _live.TalentPlans,
            row => row.CharacterId, _ => string.Empty, row => Text(row.CanonicalBuilds(), row.TargetBuildId),
            (draft, taken) => draft.Export = draft.Export with { TalentPlans = taken }, WorkspaceImportLimits.MaxCharacters);

        Placed(WorkspaceImportSections.RosterPlans, _entries, _file.RosterPlans, _live.RosterPlans,
            row => row.CharacterId, _ => string.Empty, row => Text(row.Plan.Canonical()),
            (draft, taken) => draft.Export = draft.Export with { RosterPlans = taken }, WorkspaceImportLimits.MaxCharacters, skipRouted: true);

        // A goal of the tree is the same goal when it has the same name under the same chain of parents. The whole
        // file tree is handed on: the builder leaves the goals the workspace holds as they are and links new ones to them.
        Rows(WorkspaceImportSections.AccountGoals, _entries, _file.AccountGoals, _live.AccountGoals,
            (goal, side) => side.Path(goal.Id),
            (goal, side) => Text(
                Setting(goal.Target with { GoldGoalId = null }), goal.Target.GoldGoalId is { } gold ? side.GoldGoal(gold) : null,
                goal.Owners.Select(owner => side.Who(owner)).Order(StringComparer.Ordinal).ToArray(), Instant(goal.Deadline),
                goal.DependsOn.Select(side.Path).Order(StringComparer.Ordinal).ToArray(), goal.MarkedDoneAt is not null),
            (draft, _) => draft.Export = draft.Export with { AccountGoals = _file.AccountGoals }, GoalTree.MaximumGoals,
            rows =>
            {
                foreach (var row in rows.Where(row => row.Live is not null)) _heldAccountGoals[row.Row.Id] = new(row.Live!.Id);
            });
    }

    void ComparePreferences()
    {
        Rows(WorkspaceImportSections.Reminders, _entries, _file.Reminders, _live.Reminders,
            (reminder, side) => Text(Normalised(reminder.Text), side.Who(reminder.CharacterId)),
            (reminder, _) => Text(reminder.Text.Trim(), Instant(reminder.DueAt), Instant(reminder.SnoozedUntil)),
            (draft, taken) => draft.Export = draft.Export with { Reminders = taken }, WorkspaceImportLimits.MaxReminders);

        // Thresholds and auction assumptions are separate entries; every keep item is an entry of its own.
        static IEnumerable<Entry>? Sell(SellPreferencesExport? sell) => sell is null ? null :
            [.. sell.Thresholds is { } thresholds ? new[] { new Entry("thresholds", thresholds) } : Array.Empty<Entry>(),
                .. sell.AuctionAssumptions is { } assumptions ? new[] { new Entry("auction-assumptions", assumptions) } : Array.Empty<Entry>(),
                .. sell.KeepItemIds.Select(itemId => new Entry("item", itemId))];
        Rows(WorkspaceImportSections.SellPreferences, _settings, Sell(_file.SellPreferences), Sell(_live.SellPreferences),
            (entry, _) => entry.Kind == "item" ? Setting(entry.Value) : entry.Kind, (entry, _) => Setting(entry.Value),
            (draft, taken) => draft.Export = draft.Export with
            {
                SellPreferences = new(
                    taken.Any(entry => entry.Kind == "thresholds") ? _file.SellPreferences!.Thresholds : null,
                    [.. taken.Where(entry => entry.Kind == "item").Select(entry => (int)entry.Value)],
                    taken.Any(entry => entry.Kind == "auction-assumptions") ? _file.SellPreferences!.AuctionAssumptions : null)
            }, WorkspaceImportLimits.MaxSellKeepItems + 2);

        Rows(WorkspaceImportSections.PostingRules, _settings, _file.SellPreferences?.PostingRules, _live.SellPreferences?.PostingRules,
            (rule, _) => rule.Scope.Key(), (rule, _) => Setting(rule), (draft, taken) =>
            {
                if (taken.Length == 0) return;
                var sell = draft.Export.SellPreferences ?? new SellPreferencesExport(null, []);
                draft.Export = draft.Export with { SellPreferences = sell with { PostingRules = taken } };
            }, PostingRule.MaximumRules);

        Rows(WorkspaceImportSections.WatchlistGroups, _entries, _file.WatchlistGroups, _live.WatchlistGroups,
            (group, _) => group.Id.ToString("N"), (group, _) => group.Name,
            (draft, taken) => draft.Export = draft.Export with { WatchlistGroups = taken }, WatchlistGroups.MaximumGroups);

        Rows(WorkspaceImportSections.Watchlist, _entries, _file.Watchlist, _live.Watchlist,
            (entry, _) => Text(entry.MarketKey, entry.ItemId), (entry, _) => Text(entry.AlertBelowCopper, entry.AlertAboveCopper,
                entry.Organization is { } organization ? Setting(organization.Canonical()) : null),
            (draft, taken) => draft.Export = draft.Export with { Watchlist = taken }, WorkspaceImportLimits.MaxWatchlistEntries);

        One(WorkspaceImportSections.PriceSourcePreferences, _settings, _file.PriceSourcePreferences, _live.PriceSourcePreferences, sources => sources,
            (draft, sources) => draft.Export = draft.Export with { PriceSourcePreferences = sources });
        One(WorkspaceImportSections.PlanningPreferences, _guardedSettings, _file.PlanningPreferences, _live.PlanningPreferences, planning => planning with { SetAt = default },
            (draft, planning) => draft.Export = draft.Export with { PlanningPreferences = planning });

        Rows(WorkspaceImportSections.LevelingPreferences, _settings, _file.LevelingPreferences, _live.LevelingPreferences,
            (preference, side) => side.Who(preference.CharacterId)!,
            (preference, _) => Text(preference.Style, preference.AvoidPvp, preference.Solo, preference.Horizon),
            (draft, taken) => draft.Export = draft.Export with { LevelingPreferences = taken });

        One(WorkspaceImportSections.AccessibilityPreferences, _guardedSettings, _file.AccessibilityPreferences, _live.AccessibilityPreferences, accessibility => accessibility,
            (draft, accessibility) => draft.Export = draft.Export with { AccessibilityPreferences = accessibility });
        One(WorkspaceImportSections.GoalDeadlineLead, _guardedSettings, _file.GoalDeadlineLead, _live.GoalDeadlineLead, lead => lead,
            (draft, lead) => draft.Export = draft.Export with { GoalDeadlineLead = lead });
        One(WorkspaceImportSections.PvpBonusWeekNote, _settings, _file.PvpBonusWeekNote, _live.PvpBonusWeekNote, note => note with { Text = note.Text.Trim() },
            (draft, note) => draft.Export = draft.Export with { PvpBonusWeekNote = note });
        // Guarded: the live side is the injected availability model, so taking the file's windows replaces the whole week.
        One(WorkspaceImportSections.PlayWindows, _guardedSettings, _file.PlayWindows is { Length: > 0 } stated ? stated : null, _live.PlayWindows, PlayWindowExport.Ordered,
            (draft, windows) => draft.Export = draft.Export with { PlayWindows = windows });

        Rows(WorkspaceImportSections.SectionSourcePreferences, _settings, _file.SectionSourcePreferences, _live.SectionSourcePreferences,
            (pin, side) => Text(side.Who(pin.CharacterId), pin.Section), (pin, _) => pin.Source,
            (draft, taken) => draft.Export = draft.Export with { SectionSourcePreferences = taken }, WorkspaceImportLimits.MaxSectionSourcePreferences);
    }

    void CompareCombatLogs()
    {
        var indexed = (_contents.CombatLogIds ?? []).ToHashSet();
        var incoming = _file.CombatLogs ?? [];
        // An index entry holds the hash even if the receipt is not yet projected.
        var held = incoming.Where(log => indexed.Contains(CombatLogId.For(_workspace, log.Hash).Value));
        var live = (_live.CombatLogs ?? []).Concat(held).DistinctBy(log => log.Hash);
        Rows(WorkspaceImportSections.CombatLogs, _entries, incoming, live,
            (log, _) => log.Hash, (log, _) => log.Hash,
            (draft, taken) => draft.Export = draft.Export with { CombatLogs = taken }, CombatLogCapture.MaximumFiles);
    }

    void CompareGdkpCash()
    {
        // Pair equal movements before comparing changed amounts, preserving separately recorded rows with the same raid/date.
        Rows(WorkspaceImportSections.GdkpCash, _entries, _file.GdkpCash, _live.GdkpCash,
            (row, side) => Text(side.Who(row.CharacterId), row.RaidDate, Normalised(row.Raid), row.Direction),
            (row, _) => Text(row.Raid.Trim(), row.Copper),
            (draft, taken) => draft.Export = draft.Export with { GdkpCash = taken }, WorkspaceImportLimits.MaxGdkpCash);
    }

    // The player-entered sections B-388 added (ADR 0191).
    void ComparePlayerEntries()
    {
        Rows(WorkspaceImportSections.WeeklyReflections, _entries, _file.WeeklyReflections, _live.WeeklyReflections,
            (week, _) => week.WeekStart, (week, _) => Setting(week),
            (draft, taken) => draft.Export = draft.Export with { WeeklyReflections = taken }, WeeklyReflectionBook.MaximumWeeks);

        // A block is the same block for the same character at the same time with the same kind and title. The
        // character is named as each side names it: a block is never moved to another character, and the builder
        // leaves out a block for a character the workspace archived or linked away. Blocks of the file that are the
        // same block by that rule are one entry: the first stands, and the others are shown as differing and never
        // recorded, so a merge never adds the same block twice.
        static string Block(WeekBlockExport block, Side side) =>
            Text(side.Who(block.CharacterId), block.Day, block.StartMinute, block.Kind, Normalised(block.Title));
        var blocks = _file.WeekBlocks ?? [];
        var repeated = Shadowed(blocks, block => Block(block, _theirs), _ => false);
        Rows(WorkspaceImportSections.WeekBlocks, _entries, _file.WeekBlocks?.Where(block => !repeated.Contains(block)), _live.WeekBlocks,
            Block,
            (block, _) => Text((block.Title ?? string.Empty).Trim(), block.Minutes, block.Source),
            (draft, taken) => draft.Export = draft.Export with { WeekBlocks = taken }, WorkspaceImportLimits.MaxWeekBlocks,
            rows =>
            {
                Differing(rows, block => block.CharacterId is { } owner && Lands(owner) is var landing &&
                    (landing.Routed || (landing.LiveId is { } landed && _archivedHere.Contains(landed))));
                rows.AddRange(blocks.Where(repeated.Contains).Select(block => new Matched<WeekBlockExport>(block, RowState.Shadowed, null)));
            });

        // A saved plan is the same plan when it has the same name and asks for the same recipe, quantity, market and
        // crafter (ADR 0200). When it was computed is not part of that: a plan the workspace computed again is still
        // that plan, is shown as differing and is never added a second time. Plans are read as an advisory snapshot,
        // so a merge only ever adds one; it replaces, reprices and archives none. A plan that names a character the
        // file does not identify, or one this workspace archived or linked away, is left out whole by the builder.
        static string PlanKey(SavedPlanExport plan, Side side) => Text(
            Normalised(plan.Name), plan.Snapshot.Inputs.RecipeId, plan.Snapshot.Inputs.Quantity, plan.Snapshot.Inputs.MarketKey,
            side.Who(plan.Snapshot.Inputs.CrafterId?.Value));
        var plans = _file.ProductionPlans ?? [];
        var repeatedPlans = Shadowed(plans, plan => PlanKey(plan, _theirs), _ => false);
        Rows(WorkspaceImportSections.ProductionPlans, _entries, _file.ProductionPlans?.Where(plan => !repeatedPlans.Contains(plan)), _live.ProductionPlans,
            PlanKey,
            (plan, _) => Text(Instant(plan.SnapshotAt), plan.CompletedSteps.Order().ToArray()),
            (draft, taken) => draft.Export = draft.Export with { ProductionPlans = taken }, WorkspaceImportLimits.MaxProductionPlans,
            // A new plan naming a character that is missing or retired stays a new row here, so it reaches the builder:
            // the builder leaves it out and counts it in a warning, and the preview and the merge both report that.
            rows => rows.AddRange(plans.Where(repeatedPlans.Contains).Select(plan => new Matched<SavedPlanExport>(plan, RowState.Shadowed, null))));

        // Roles and reserves are read per character, as an advisory snapshot: they are only added where the
        // character has none.
        Placed(WorkspaceImportSections.CharacterRoles, _settings, _file.CharacterRoles, _live.CharacterRoles,
            entry => entry.CharacterId, _ => string.Empty, entry => Text("roles", entry.Roles.Order().ToArray()),
            (draft, taken) => draft.Export = draft.Export with { CharacterRoles = taken });
        Placed(WorkspaceImportSections.TrackedWeaponTypes, _settings, _file.TrackedWeaponTypes, _live.TrackedWeaponTypes,
            entry => entry.CharacterId, _ => string.Empty, entry => Text("weaponType", entry.WeaponType.Trim()),
            (draft, taken) => draft.Export = draft.Export with { TrackedWeaponTypes = taken });
        Placed(WorkspaceImportSections.CharacterGoldReserves, _settings, _file.CharacterGoldReserves, _live.CharacterGoldReserves,
            entry => entry.CharacterId, _ => string.Empty, entry => Text("reserve", entry.ReserveCopper),
            (draft, taken) => draft.Export = draft.Export with { CharacterGoldReserves = taken });

        // Add-only and disjoint. Use the guarded destination book rather than the advisory export snapshot.
        var groups = (_live.ConsumableGroups ?? []).Select(group => group.ToGroup()).ToArray();
        Rows(WorkspaceImportSections.ConsumableGroups, _entries, _file.ConsumableGroups, _live.ConsumableGroups,
            (group, _) => group.Id.ToString("N"),
            (group, _) => Text(group.Name.Trim(), group.ItemIds.Order().ToArray()),
            (draft, taken) => draft.Export = draft.Export with { ConsumableGroups = taken },
            ConsumableGroup.MaximumGroups,
            rows => Differing(rows, row => groups.Any(row.ToGroup().ConflictsWith)));

        // The template book is one guarded model of the workspace, and a template keeps the id the player's file
        // gives it (ADR 0185): the same id is the same template, and a differing one can take the file's version.
        Rows(WorkspaceImportSections.RestockTemplates, _guardedSettings, _file.RestockTemplates, _live.RestockTemplates,
            (template, _) => template.Id.ToString("N"),
            (template, _) => Text(template.Name.Trim(), Clean(template.Class), template.Role,
                template.Items.OrderBy(item => item.ItemId).Select(item => Text(item.ItemId, item.TargetQuantity, Clean(item.Note))).ToArray()),
            (draft, taken) => draft.Export = draft.Export with { RestockTemplates = taken }, RestockTemplateBook.MaximumTemplates);

        // The wanted list is one guarded model of the workspace (see WorkspaceMergeGuards), so a differing entry can
        // take the file's target and note.
        Placed(WorkspaceImportSections.WantedItems, _guardedSettings, _file.WantedItems, _live.WantedItems,
            item => item.OwnerId, item => item.ItemId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            item => Text(item.TargetCopper, Clean(item.Note)),
            (draft, taken) => draft.Export = draft.Export with { WantedItems = taken }, WantedList.MaximumItems);

        Placed(WorkspaceImportSections.GearTargets, _entries, _file.GearTargets, _live.GearTargets,
            target => target.CharacterId, target => Text(target.Slot, target.ItemId), _ => string.Empty,
            (draft, taken) => draft.Export = draft.Export with { GearTargets = taken }, GearTargetList.MaximumTargets);
    }

    // Links, dismissed link suggestions and archive marks (ADR 0160). Each is an entry the workspace has or lacks; a
    // link also differs when the workspace linked the same entry to another character. Nothing is ever unlinked,
    // restored or re-pointed. A decision that names an entry the workspace has linked away, or that would link away
    // an entry other entries are linked to, is shown as differing and is not recorded.
    void CompareIdentityDecisions()
    {
        const string Link = "link";
        const string Dismissed = "dismissed";
        const string Archived = "archived";
        static Decision[]? Decisions(CharacterIdentityDecisionsExport? decisions)
        {
            if (decisions is null) return null;
            return
            [
                .. (decisions.Links ?? []).Select(link => new Decision(Link, link.AliasCharacterId, link.KeptCharacterId, link)),
                .. (decisions.Dismissed ?? []).Select(pair => new Decision(Dismissed, pair.EarlierCharacterId, pair.LaterCharacterId, pair)),
                .. (decisions.Archived ?? []).Select(mark => new Decision(Archived, mark.CharacterId, null, mark))
            ];
        }
        static T[]? Of<T>(Decision[] taken) => taken.Select(decision => decision.Row).OfType<T>().ToArray() is { Length: > 0 } rows ? rows : null;

        var keptByOthers = (_contents.IdentityRoutes ?? []).Select(route => route.KeptCharacterId).ToHashSet();
        bool Applies(Decision decision)
        {
            var first = Lands(decision.First);
            if (first.Routed || (decision.Second is { } second && Lands(second).Routed)) return false;
            if (decision.Kind == Archived && first.LiveId is { } marked && _archivedHere.Contains(marked)) return false;
            // The workspace links neither from nor to a character it archived.
            if (decision.Kind == Link && (IsArchivedHere(first) || IsArchivedHere(Lands(decision.Second!.Value)))) return false;
            // One step resolves every identity: an entry other entries are linked to is not itself linked away.
            return decision.Kind != Link || first.LiveId is not { } alias || !keptByOthers.Contains(alias);
        }

        Rows(WorkspaceImportSections.CharacterIdentityDecisions, _entries,
            Decisions(_file.CharacterIdentityDecisions), Decisions(_live.CharacterIdentityDecisions),
            (decision, side) => decision.Kind == Dismissed
                // A pair is dismissed once, whichever way round it is written.
                ? Text([decision.Kind, .. new[] { side.Who(decision.First)!, side.Who(decision.Second)! }.Order(StringComparer.Ordinal)])
                : Text(decision.Kind, side.Who(decision.First)),
            (decision, side) => decision.Kind == Link ? side.Who(decision.Second)! : string.Empty,
            (draft, taken) => draft.Export = draft.Export with
            {
                CharacterIdentityDecisions = new(Of<IdentityLinkExport>(taken), Of<IdentityDismissalExport>(taken), Of<ArchivedCharacterExport>(taken))
            },
            DismissCharacterLinkSuggestion.MaximumDismissed,
            rows => Differing(rows, decision => !Applies(decision)),
            capped: decision => decision.Kind == Dismissed);
    }

    sealed record Matched<T>(T Row, RowState State, T? Live)
        where T : class;

    // Live and Growth are the entries the cap counts: what the workspace holds and what the file would add.
    sealed record Part(
        string Section, WorkspaceMergeChoice[] Choices, int New, int Identical, int Conflicting, int Live, int Growth, int Cap, bool Blocked,
        Action<Draft, WorkspaceMergeChoice> Write);

    sealed record Landing(string Name, bool Routed, Guid? LiveId);

    bool IsArchivedHere(Landing landing) => landing.LiveId is { } landed && _archivedHere.Contains(landed);

    sealed record Decision(string Kind, Guid First, Guid? Second, object Row);

    bool HasDifferentScope(CharacterRow file, CharacterRow live)
    {
        var incomingRealm = NormalizedRealm(file.Character);
        var heldRealm = NormalizedRealm(live.Character);
        if (heldRealm is null && _liveCharacters.TryGetValue((live.Alias, live.Character.SourceCharacterKey.Value), out var id))
            heldRealm = _liveRealms.GetValueOrDefault(id);
        return file.Ruleset != live.Ruleset ||
            (!string.IsNullOrWhiteSpace(incomingRealm) && !string.IsNullOrWhiteSpace(heldRealm) &&
                !string.Equals(incomingRealm, heldRealm, StringComparison.OrdinalIgnoreCase));
    }

    static string? NormalizedRealm(ExportedCharacter character) => character.Sections?.ClientBuild?.NormalizedRealm;

    sealed record CharacterRow(int Account, string Alias, ExportedCharacter Character, GameRuleset Ruleset);

    sealed record ItemRow(int Account, Inventory.ItemCatalog.ItemInfoObservation Item);

    sealed record GearRow(ExportedGearSets Owner, GearSetAddon Source, GearSet[] Sets);

    sealed record Entry(string Kind, object Value);

    // The file's sections reduced to what the choices record, as it is built up.
    sealed class Draft(WorkspaceExport export)
    {
        public WorkspaceExport Export { get; set; } = export;
        public bool KeepDealThresholds { get; set; }
        public bool GoldGoalsAdded { get; set; }
    }

    // One side of the comparison. Ids differ between two workspaces, so a row names characters and goals by what
    // identifies them in both: account alias and source key, a goal's name, a tree goal's names from the root down.
    sealed class Side
    {
        readonly Dictionary<Guid, string> _who = [];
        readonly Dictionary<Guid, string> _goldGoals = [];
        readonly Dictionary<Guid, AccountGoalExport> _goals = [];
        readonly Dictionary<Guid, string> _paths = [];

        public Side(WorkspaceExport export)
        {
            foreach (var identity in export.CharacterIdentities ?? [])
                _who.TryAdd(identity.CharacterId, identity.AccountAlias.Value + Separator + identity.CharacterKey.Value);
            foreach (var goal in export.GoldGoals ?? []) _goldGoals.TryAdd(goal.Id, Normalised(goal.Name));
            foreach (var goal in export.AccountGoals ?? []) _goals.TryAdd(goal.Id, goal);
        }

        // A character the side does not identify is only ever itself.
        public string? Who(Guid? id) => id is not { } value ? null : _who.TryGetValue(value, out var named) ? named : "?" + value.ToString("N");

        public string GoldGoal(Guid id) => _goldGoals.TryGetValue(id, out var name) ? name : "?" + id.ToString("N");

        public string Path(Guid id)
        {
            if (_paths.TryGetValue(id, out var known)) return known;
            var names = new List<string>();
            var seen = new HashSet<Guid>();
            for (Guid? step = id; step is { } at && seen.Add(at);)
            {
                if (!_goals.TryGetValue(at, out var goal))
                {
                    names.Add("?" + at.ToString("N"));
                    break;
                }

                names.Add(Normalised(goal.Name));
                step = goal.ParentId;
            }

            names.Reverse();
            return _paths[id] = string.Join(Separator, names);
        }
    }
}
