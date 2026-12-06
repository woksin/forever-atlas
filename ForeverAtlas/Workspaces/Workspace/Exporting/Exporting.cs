using Cratis.Types;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Agenda.PlaySessions.Observing;
using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.Listing;
using ForeverAtlas.Characters.Preparation;
using System.Net;
using ForeverAtlas.Settings.SetupVault.Listing;
using System.Text.Json.Serialization;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Accounts.Import.LootAddons.Reading;
using ForeverAtlas.Agenda.EventPrep.Listing;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Agenda.GuildPoints.Listing;
using ForeverAtlas.Agenda.SoftReserves.Listing;
using ForeverAtlas.Progression.EncounterPrep.Listing;
using ForeverAtlas.Progression.EncounterPrep;
using ForeverAtlas.Progression.Reputation.TurnIns;
using ForeverAtlas.Progression.Reputation.TurnIns.Planning;
using ForeverAtlas.Exporting;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Professions.Recipes.Bands;
using ForeverAtlas.Progression.Gear.ItemSets.Listing;
using ForeverAtlas.Progression.Gear.ItemSets.Observing;
using ForeverAtlas.Progression.Quests.Watching;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Agenda.PlayWindows.Setting;
using ForeverAtlas.Agenda.Pvp.NoteSetting;
using ForeverAtlas.Agenda.WorldBuffs.Observing;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.RosterPlan.Plans;
using ForeverAtlas.Characters.Roster.Currencies.History;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Roles;
using ForeverAtlas.Characters.Talents.SpecSnapshot;
using ForeverAtlas.Characters.Talents.Plans;
using ForeverAtlas.Professions.Specializations.Recording;
using ForeverAtlas.Characters.Travel.FlightMaps;
using ForeverAtlas.Characters.Travel.Hearth;
using ForeverAtlas.Agenda.RealmClock.Reading;
using ForeverAtlas.Farming.DropAttempts;
using ForeverAtlas.Farming.DropAttempts.Tracking;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Farming.Places.Listing;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Inventory.GuildBank.Reference;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.MailRouting.Listing;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Progression.CombatLogs;
using ForeverAtlas.Progression.CombatLogs.Listing;
using ForeverAtlas.Progression.Gear.GearSets;
using ForeverAtlas.Progression.Leveling.Experience;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Pvp.Observing;
using ForeverAtlas.Settings.Coverage.ObserverErrors;
using ForeverAtlas.Inventory.Restock.Listing;
using ForeverAtlas.Inventory.Restock.Templates.Listing;
using ForeverAtlas.Collections.Goals.Progress;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Progression.Gear.Plan;
using ForeverAtlas.Progression.Reputation.Progress;
using ForeverAtlas.Agenda.Reminders.Listing;
using ForeverAtlas.Agenda.WeekPlan.Listing;
using ForeverAtlas.Market.Deals.BuyRules;
using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Selling.PostingRules;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Sources.Preferences;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Progression.Leveling.Route;
using ForeverAtlas.Notifications.Delivery.GoalDeadline;
using ForeverAtlas.Recap.WeeklyReview.Reflection;
using ForeverAtlas.Settings.Accessibility.Preferences;
using ForeverAtlas.Today.Preferences.Setting;
using ForeverAtlas.Workshop.Production.Listing;
using ForeverAtlas.Workspaces.Workspace.Import;
using ForeverAtlas.Notifications.Delivery.Preferences;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Text.Json;

namespace ForeverAtlas.Workspaces.Workspace.Exporting;

[ApiController]
[Route("api/workspaces/{workspaceId:guid}/export")]
[Cratis.Arc.AspNetResult]
[ExportAudienceAttribute(ExportAudience.Private)]
public class WorkspaceExportController(
    ForeverAtlasDbContext db, IReadModels readModels, TimeProvider clock, IOptions<JsonOptions> json, MarketProviderRegistry providers,
    IEventLog eventLog, IEventTypes eventTypes, IInstancesOf<IWorkspaceBackupSection> sections) : ControllerBase
{
    readonly WorkspaceExportReader _reader = new(db, readModels, clock, sections);
    readonly FarmSessionBackupReader _farmSessions = new(eventLog, eventTypes);

    /// <summary>
    /// The sections that hold more than an import accepts. The export is never truncated, so the page checks this first
    /// and says what to trim; <see cref="Download"/> refuses the same workspace.
    /// </summary>
    [HttpGet("limits")]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Limits(Guid workspaceId, CancellationToken cancellationToken)
    {
        if (!IsLoopbackRequest() || IsStressWorkspace(workspaceId)) return NotFound();
        if (!await _reader.IsActive(workspaceId)) return NotFound();
        return Ok(await _reader.OverLimitAsync(workspaceId, cancellationToken, _farmSessions));
    }

    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> Download(Guid workspaceId, CancellationToken cancellationToken, [FromQuery] string? locale = null)
    {
        if (!IsLoopbackRequest() || IsStressWorkspace(workspaceId)) return NotFound();
        if (!await _reader.IsActive(workspaceId)) return NotFound();
        // A file the import would refuse is not a backup. Nothing is cut to fit: the player is told what to trim.
        if (await _reader.OverLimitAsync(workspaceId, cancellationToken) is { Length: > 0 } overLimit) return Conflict(new { sections = overLimit });
        var read = await _reader.ReadAsync(workspaceId, cancellationToken, _farmSessions, includePrivateJournal: true, includeAddonSetupVault: true);
        // A section may have grown past its limit since the limits were read above.
        if (read.OverLimit.Length > 0) return Conflict(new { sections = read.OverLimit });
        if (read.Export is not { } document) return NotFound();
        if (!BuffEvidence.CanReadPersonalLog(HttpContext))
            document = document with { AccountExports = document.AccountExports.Select(BuffEvidence.WithoutPersonalLog).ToArray() };
        return FileFor(document, locale);
    }

    IActionResult FileFor(WorkspaceExport document, string? locale)
    {
        if (!WorkspaceBackupFile.HasConsistentReferences(document))
            return DownloadRefusal(StatusCodes.Status409Conflict, locale,
                "The workspace changed while exporting. Try downloading it again.",
                "Arbeidsområdet ble endret under eksporten. Prøv å laste det ned på nytt.");

        var bytes = WorkspaceBackupFile.Encode(document, json.Value.JsonSerializerOptions);
        if (bytes.Length > WorkspaceImportFile.MaxBytes)
            return DownloadRefusal(StatusCodes.Status413PayloadTooLarge, locale,
                "The workspace export exceeds the 16 MiB import limit and cannot be downloaded.",
                "Eksporten av arbeidsområdet overskrider importgrensen på 16 MiB og kan ikke lastes ned.");
        // A file under the size limit can still hold more than one import records, as many small observations do.
        // The import's own builder counts, on the bytes that would be downloaded.
        if (WorkspaceImportFile.Read(System.Text.Encoding.UTF8.GetString(bytes), json.Value.JsonSerializerOptions, out _, sections) is { } written &&
            WorkspaceImportPlan.ExceedsEventBudget(written, providers))
            return DownloadRefusal(StatusCodes.Status413PayloadTooLarge, locale,
                $"The workspace export would record more than {WorkspaceImportLimits.MaxEvents} events, which is more than one import accepts, and cannot be downloaded. Archive saved production plans or remove characters you no longer need. Nothing is cut from the file.",
                $"Eksporten av arbeidsområdet ville registrert mer enn {WorkspaceImportLimits.MaxEvents} hendelser, som er mer enn én import godtar, og kan ikke lastes ned. Arkiver lagrede produksjonsplaner eller fjern karakterer du ikke lenger trenger. Ingenting kuttes fra filen.");
        return File(bytes, "application/json", "forever-atlas-workspace.json");
    }

    static ContentResult DownloadRefusal(int status, string? locale, string english, string norwegian) => new()
    {
        StatusCode = status,
        ContentType = "text/plain; charset=utf-8",
        Content = locale == "nb" ? norwegian : english
    };

    // A file of generated load data could be imported into a real workspace, so none is ever produced (ADR 0197).
    static bool IsStressWorkspace(WorkspaceId workspaceId) => ForeverAtlas.Accounts.Import.Stress.StressWorkspace.Is(workspaceId);

    bool IsLoopbackRequest() => IsLocalHost(Request.Host.Host) && HttpContext.Connection.RemoteIpAddress is { } client &&
        (IPAddress.IsLoopback(client) || (client.IsIPv4MappedToIPv6 && IPAddress.IsLoopback(client.MapToIPv4())));

    static bool IsLocalHost(string host) => host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host is "127.0.0.1" or "[::1]" or "::1";
}

/// <summary>
/// Reads a workspace as the portable file describes it. The download writes it; merging a file into a workspace
/// (ADR 0161) compares the file against it, so both see the workspace through one definition of its sections.
/// </summary>
internal sealed class WorkspaceExportReader(ForeverAtlasDbContext db, IReadModels readModels, TimeProvider clock, IInstancesOf<IWorkspaceBackupSection>? sections = null)
{
    internal IWorkspaceBackupSection[] Sections => sections?.ToArray() ?? [];

    internal async Task<bool> IsActive(Guid workspaceId, CancellationToken cancellationToken = default) =>
        await readModels.GetInstanceById<WorkspaceContents>(workspaceId).WaitAsync(cancellationToken) is { IsDeleted: false } &&
        await readModels.GetInstanceById<Listing.Workspace>(workspaceId).WaitAsync(cancellationToken) is not null;

    /// <summary>The workspace's sections as exported now, and the sections found over an import's limit while reading them.</summary>
    internal async Task<WorkspaceExportRead> ReadAsync(Guid workspaceId, CancellationToken cancellationToken, FarmSessionBackupReader? farmSessions = null,
        bool includePrivateJournal = false, bool includeAddonSetupVault = false)
    {
        WorkspaceId id = workspaceId;
        var workspace = await readModels.GetInstanceById<Listing.Workspace>(workspaceId).WaitAsync(cancellationToken);
        if (workspace is null || await readModels.GetInstanceById<WorkspaceContents>(workspaceId).WaitAsync(cancellationToken) is not { IsDeleted: false })
            return WorkspaceExportRead.NotThere;
        var characterIds = await db.CharacterDirectory.Where(character => character.WorkspaceId == id)
            .Select(character => character.Id).ToArrayAsync(cancellationToken);
        var characters = new List<CharacterDetail>();
        foreach (var characterId in characterIds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await readModels.GetInstanceById<CharacterDetail>(characterId.Value).WaitAsync(cancellationToken) is { } character &&
                character.WorkspaceId == id && character.IsDemo == workspace.IsDemo)
                characters.Add(character);
        }

        var catalog = await readModels.Current<ItemInfo>(item => item.WorkspaceId == id).WaitAsync(cancellationToken);
        if (!await IsActive(workspaceId, cancellationToken)) return WorkspaceExportRead.NotThere;
        var alias = new AccountAlias($"workspace-{workspaceId:N}");
        var worldBuffs = (await readModels.Current<CharacterWorldBuffs>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .ToDictionary(row => row.Id);
        var preparation = (await readModels.Current<CharacterPreparation>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id);
        var playedTimes = (await readModels.Current<CharacterPlayedTime>(played => played.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(played => played.Id).ToDictionary(played => played.Id);
        var now = clock.GetUtcNow();
        var outgoing = (await readModels.Current<CharacterOutgoingMail>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).Select(row => (row.Id, Section: row.ExportAt(now)))
            .Where(row => row.Section is not null).ToDictionary(row => row.Id, row => row.Section!);
        var experience = (await readModels.Current<CharacterExperience>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id);
        var deaths = (await readModels.Current<CharacterDeaths>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id);
        var pvp = (await readModels.Current<CharacterPvpProgress>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Evidence);
        var specs = (await readModels.Current<CharacterSpecSnapshot>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Snapshot);
        var hearths = (await readModels.Current<CharacterHearth>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id);
        var realmClocks = (await readModels.Current<CharacterRealmClock>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Reading);
        var flightMaps = (await readModels.Current<CharacterFlightMaps>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id);
        var costs = (await readModels.Current<CharacterAddonCost>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Reading);
        var trainers = (await readModels.Current<CharacterTrainerVisits>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Evidence);
        var recipeVendors = (await readModels.Current<CharacterRecipeVendorSightings>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Evidence);
        var itemSets = (await readModels.Current<CharacterItemSets>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .ToDictionary(row => row.CharacterId, row => row.ToExport());
        var playSessions = (await readModels.Current<CharacterPlaySessions>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .ToDictionary(row => row.CharacterId, row => row.ToExport());
        var recipeBands = (await readModels.Current<RecipeDifficultyBands>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .ToDictionary(row => row.CharacterId, row => new ExportedRecipeBands(ExportedRecipeBands.CurrentVersion, SectionCompleteness.Partial, row.Scans));
        var watchedQuests = (await readModels.Current<CharacterWatchedQuests>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Evidence);
        var observerErrors = (await readModels.Current<CharacterObserverErrors>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Snapshot);
        var ownLoot = (await readModels.Current<CharacterOwnLoot>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Evidence);
        var inventories = await ReadInventoryEvidence(id, cancellationToken);
        var supplemental = new SupplementalCharacterSections(Played: playedTimes, Outgoing: outgoing, Experience: experience,
            Deaths: deaths, Pvp: pvp, Specs: specs, Hearths: hearths, FlightMaps: flightMaps, AddonCosts: costs,
            TrainerVisits: trainers, RecipeVendors: recipeVendors, WatchedQuests: watchedQuests, ObserverErrors: observerErrors, Inventories: inventories, OwnLoot: ownLoot, Preparation: preparation,
            RecipeBands: recipeBands, RealmClocks: realmClocks, ItemSets: itemSets, PlaySessions: playSessions);
        var accounts = characters.GroupBy(character => character.AccountAlias ?? alias)
            .SelectMany(account => account.Chunk(200).Select(batch => WithWorldBuffs(ExportAccount(account.Key, batch, supplemental: supplemental), batch, worldBuffs)));
        // Recorded timer events belong to an account, not a character, so each log is a page of its own.
        var timerPages = (await readModels.Current<WorldBuffTimerLog>(log => log.WorkspaceId == id).WaitAsync(cancellationToken))
            .Where(log => log.Events.Any()).OrderBy(log => log.AccountAlias.Value, StringComparer.Ordinal)
            .Select(log => ExportAccount(log.AccountAlias, []) with { WorldBuffTimers = new([.. log.Events]) });
        var lootPages = LootPages(alias, await readModels.Current<LootWindow>(row => row.WorkspaceId == id).WaitAsync(cancellationToken));
        var client = (await readModels.GetInstanceById<WorkspaceContents>(workspaceId).WaitAsync(cancellationToken))?.ClientObservations;
        var clientPages = ClientObservationPage(alias, client);
        // Catalog observations belong to the workspace, not a particular character or account.
        var catalogPages = catalog.Select(row => row.Observation).OrderBy(item => item.ItemId)
            .Chunk(ItemInfoObservation.MaximumRows).Select(items => ExportAccount(alias, [], items));
        // Only what the player entered is exported; attempts counted from observations are derived again from them.
        var dropTargets = (await readModels.Current<DropTarget>(target => target.WorkspaceId == id).WaitAsync(cancellationToken))
            .OrderBy(target => target.DefinedAt).ThenBy(target => target.Id.Value).Select(DropTargetExport.From).ToArray();
        var gearSets = (await readModels.Current<CharacterGearSets>(sets => sets.WorkspaceId == id).WaitAsync(cancellationToken))
            .Join(characters, sets => sets.Id, character => character.Id,
                (sets, character) => new ExportedGearSets(CharacterKey(character), character.Name, [.. sets.Sets]))
            .Where(row => row.Sets.Length > 0).OrderBy(row => row.CharacterKey.Value, StringComparer.Ordinal).ToArray();
        // Only the targets the player set; shortfalls are derived again from observations.
        var restockProfiles = (await readModels.Current<RestockProfile>(profile => profile.WorkspaceId == id).WaitAsync(cancellationToken))
            .Where(profile => profile.Items.Length > 0).OrderBy(profile => profile.CharacterId.Value).Select(RestockProfileExport.From).ToArray();
        // Only the rules the player entered; the mail plan is derived again from them and the observed inventory.
        var mailRoutingRules = (await readModels.Current<MailRoutingRule>(rule => rule.WorkspaceId == id).WaitAsync(cancellationToken))
            .OrderBy(rule => rule.DefinedAt).ThenBy(rule => rule.Id.Value).Select(MailRoutingRuleExport.From).ToArray();
        // Only what the player set; the deals are derived again from retained scans. Absent when nothing was ever set.
        var buyRules = await readModels.GetInstanceById<BuyRuleSettings>(DealPreferencesId.For(id).Value).WaitAsync(cancellationToken);
        var dealPreferences = await readModels.GetInstanceById<DealPreferences>(DealPreferencesId.For(id).Value).WaitAsync(cancellationToken);
        var notificationDelivery = await readModels.GetInstanceById<NotificationDeliveryPreferences>(workspaceId).WaitAsync(cancellationToken);
        // Only the goals that are open now, as the player set them; progress is derived again from observations.
        var goldGoals = ((await readModels.GetInstanceById<GoldGoalBook>(workspaceId).WaitAsync(cancellationToken))?.Goals ?? []).OrderBy(goal => goal.SetAt).ThenBy(goal => goal.Id.Value)
            .Select(GoldGoalExport.From).ToArray();
        var collectionGoals = ((await readModels.GetInstanceById<CollectionGoalBook>(workspaceId).WaitAsync(cancellationToken))?.Targets ?? [])
            .OrderBy(target => target.Kind).ThenBy(target => target.CollectibleId.Value).Select(CollectionGoalExport.From).ToArray();
        var talentPlans = (await readModels.Current<CharacterTalentPlans>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .Where(row => row.Builds.Length > 0).Join(characters, row => row.Id, character => character.Id,
                (row, character) => new TalentPlansExport(character.Id.Value, row.Builds, row.TargetBuildId))
            .OrderBy(row => row.CharacterId).ToArray();
        var rosterPlans = (await readModels.Current<CharacterRosterPlan>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .Where(row => !row.Plan.IsEmpty).Join(characters, row => row.Id, character => character.Id,
                (row, character) => new RosterPlanExport(character.Id.Value, row.Plan))
            .OrderBy(row => row.CharacterId).ToArray();
        var specializations = (await readModels.Current<CharacterSpecializations>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .Where(row => row.Entries.Length > 0).Join(characters, row => row.Id, character => character.Id,
                (row, character) => new ProfessionSpecializationsExport(character.Id.Value, row.Entries))
            .OrderBy(row => row.CharacterId).ToArray();
        var reputationGoals = new List<ReputationGoalExport>();
        var gearUpgradeGoals = new List<GearUpgradeGoalExport>();
        foreach (var character in characters.OrderBy(character => character.Id.Value))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await readModels.GetInstanceById<ReputationState>(character.Id.Value).WaitAsync(cancellationToken) is { } reputation)
                reputationGoals.AddRange(reputation.Goals.OrderBy(goal => goal.Faction.Value).Select(goal => ReputationGoalExport.From(character.Id.Value, goal)));
            if (await readModels.GetInstanceById<CharacterGearPlan>(character.Id.Value).WaitAsync(cancellationToken) is { } gearPlan)
                gearUpgradeGoals.AddRange(gearPlan.Goals.Where(goal => goal.Open).OrderBy(goal => goal.Slot).Select(goal => GearUpgradeGoalExport.From(character.Id.Value, goal)));
        }

        var accountGoals = ((await readModels.GetInstanceById<GoalTree>(workspaceId).WaitAsync(cancellationToken))?.Goals ?? []).OrderBy(goal => goal.DefinedAt)
            .ThenBy(goal => goal.Id.Value).Select(AccountGoalExport.From).ToArray();
        // Only what the player set and still has; completed reminders and alert history are not state to restore.
        var reminders = (await OpenRemindersAsync(id, cancellationToken)).OrderBy(reminder => reminder.CreatedAt)
            .ThenBy(reminder => reminder.Id.Value).Select(ReminderExport.From).ToArray();
        var weekBlocks = (await WeekBlocksAsync(id, cancellationToken)).OrderBy(block => block.Day, StringComparer.Ordinal)
            .ThenBy(block => block.StartMinute).ThenBy(block => block.Id.Value).Select(WeekBlockExport.From).ToArray();
        // Check the same rows we export; a block or template may have been added after the preflight.
        var templates = await RestockTemplatesAsync(id, cancellationToken);
        var groups = await ConsumableGroupsAsync(id, cancellationToken);
        var overLimitFound = RestockTemplateLimits(templates).Concat(ConsumableGroupLimits(groups)).ToList();
        if (specializations.Length > WorkspaceImportLimits.MaxCharacters)
            overLimitFound.Add(new(WorkspaceImportSections.ProfessionSpecializations, specializations.Length, WorkspaceImportLimits.MaxCharacters));
        if (talentPlans.Length > WorkspaceImportLimits.MaxCharacters)
            overLimitFound.Add(new(WorkspaceImportSections.TalentPlans, talentPlans.Length, WorkspaceImportLimits.MaxCharacters));
        if (weekBlocks.Length > WorkspaceImportLimits.MaxWeekBlocks)
            overLimitFound.Add(new(WorkspaceImportSections.WeekBlocks, weekBlocks.Length, WorkspaceImportLimits.MaxWeekBlocks));
        var sellPreferences = SellPreferencesExport.From(await readModels.GetInstanceById<SellPreferences>(SellPreferencesId.For(id).Value).WaitAsync(cancellationToken));
        if (sellPreferences?.PostingRules is { Length: > PostingRule.MaximumRules } rules)
            overLimitFound.Add(new(WorkspaceImportSections.PostingRules, rules.Length, PostingRule.MaximumRules));
        if (buyRules?.Rules is { Length: > BuyRule.MaximumRules } savedBuyRules)
            overLimitFound.Add(new(WorkspaceImportSections.BuyRules, savedBuyRules.Length, BuyRule.MaximumRules));
        var watchGroups = (await readModels.GetInstanceById<WatchlistGroups>(WatchlistGroupsId.For(id).Value).WaitAsync(cancellationToken))?.Groups ?? [];
        if (watchGroups.Length > WatchlistGroups.MaximumGroups)
            overLimitFound.Add(new(WorkspaceImportSections.WatchlistGroups, watchGroups.Length, WatchlistGroups.MaximumGroups));
        var activeWatchGroups = watchGroups.Select(group => group.Id).ToHashSet();
        var watchlist = (await WatchedAsync(id, cancellationToken)).OrderBy(entry => entry.MarketKey.Value, StringComparer.Ordinal).ThenBy(entry => entry.ItemId)
            .Select(entry => WatchlistEntryExport.From(entry, activeWatchGroups)).ToArray();
        var wanted = await WantedAsync(id, cancellationToken);
        if (wanted is { Length: > WantedList.MaximumItems })
            overLimitFound.Add(new(WorkspaceImportSections.WantedItems, wanted.Length, WantedList.MaximumItems));
        var gearTargets = await GearTargetsAsync(id, cancellationToken);
        if (gearTargets is { Length: > GearTargetList.MaximumTargets })
            overLimitFound.Add(new(WorkspaceImportSections.GearTargets, gearTargets.Length, GearTargetList.MaximumTargets));
        var priceSources = PriceSourcePreferenceExport.From(await readModels.GetInstanceById<PriceSourcePreference>(PriceSourcePreferenceId.For(id).Value).WaitAsync(cancellationToken));
        var planningPreferences = PlanningPreferencesExport.From(await readModels.GetInstanceById<PlanningPreferences>(workspaceId).WaitAsync(cancellationToken));
        var accessibilityPreferences = AccessibilityPreferencesExport.From(await readModels.GetInstanceById<AccessibilityPreferences>(workspaceId).WaitAsync(cancellationToken));
        var reflections = await readModels.GetInstanceById<WeeklyReflectionBook>(workspaceId).WaitAsync(cancellationToken);
        var goalDeadlineLead = GoalDeadlineLeadExport.From(await readModels.GetInstanceById<GoalDeadlineLead>(workspaceId).WaitAsync(cancellationToken));
        var levelingPreferences = new List<LevelingPreferencesExport>();
        foreach (var character in characters.OrderBy(character => character.Id.Value))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (LevelingPreferencesExport.From(character.Id.Value, await readModels.GetInstanceById<LevelingState>(character.Id.Value).WaitAsync(cancellationToken)) is { } leveling)
                levelingPreferences.Add(leveling);
        }

        // Plans the player still works from, as last computed. An archived plan is not exported (ADR 0200).
        var plans = await ProductionPlansAsync(id, cancellationToken);
        overLimitFound.AddRange(ProductionPlanLimits(plans));
        var lootAddonHistory = await LootAddonHistoryAsync(id, cancellationToken);
        if (lootAddonHistory.Length > WorkspaceImportLimits.MaxLootAddonCharacters)
            overLimitFound.Add(new(WorkspaceImportSections.LootAddonHistory, lootAddonHistory.Length, WorkspaceImportLimits.MaxLootAddonCharacters));
        var ownMailTransfers = await OwnMailTransfersAsync(id, cancellationToken);
        overLimitFound.AddRange(OwnMailTransferLimits(ownMailTransfers.Length));
        var gdkpCash = await GdkpCashAsync(id, cancellationToken);
        if (gdkpCash.Length > WorkspaceImportLimits.MaxGdkpCash)
            overLimitFound.Add(new(WorkspaceImportSections.GdkpCash, gdkpCash.Length, WorkspaceImportLimits.MaxGdkpCash));
        var currencyHistory = new List<CurrencyHistoryExport>();
        foreach (var character in characters.OrderBy(character => character.Id.Value))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (CurrencyHistoryExport.From(character.Id.Value, await readModels.GetInstanceById<CharacterCurrencyHistory>(character.Id.Value).WaitAsync(cancellationToken)) is { } history)
                currencyHistory.Add(history);
        }

        var placeNotes = PlaceNoteExport.From(await readModels.GetInstanceById<PlaceNoteBook>(workspaceId).WaitAsync(cancellationToken),
            accountGoals.Select(goal => goal.Id));
        if (placeNotes is { Length: > PlaceNoteBook.MaximumNotes })
            overLimitFound.Add(new(WorkspaceImportSections.PlaceNotes, placeNotes.Length, PlaceNoteBook.MaximumNotes));

        var turnIns = TurnInRecipeBackup.From(await readModels.GetInstanceById<TurnInRecipeBook>(workspaceId).WaitAsync(cancellationToken));
        if (turnIns is { Length: > TurnInRecipeBook.MaximumEntries })
            overLimitFound.Add(new(WorkspaceImportSections.ReputationTurnIns, turnIns.Length, TurnInRecipeBook.MaximumEntries));
        var encounterNotes = EncounterPrepNoteBackup.From(await readModels.GetInstanceById<EncounterPrepBook>(workspaceId).WaitAsync(cancellationToken));
        if (encounterNotes is { Length: > EncounterPrepBook.MaximumEntries })
            overLimitFound.Add(new(WorkspaceImportSections.EncounterPrepNotes, encounterNotes.Length, EncounterPrepBook.MaximumEntries));

        var combatLogs = await CombatLogsAsync(id, cancellationToken);
        if (combatLogs.Length > CombatLogCapture.MaximumFiles)
            overLimitFound.Add(new(WorkspaceImportSections.CombatLogs, combatLogs.Length, CombatLogCapture.MaximumFiles));

        var opportunityRows = (await OpportunityPlans.Read(id, readModels).WaitAsync(cancellationToken)).ToArray();
        var opportunityPlans = ExportOpportunityPlans(opportunityRows);
        overLimitFound.AddRange(OpportunityPlanLimits(opportunityPlans?.Length ?? 0));

        FarmSessionExport[]? sessionExports = null;
        var routes = (await readModels.GetInstanceById<AuthoredFarmRouteBook>(id.Value).WaitAsync(cancellationToken))?.Routes ?? [];
        var routeVersions = routes.SelectMany(route => route.Versions).Select(version => version.Id).ToHashSet();
        JournalNoteExport[]? journalNotes = null;
        if (farmSessions is not null)
        {
            var owners = characters.Where(character => character.RetiredAt is null).Select(character => character.Id).ToHashSet();
            var sessions = await OwnedFarmSessionsAsync(id, owners, cancellationToken);
            var index = sessions.Length == 0 ? null : await readModels.GetInstanceById<FarmSessionBackupIndex>(id.Value).WaitAsync(cancellationToken);
            var backup = sessions.Length == 0 ? new FarmSessionBackupRead(null, null) : await farmSessions.ReadAsync(sessions, index, cancellationToken);
            // Internal snapshots (such as merge preview) never carry private notes. Only the private backup opts in.
            if (includePrivateJournal)
            {
                var book = await readModels.GetInstanceById<JournalNoteBook>(id.Value).WaitAsync(cancellationToken);
                journalNotes = JournalNoteExport.From(book, sessions, index, backup.Sessions);
                if (journalNotes is { Length: > JournalNoteBook.MaximumNotes })
                    overLimitFound.Add(new(WorkspaceImportSections.JournalNotes, journalNotes.Length, JournalNoteBook.MaximumNotes));
            }
            sessionExports = backup.Sessions;
            if (backup.OverLimit is { } limit) overLimitFound.Add(limit);
        }

        var setupVault = includeAddonSetupVault && !workspace.IsDemo
            ? AddonSetupExport.From(await readModels.GetInstanceById<AddonSetupVault>(id.Value).WaitAsync(cancellationToken))
            : null;

        var opportunityLinks = await OpportunityLedgerLinksAsync(id, opportunityRows, cancellationToken);
        overLimitFound.AddRange(OpportunityLinkLimits(opportunityLinks?.Length ?? 0));

        AccountExport[] pages = [.. accounts, .. catalogPages, .. timerPages, .. lootPages, .. clientPages];
        if (pages.Length > WorkspaceImportLimits.MaxAccountExports)
            overLimitFound.Add(new("accountExports", pages.Length, WorkspaceImportLimits.MaxAccountExports));
        sessionExports = sessionExports?.Select(session => session.AuthoredRouteVersionId is { } version && !routeVersions.Contains(version)
            ? session with { AuthoredRouteVersionId = null } : session).ToArray();
        var export = new WorkspaceExport(2, workspace.IsDemo, pages, dropTargets.Length == 0 ? null : dropTargets,
            gearSets.Length == 0 ? null : gearSets, restockProfiles.Length == 0 ? null : restockProfiles,
            mailRoutingRules.Length == 0 ? null : mailRoutingRules,
            DealPreferences: dealPreferences is null ? null : new(dealPreferences.Thresholds, dealPreferences.ExcludedItemIds),
            NotificationDelivery: notificationDelivery is null ? null : NotificationDeliveryExport.From(notificationDelivery),
            GoldGoals: goldGoals.Length == 0 ? null : goldGoals,
            CollectionGoals: collectionGoals.Length == 0 ? null : collectionGoals,
            ReputationGoals: reputationGoals.Count == 0 ? null : [.. reputationGoals],
            GearUpgradeGoals: gearUpgradeGoals.Count == 0 ? null : [.. gearUpgradeGoals],
            AccountGoals: accountGoals.Length == 0 ? null : accountGoals,
            Reminders: reminders.Length == 0 ? null : reminders,
            SellPreferences: sellPreferences,
            Watchlist: watchlist.Length == 0 ? null : watchlist,
            WatchlistGroups: watchGroups.Length == 0 ? null : [.. watchGroups.OrderBy(group => group.Id)],
            WantedItems: wanted,
            GearTargets: gearTargets,
            RestockTemplates: templates.Length == 0 ? null : [.. templates.Select(RestockTemplateExport.From)],
            PriceSourcePreferences: priceSources,
            PlanningPreferences: planningPreferences,
            LevelingPreferences: levelingPreferences.Count == 0 ? null : [.. levelingPreferences],
            SectionSourcePreferences: characters.SelectMany(SectionSourcePreferenceExport.From).ToArray() is { Length: > 0 } pins ? pins : null,
            AccessibilityPreferences: accessibilityPreferences,
            GoalDeadlineLead: goalDeadlineLead,
            WeekBlocks: weekBlocks.Length == 0 ? null : weekBlocks,
            CharacterIdentityDecisions: CharacterIdentityDecisionsExport.From(characters, await readModels.GetInstanceById<CharacterIdentityLedger>(workspaceId).WaitAsync(cancellationToken)),
            CharacterRoles: CharacterRolesExport.From(characters),
            CharacterGoldReserves: CharacterGoldReserveExport.From(characters),
            ProductionPlans: plans.Length == 0 ? null : plans,
            CurrencyHistory: currencyHistory.Count == 0 ? null : [.. currencyHistory],
            PlaceNotes: placeNotes,
            GdkpCash: gdkpCash.Length == 0 ? null : gdkpCash,
            PvpBonusWeekNote: PvpBonusWeekNoteExport.From(await readModels.GetInstanceById<PvpBonusWeekNote>(workspaceId).WaitAsync(cancellationToken)),
            CombatLogs: combatLogs.Length == 0 ? null : combatLogs,
            PrepWindows: PrepWindowExport.From(await readModels.GetInstanceById<PrepWindowBook>(workspaceId).WaitAsync(cancellationToken)),
            SoftReserves: SoftReserveExport.From(await readModels.GetInstanceById<SoftReserveBook>(workspaceId).WaitAsync(cancellationToken)),
            GuildPoints: GuildPointExport.From(await readModels.GetInstanceById<GuildPointsBook>(workspaceId).WaitAsync(cancellationToken)),
            PlayWindows: PlayWindowExport.From(await readModels.GetInstanceById<PlayWindowAvailability>(workspaceId).WaitAsync(cancellationToken)),
            // The sections above name characters by workspace identity; this is what lets an import find them again.
            CharacterIdentities: characters.Count == 0 ? null
                : [.. characters.Select(character => new ExportedCharacterIdentity(character.Id.Value, character.AccountAlias ?? alias, CharacterKey(character)))],
            FarmSessions: sessionExports, OpportunityPlans: opportunityPlans,
            OwnMailTransfers: ownMailTransfers.Length == 0 ? null : ownMailTransfers, OpportunityLedgerLinks: opportunityLinks,
            LootAddonHistory: lootAddonHistory.Length == 0 ? null : lootAddonHistory, JournalNotes: journalNotes,
            WeeklyReflections: reflections?.Weeks is { Length: > 0 } weeks ? [.. weeks.OrderBy(week => week.WeekStart, StringComparer.Ordinal)] : null,
            TalentPlans: talentPlans.Length == 0 ? null : talentPlans,
            RosterPlans: rosterPlans.Length == 0 ? null : rosterPlans,
            BuyRules: buyRules?.Rules is { Length: > 0 } activeBuyRules ? activeBuyRules : null)
        {
            EncounterPrepNotes = encounterNotes,
            ReputationTurnIns = turnIns,
            TrackedWeaponTypes = TrackedWeaponTypesExport.From(characters),
            ProfessionSpecializations = specializations.Length == 0 ? null : specializations,
            FarmRoutes = routes.Length == 0 ? null : [.. routes.OrderBy(route => route.Id)],
            ConsumableGroups = groups.Length == 0 ? null : [.. groups.Select(ConsumableGroupExport.From)],
            AddonSetupVault = setupVault
        };
        var activeOwners = characters.Where(character => character.RetiredAt is null).Select(character => character.Id.Value).ToHashSet();
        foreach (var section in Sections)
            if (await section.Capture(id, activeOwners, cancellationToken) is { } value)
            {
                export.FeatureSections.Add(section.Name, value);
                if (value.GetArrayLength() > section.MaximumEntries) overLimitFound.Add(new(section.Name, value.GetArrayLength(), section.MaximumEntries));
            }
        return new(export, [.. overLimitFound]);
    }

    internal async Task<ExportOverLimit[]> OverLimitAsync(Guid workspaceId, CancellationToken cancellationToken, FarmSessionBackupReader? farmSessions = null)
    {
        WorkspaceId id = workspaceId;
        var characters = await db.CharacterDirectory.Where(character => character.WorkspaceId == id)
            .Select(character => new { character.Id, character.RetiredAt }).ToArrayAsync(cancellationToken);
        var owners = characters.Where(character => character.RetiredAt is null).Select(character => character.Id).ToHashSet();
        var sessions = await OwnedFarmSessionsAsync(id, owners, cancellationToken);
        ExportOverLimit? sessionLimit = sessions.Length > WorkspaceImportLimits.MaxFarmSessions
            ? new(WorkspaceImportSections.FarmSessions, sessions.Length, WorkspaceImportLimits.MaxFarmSessions)
            : farmSessions is not null ? (await ReadFarmSessionsAsync(id, sessions, farmSessions, cancellationToken)).OverLimit : null;
        var sell = await readModels.GetInstanceById<SellPreferences>(SellPreferencesId.For(id).Value).WaitAsync(cancellationToken);
        var keep = sell?.KeepItemIds.Length ?? 0;
        var opportunityRows = (await OpportunityPlans.Read(id, readModels).WaitAsync(cancellationToken)).ToArray();
        var talentOwners = characters.Select(character => character.Id).ToHashSet();
        var talentPlans = (await readModels.Current<CharacterTalentPlans>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .Count(row => row.Builds.Length > 0 && talentOwners.Contains(row.Id));
        var specializations = (await readModels.Current<CharacterSpecializations>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .Count(row => row.Entries.Length > 0 && talentOwners.Contains(row.Id));
        var featureLimits = new List<ExportOverLimit>();
        var activeOwners = owners.Select(owner => owner.Value).ToHashSet();
        foreach (var section in Sections)
            if (await section.Capture(id, activeOwners, cancellationToken) is { } value && value.GetArrayLength() > section.MaximumEntries)
                featureLimits.Add(new(section.Name, value.GetArrayLength(), section.MaximumEntries));
        return
        [
            .. featureLimits,
            .. new (string Section, int Count, int Limit)[]
            {
                (WorkspaceImportSections.Reminders, (await OpenRemindersAsync(id, cancellationToken)).Length, WorkspaceImportLimits.MaxReminders),
                (WorkspaceImportSections.CombatLogs, (await CombatLogsAsync(id, cancellationToken)).Length, CombatLogCapture.MaximumFiles),
                (WorkspaceImportSections.GdkpCash, (await GdkpCashAsync(id, cancellationToken)).Length, WorkspaceImportLimits.MaxGdkpCash),
                (WorkspaceImportSections.LootAddonHistory, (await LootAddonHistoryAsync(id, cancellationToken)).Length, WorkspaceImportLimits.MaxLootAddonCharacters),
                (WorkspaceImportSections.OwnMailTransfers, (await OwnMailTransfersAsync(id, cancellationToken)).Length, WorkspaceImportLimits.MaxOwnMailTransfers),
                (WorkspaceImportSections.WeekBlocks, (await WeekBlocksAsync(id, cancellationToken)).Length, WorkspaceImportLimits.MaxWeekBlocks),
                (WorkspaceImportSections.SellPreferences, keep, WorkspaceImportLimits.MaxSellKeepItems),
                (WorkspaceImportSections.PostingRules, sell?.PostingRules?.Length ?? 0, PostingRule.MaximumRules),
                (WorkspaceImportSections.Watchlist, (await WatchedAsync(id, cancellationToken)).Length, WorkspaceImportLimits.MaxWatchlistEntries),
                (WorkspaceImportSections.WantedItems, (await WantedAsync(id, cancellationToken))?.Length ?? 0, WantedList.MaximumItems),
                (WorkspaceImportSections.GearTargets, (await GearTargetsAsync(id, cancellationToken))?.Length ?? 0, GearTargetList.MaximumTargets),
                (WorkspaceImportSections.TalentPlans, talentPlans, WorkspaceImportLimits.MaxCharacters),
                (WorkspaceImportSections.ProfessionSpecializations, specializations, WorkspaceImportLimits.MaxCharacters),
                (WorkspaceImportSections.OpportunityPlans, opportunityRows.Length, PlanInputs.MaxPlans),
                (WorkspaceImportSections.PlaceNotes, (await readModels.GetInstanceById<PlaceNoteBook>(workspaceId).WaitAsync(cancellationToken))?.Notes.Length ?? 0, PlaceNoteBook.MaximumNotes)
            }.Where(row => row.Count > row.Limit).Select(row => new ExportOverLimit(row.Section, row.Count, row.Limit)),
            .. OpportunityLinkLimits((await EligibleOpportunityLinksAsync(id, opportunityRows, cancellationToken)).Length),
            .. RestockTemplateLimits(await RestockTemplatesAsync(id, cancellationToken)),
            .. ConsumableGroupLimits(await ConsumableGroupsAsync(id, cancellationToken)),
            .. ProductionPlanLimits(await ProductionPlansAsync(id, cancellationToken)),
            .. sessionLimit is { } limit ? new[] { limit } : Array.Empty<ExportOverLimit>()
        ];
    }

    static IEnumerable<ExportOverLimit> OpportunityPlanLimits(int count) => count > PlanInputs.MaxPlans
        ? [new(WorkspaceImportSections.OpportunityPlans, count, PlanInputs.MaxPlans)] : [];

    static OpportunityPlanExport[]? ExportOpportunityPlans(OpportunityPlans[] plans)
    {
        var rows = plans.OrderBy(plan => plan.AdoptedAt).ThenBy(plan => plan.CandidateKey, StringComparer.Ordinal)
            .Select(OpportunityPlanExport.From).ToArray();
        return rows.Length == 0 ? null : rows;
    }

    static IEnumerable<ExportOverLimit> OpportunityLinkLimits(int count) => count > WorkspaceImportLimits.MaxEvents
        ? [new(WorkspaceImportSections.OpportunityLedgerLinks, count, WorkspaceImportLimits.MaxEvents)] : [];

    async Task<OpportunityLedgerLinkExport[]> EligibleOpportunityLinksAsync(WorkspaceId id, OpportunityPlans[] plans, CancellationToken cancellationToken) =>
        plans.Any(plan => plan.LedgerEntryIds.Length > 0)
            ? OpportunityLedgerLinkExport.From(plans, await LedgerStatement.ReadLines(id, readModels, cancellationToken)) : [];

    async Task<OpportunityLedgerLinkExport[]?> OpportunityLedgerLinksAsync(WorkspaceId id, OpportunityPlans[] plans, CancellationToken cancellationToken)
    {
        var links = await EligibleOpportunityLinksAsync(id, plans, cancellationToken);
        if (links.Length == 0) return null;
        if (!links.Any(link => link.LedgerEntryId.StartsWith("farm:", StringComparison.Ordinal))) return links;
        var farmIndex = await readModels.GetInstanceById<FarmSessionBackupIndex>(id.Value).WaitAsync(cancellationToken);
        var portable = (farmIndex?.Entries ?? []).ToDictionary(entry => entry.StreamId, entry => entry.SessionId);
        return [.. links.Select(link => link with { LedgerEntryId = OpportunityLedgerLinkExport.FarmKey(link.LedgerEntryId, portable) })];
    }

    internal async Task<FarmSession[]> FarmSessionsAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await readModels.Current<FarmSession>(session => session.WorkspaceId == id && !session.IsSample && session.CharacterId != null)
            .WaitAsync(cancellationToken)).DistinctBy(session => session.Id).OrderBy(session => session.Id.Value)];

    async Task<FarmSession[]> OwnedFarmSessionsAsync(WorkspaceId id, HashSet<CharacterId> owners, CancellationToken cancellationToken) =>
        [.. (await FarmSessionsAsync(id, cancellationToken)).Where(session => owners.Contains(session.CharacterId!))];

    async Task<FarmSessionBackupRead> ReadFarmSessionsAsync(WorkspaceId id, FarmSession[] sessions, FarmSessionBackupReader reader,
        CancellationToken cancellationToken)
    {
        if (sessions.Length == 0) return new(null, null);
        var index = await readModels.GetInstanceById<FarmSessionBackupIndex>(id.Value).WaitAsync(cancellationToken);
        return await reader.ReadAsync(sessions, index, cancellationToken);
    }

    async Task<CombatLogCapture[]> CombatLogsAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await readModels.Current<CombatLogFile>(file => file.WorkspaceId == id).WaitAsync(cancellationToken))
            .Select(file => file.Capture).OrderBy(capture => capture.Hash, StringComparer.Ordinal)];

    static IEnumerable<ExportOverLimit> OwnMailTransferLimits(int count) =>
        count > WorkspaceImportLimits.MaxOwnMailTransfers ? [new(WorkspaceImportSections.OwnMailTransfers, count, WorkspaceImportLimits.MaxOwnMailTransfers)] : [];

    async Task<LootAddonExport[]> LootAddonHistoryAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await readModels.Current<CharacterLootAddonHistory>(row => row.WorkspaceId == id).WaitAsync(cancellationToken))
            .OrderBy(row => row.Id.Value).Select(row => new LootAddonExport(row.Id.Value, row.Entries))];

    async Task<OwnMailTransferExport[]> OwnMailTransfersAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await readModels.Current<OwnMailTransfer>(transfer => transfer.WorkspaceId == id).WaitAsync(cancellationToken))
            .OrderBy(transfer => transfer.Receipt.CompletedAt).ThenBy(transfer => transfer.Id.Value).Select(OwnMailTransferExport.From)];

    async Task<GdkpCashExport[]> GdkpCashAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await readModels.Current<LedgerEntry>(entry => entry.WorkspaceId == id && entry.Category == LedgerCategory.Gdkp && !entry.IsVoided)
            .WaitAsync(cancellationToken)).OrderBy(entry => entry.HappenedAt).ThenBy(entry => entry.Id.Value).Select(GdkpCashExport.From)];

    async Task<SavedPlanExport[]> ProductionPlansAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await readModels.Current<SavedPlan>(plan => plan.WorkspaceId == id).WaitAsync(cancellationToken))
            .Where(plan => !plan.IsArchived).DistinctBy(plan => plan.Id)
            .OrderBy(plan => plan.SnapshotAt).ThenBy(plan => plan.Id.Value).Select(SavedPlanExport.From)];

    static IEnumerable<ExportOverLimit> ProductionPlanLimits(SavedPlanExport[] plans)
    {
        if (plans.Length > WorkspaceImportLimits.MaxProductionPlans)
            yield return new(WorkspaceImportSections.ProductionPlans, plans.Length, WorkspaceImportLimits.MaxProductionPlans);
        var longest = plans.Max(plan => (int?)plan.LongestList()) ?? 0;
        if (longest > WorkspaceImportLimits.MaxProductionPlanLines)
            yield return new(WorkspaceImportSections.ProductionPlanLines, longest, WorkspaceImportLimits.MaxProductionPlanLines);
    }

    async Task<RestockTemplate[]> RestockTemplatesAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await RestockTemplateBook.Load(id, readModels).WaitAsync(cancellationToken)).OrderBy(template => template.Id.Value)];

    async Task<ConsumableGroup[]> ConsumableGroupsAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. ((await readModels.GetInstanceById<ConsumableGroupBook>(id.Value).WaitAsync(cancellationToken))?.Groups ?? []).OrderBy(group => group.Id.Value)];

    static IEnumerable<ExportOverLimit> ConsumableGroupLimits(ConsumableGroup[] groups)
    {
        if (groups.Length > ConsumableGroup.MaximumGroups)
            yield return new(WorkspaceImportSections.ConsumableGroups, groups.Length, ConsumableGroup.MaximumGroups);
        var largest = groups.Select(group => group.ItemIds.Length).DefaultIfEmpty().Max();
        if (largest > ConsumableGroup.MaximumMembers)
            yield return new(WorkspaceImportSections.ConsumableGroupMembers, largest, ConsumableGroup.MaximumMembers);
    }

    static IEnumerable<ExportOverLimit> RestockTemplateLimits(RestockTemplate[] templates)
    {
        if (templates.Length > RestockTemplateBook.MaximumTemplates)
            yield return new(WorkspaceImportSections.RestockTemplates, templates.Length, RestockTemplateBook.MaximumTemplates);
        var largest = templates.Max(template => (int?)template.Items.Length) ?? 0;
        if (largest > RestockTemplateBook.MaximumItemsPerTemplate)
            yield return new(WorkspaceImportSections.RestockTemplateItems, largest, RestockTemplateBook.MaximumItemsPerTemplate);
    }

    async Task<Reminder[]> OpenRemindersAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await readModels.Current<Reminder>(reminder => reminder.WorkspaceId == id).WaitAsync(cancellationToken))
            .Where(reminder => reminder.CompletedAt is null).DistinctBy(reminder => reminder.Id)];

    async Task<WeekBlock[]> WeekBlocksAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await readModels.Current<WeekBlock>(block => block.WorkspaceId == id).WaitAsync(cancellationToken)).DistinctBy(block => block.Id)];

    async Task<WatchlistEntry[]> WatchedAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        [.. (await readModels.Current<WatchlistEntry>(entry => entry.WorkspaceId == id).WaitAsync(cancellationToken)).DistinctBy(entry => entry.Id)];

    async Task<WantedItemExport[]?> WantedAsync(WorkspaceId id, CancellationToken cancellationToken)
    {
        var list = await readModels.GetInstanceById<WantedList>(id.Value).WaitAsync(cancellationToken);
        return list?.Items is { Length: > 0 } items
            ? [.. items.OrderBy(item => item.OwnerId.Value).ThenBy(item => item.ItemId)
                .Select(item => new WantedItemExport(item.OwnerId.Value, item.ItemId, item.TargetCopper, item.Note))]
            : null;
    }

    async Task<GearTargetExport[]?> GearTargetsAsync(WorkspaceId id, CancellationToken cancellationToken) =>
        GearTargetExport.From(await readModels.GetInstanceById<GearTargetList>(id.Value).WaitAsync(cancellationToken));

    IEnumerable<AccountExport> LootPages(AccountAlias alias, IEnumerable<LootWindow> windows)
    {
        foreach (var source in windows.Where(row => row.Provenance.Source.Value == "forever-atlas-addon")
            .GroupBy(row => (row.Provenance.Source, row.Provenance.AddonVersion, row.Provenance.GameBuild)))
        {
            var page = new List<LootWindowObservation>();
            var rows = 0;
            foreach (var window in source.OrderBy(row => row.Observation.RecordId, StringComparer.Ordinal).Select(row => row.Observation))
            {
                var weight = window.RowCount();
                if (rows + weight > LootLogExport.MaximumRows && page.Count > 0)
                {
                    yield return Snapshot(page);
                    page.Clear();
                    rows = 0;
                }
                page.Add(window);
                rows += weight;
            }
            if (page.Count > 0) yield return Snapshot(page);

            AccountExport Snapshot(List<LootWindowObservation> observations)
            {
                var account = ExportAccount(alias, []);
                return account with
                {
                    Source = account.Source with { Id = source.Key.Source, Version = source.Key.AddonVersion },
                    Game = account.Game with { Build = source.Key.GameBuild },
                    LootLog = new(LootLogExport.CurrentVersion, [.. observations])
                };
            }
        }
    }

    AccountExport[] ClientObservationPage(AccountAlias alias, WorkspaceClientObservations? observations)
    {
        if (observations is null || observations.Calendar.Length + observations.Capabilities.Length == 0) return [];
        return [ExportAccount(alias, []) with
        {
            EventCalendar = observations.Calendar.Length == 0 ? null : new(ExportedEventCalendar.CurrentVersion, observations.Calendar),
            ApiCapabilities = observations.Capabilities.Length == 0 ? null : new(ExportedApiCapabilities.CurrentVersion, observations.Capabilities)
        }];
    }

    AccountExport ExportAccount(AccountAlias alias, CharacterDetail[] characters, ItemInfoObservation[]? items = null,
        SupplementalCharacterSections? supplemental = null) =>
        new(1, $"{AccountExport.WorkspaceSnapshotSource}:{Guid.NewGuid():N}", AccountExport.WorkspaceSnapshotSource, alias,
            new(AccountExport.WorkspaceSnapshotSource, "1", 0), new("Forever", GameRegion.Unknown, GameRuleset.Unknown, "Unknown"),
            clock.GetUtcNow(), characters.Select(character => ExportCharacter(character, supplemental)).ToArray(), items);

    sealed record SupplementalCharacterSections(IReadOnlyDictionary<CharacterId, CharacterPlayedTime> Played,
        IReadOnlyDictionary<CharacterId, ExportedOutgoingMail> Outgoing,
        IReadOnlyDictionary<CharacterId, CharacterExperience> Experience,
        IReadOnlyDictionary<CharacterId, CharacterDeaths> Deaths,
        IReadOnlyDictionary<CharacterId, ExportedPvpProgress> Pvp,
        IReadOnlyDictionary<CharacterId, ExportedSpecSnapshot> Specs,
        IReadOnlyDictionary<CharacterId, CharacterHearth> Hearths,
        IReadOnlyDictionary<CharacterId, CharacterFlightMaps> FlightMaps,
        IReadOnlyDictionary<CharacterId, ExportedAddonCost> AddonCosts,
        IReadOnlyDictionary<CharacterId, ExportedTrainerVisits> TrainerVisits,
        IReadOnlyDictionary<CharacterId, ExportedRecipeVendorSightings> RecipeVendors,
        IReadOnlyDictionary<CharacterId, ExportedWatchedQuests> WatchedQuests,
        IReadOnlyDictionary<CharacterId, ExportedObserverErrors> ObserverErrors,
        InventoryEvidence Inventories,
        IReadOnlyDictionary<CharacterId, ExportedOwnLoot> OwnLoot,
        IReadOnlyDictionary<CharacterId, CharacterPreparation> Preparation,
        IReadOnlyDictionary<CharacterId, ExportedRecipeBands> RecipeBands,
        IReadOnlyDictionary<CharacterId, ExportedRealmClock> RealmClocks,
        IReadOnlyDictionary<CharacterId, ExportedItemSetProgress> ItemSets,
        IReadOnlyDictionary<CharacterId, ExportedPlaySessions> PlaySessions);

    sealed record InventoryEvidence(
        IReadOnlyDictionary<CharacterId, CharacterStorageCapacity> Capacity,
        IReadOnlyDictionary<CharacterId, CharacterObservedMail> Inbox,
        IReadOnlyDictionary<CharacterId, ExportedGuildBank> GuildBanks);

    async Task<InventoryEvidence> ReadInventoryEvidence(WorkspaceId id, CancellationToken cancellationToken)
    {
        var capacity = await readModels.Current<CharacterStorageCapacity>(row => row.WorkspaceId == id).WaitAsync(cancellationToken);
        var inbox = await readModels.Current<CharacterObservedMail>(row => row.WorkspaceId == id).WaitAsync(cancellationToken);
        var guildBanks = await readModels.Current<CharacterGuildBank>(row => row.WorkspaceId == id).WaitAsync(cancellationToken);
        return new(Capacity: capacity.DistinctBy(row => row.Id).ToDictionary(row => row.Id),
            Inbox: inbox.DistinctBy(row => row.Id).ToDictionary(row => row.Id),
            GuildBanks: guildBanks.DistinctBy(row => row.Id).ToDictionary(row => row.Id, row => row.Reading));
    }

    static SourceCharacterKey CharacterKey(CharacterDetail character) =>
        character.SourceCharacterKey ?? new SourceCharacterKey(character.Id.Value.ToString("N"));

    static ExportedCharacter ExportCharacter(CharacterDetail character, SupplementalCharacterSections? supplemental) => new(
        CharacterKey(character),
        character.Name, character.Class, character.Race, character.Level, character.Faction, character.LastObservedAt,
        new(Bag(character.Bags, supplemental?.Inventories.Capacity.GetValueOrDefault(character.Id)?.Bags, InventoryContainer.Bags),
            Bag(character.Bank, supplemental?.Inventories.Capacity.GetValueOrDefault(character.Id)?.Bank, InventoryContainer.Bank),
            character.Equipment is { } equipment ? new(equipment.Completeness, equipment.ObservedAt, equipment.Slots, equipment.EmptySlots) : null,
            character.Professions is { } professions ? new(professions.Completeness, professions.ObservedAt, professions.Skills) : null,
            character.Currency is { } currency ? new(currency.Completeness, currency.ObservedAt, currency.Copper, currency.Currencies) : null,
            Mail: Inbox(character.Mail, supplemental?.Inventories.Inbox.GetValueOrDefault(character.Id)),
            Mounts: character.Mounts,
            Hearth: supplemental?.Hearths.GetValueOrDefault(character.Id)?.Reading,
            RealmClock: supplemental?.RealmClocks.GetValueOrDefault(character.Id),
            FlightMaps: supplemental?.FlightMaps.GetValueOrDefault(character.Id)?.Maps,
            PlayedTime: supplemental?.Played.GetValueOrDefault(character.Id) is not { } played || !played.Snapshots.Any() ? null
                : new(ExportedPlayedTime.CurrentVersion, SectionCompleteness.Partial, played.ObservedAt, played.Snapshots),
            OutgoingMail: supplemental?.Outgoing.GetValueOrDefault(character.Id),
            CurrencyBalances: character.ObservedBalances() is { } balances
                ? new(balances.Completeness, balances.ObservedAt, balances.Balances, balances.Source) : null,
            TrainerVisits: supplemental?.TrainerVisits.GetValueOrDefault(character.Id),
            WatchedQuests: supplemental?.WatchedQuests.GetValueOrDefault(character.Id),
            OwnLoot: supplemental?.OwnLoot.GetValueOrDefault(character.Id),
            XpGains: supplemental?.Experience.GetValueOrDefault(character.Id) is { } xp
                ? new(ExportedXpGains.CurrentVersion, SectionCompleteness.Partial, xp.ObservedAt, xp.Spans) : null,
            Deaths: supplemental?.Deaths.GetValueOrDefault(character.Id) is { } deaths
                ? new(ExportedDeaths.CurrentVersion, SectionCompleteness.Partial, deaths.ObservedAt, deaths.Records) : null,
            RepairQuote: character.RepairQuote,
            InstanceRecaps: character.InstanceRecaps,
            DisenchantYields: character.DisenchantYields,
            HunterPets: character.HunterPets,
            QuestItemNeeds: character.QuestItemNeeds,
            GatheringNodes: character.GatheringNodes,
            QuestRewardOffers: character.QuestRewardOffers,
            ActiveBuffs: supplemental?.Preparation.GetValueOrDefault(character.Id)?.ActiveBuffs,
            PersonalWorldBuffs: supplemental?.Preparation.GetValueOrDefault(character.Id)?.PersonalWorldBuffs,
            RareSightings: character.RareSightings,
            PvpProgress: supplemental?.Pvp.GetValueOrDefault(character.Id),
            SpecSnapshot: supplemental?.Specs.GetValueOrDefault(character.Id),
            AddonCost: supplemental?.AddonCosts.GetValueOrDefault(character.Id),
            ObserverErrors: supplemental?.ObserverErrors.GetValueOrDefault(character.Id),
            RecipeVendorSightings: supplemental?.RecipeVendors.GetValueOrDefault(character.Id),
            ProfessionSkillLines: character.ProfessionSkillLines?.ToExport(),
            GuildBank: supplemental?.Inventories.GuildBanks.GetValueOrDefault(character.Id),
            Companions: character.Companions,
            Titles: character.Titles,
            Toys: character.Toys,
            ClientBuild: character.ClientBuild is { HardcoreActive: not null } build ? build : null)
        {
            RepeatableQuests = character.RepeatableQuests,
            RecipeBands = supplemental?.RecipeBands.GetValueOrDefault(character.Id),
            ItemSetProgress = supplemental?.ItemSets.GetValueOrDefault(character.Id),
            PlaySessions = supplemental?.PlaySessions.GetValueOrDefault(character.Id),
            WeaponSkillLines = character.WeaponSkillLines
        },
        character.Region, character.Ruleset);

    // The character rows are in batch order. Each observation keeps the source that first recorded it.
    static AccountExport WithWorldBuffs(AccountExport export, CharacterDetail[] batch, Dictionary<CharacterId, CharacterWorldBuffs> worldBuffs) =>
        export with
        {
            Characters = export.Characters.Zip(batch, (character, detail) => worldBuffs.TryGetValue(detail.Id, out var buffs)
                ? character with
                {
                    Sections = character.Sections with
                    {
                        WorldBuffs = new(ExportedWorldBuffs.CurrentVersion, buffs.Completeness, buffs.ObservedAt, [.. buffs.Buffs], buffs.Source)
                    }
                }
                : character).ToArray()
        };

    static ExportedInventory? Bag(InventorySection? section, DatedStorageCapacity? capacity, InventoryContainer container)
    {
        // Free-only adapter readings are not representable in the v1 account export contract.
        var items = section is null ? null : new ExportedInventory(Completeness: section.Completeness, ObservedAt: section.ObservedAt, Items: section.Items);
        if (capacity is not { ObservedAt: { } at } || !capacity.Slots.IsValid(container)) return items;
        return (items ?? new ExportedInventory(Completeness: SectionCompleteness.Unknown, ObservedAt: null, Items: null)) with
        {
            Capacity = capacity.Slots,
            CapacityObservedAt = at,
            CapacitySource = capacity.Source?.Value ?? "forever-atlas-addon"
        };
    }

    static ExportedInventory? Inbox(InventorySection? section, CharacterObservedMail? inbox) =>
        inbox is not { ObservedAt: { } at, Completeness: not SectionCompleteness.Unknown } ? null :
            new(Completeness: section?.Completeness ?? SectionCompleteness.Unknown, ObservedAt: section?.ObservedAt, Items: section?.Items,
                Mails: inbox.Mails, Inbox: new(ObservedAt: at, Completeness: inbox.Completeness, Source: inbox.Source,
                    AttachedMoneyComplete: inbox.AttachedMoneyComplete));
}

/// <summary>
/// What reading a workspace found. The sections are never cut to fit: a section over an import's limit is named, and
/// the caller decides what that means. A download refuses; a merge compares against the workspace as it is.
/// </summary>
/// <param name="Export">The workspace's sections, or null when the workspace is not there.</param>
/// <param name="OverLimit">Sections found to hold more than an import accepts.</param>
internal sealed record WorkspaceExportRead(WorkspaceExport? Export, ExportOverLimit[] OverLimit)
{
    public static readonly WorkspaceExportRead NotThere = new(null, []);
}

/// <summary>A section the workspace holds more of than an import accepts.</summary>
public record ExportOverLimit(string Section, int Count, int Limit);

/// <summary>
/// The portable workspace file. Workspace import (ADR 0136) reads every section listed in
/// <c>WorkspaceImportFile.HandledSections</c>; add a new section there when it is added here.
/// </summary>
/// <param name="GearSets">Imported gear sets per character, keyed like the characters in the account exports. Absent when there are none.</param>
/// <param name="MailRoutingRules">Mail routing rules as entered. Absent when there are none.</param>
/// <param name="DealPreferences">Market deal thresholds and excluded items as set. Absent when none were set.</param>
/// <param name="NotificationDelivery">Quiet hours and grouping as set. Absent when never set.</param>
/// <param name="GoldGoals">Open gold goals as set. Absent when there are none.</param>
/// <param name="CollectionGoals">Open collection targets with their manual acquired marks. Absent when there are none.</param>
/// <param name="ReputationGoals">Open reputation goals per character. Absent when there are none.</param>
/// <param name="GearUpgradeGoals">Open gear upgrade goals per character. Absent when there are none.</param>
/// <param name="AccountGoals">The account goal tree as it stands now (ADR 0143). Absent when there are none.</param>
/// <param name="Reminders">Open reminders. Absent when there are none.</param>
/// <param name="SellPreferences">Sell thresholds changed from the defaults and the keep items. Absent when neither was set.</param>
/// <param name="Watchlist">Watched items with their alert bands. Absent when none are watched.</param>
/// <param name="PriceSourcePreferences">The ranked price sources. Absent while the default ranking is in use.</param>
/// <param name="PlanningPreferences">The planning preferences. Absent when never set.</param>
/// <param name="LevelingPreferences">Chosen leveling preferences per character. Absent when none were chosen.</param>
/// <param name="AccessibilityPreferences">The accessibility display preferences. Absent when never set.</param>
/// <param name="GoalDeadlineLead">The goal deadline notification lead days. Absent when the default applies.</param>
/// <param name="WeekBlocks">Blocks the player planned on the Agenda week (ADR 0158). Absent when there are none.</param>
/// <param name="SectionSourcePreferences">Pinned section sources per character (ADR 0151). Absent when nothing is pinned.</param>
/// <param name="CharacterIdentityDecisions">Confirmed identity links, dismissed link suggestions and archived characters (ADR 0160). Absent when the player made none.</param>
/// <param name="WantedItems">Player-entered wanted items (ADR 0170). Absent when there are none.</param>
/// <param name="CharacterIdentities">The workspace identity of every exported character, so character ids in the other sections can be mapped on import. Absent in files written before ADR 0136.</param>
/// <param name="CharacterRoles">Player-assigned roles per character (ADR 0169). Absent when there are none.</param>
/// <param name="CharacterGoldReserves">Explicit reserves per character (ADR 0173). Absent when there are none.</param>
/// <param name="RestockTemplates">Player-defined class and role templates (ADR 0185). Absent when there are none.</param>
/// <param name="ProductionPlans">Saved production plans that are not archived, as last computed (ADR 0200). Absent when there are none.</param>
/// <param name="CurrencyHistory">Retained dated currency balance observations per character (ADR 0200). Absent when there are none.</param>
/// <param name="PlaceNotes">Player-entered place notes (ADR 0209). Absent when there are none.</param>
/// <param name="GdkpCash">Active manual GDKP movements (ADR 0208). Absent when there are none.</param>
/// <param name="PvpBonusWeekNote">The optional player-entered holiday bonus week note (ADR 0214).</param>
/// <param name="CombatLogs">Own-character combat log receipts (ADR 0217). Absent when there are none.</param>
/// <param name="GearTargets">Player-entered gear targets (ADR 0221). Absent when there are none.</param>
/// <param name="FarmSessions">Own-character farm sessions and their recorded facts, when present.</param>
/// <param name="GuildPoints">Player-entered guild points history (ADR 0254). Absent when empty.</param>
/// <param name="PlayWindows">The player's stated weekly play windows (ADR 0262). Absent when none are stated.</param>
/// <param name="OpportunityPlans">Plans and intended allocations. Restricted evidence is omitted (ADR 0239).</param>
/// <param name="BuyRules">Player-authored Deal watch rules. No scan evidence or checklist state is exported.</param>
/// <param name="WatchlistGroups">The active named watchlist groups. Memberships and tags travel with watched entries.</param>
public record WorkspaceExport(int SchemaVersion, bool IsDemo, AccountExport[] AccountExports, DropTargetExport[]? DropTargets = null, ExportedGearSets[]? GearSets = null, RestockProfileExport[]? RestockProfiles = null,
    MailRoutingRuleExport[]? MailRoutingRules = null,
    DealPreferencesExport? DealPreferences = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] NotificationDeliveryExport? NotificationDelivery = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedCharacterIdentity[]? CharacterIdentities = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GoldGoalExport[]? GoldGoals = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CollectionGoalExport[]? CollectionGoals = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ReputationGoalExport[]? ReputationGoals = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GearUpgradeGoalExport[]? GearUpgradeGoals = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AccountGoalExport[]? AccountGoals = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ReminderExport[]? Reminders = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SellPreferencesExport? SellPreferences = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WatchlistEntryExport[]? Watchlist = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PriceSourcePreferenceExport? PriceSourcePreferences = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlanningPreferencesExport? PlanningPreferences = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LevelingPreferencesExport[]? LevelingPreferences = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AccessibilityPreferencesExport? AccessibilityPreferences = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GoalDeadlineLeadExport? GoalDeadlineLead = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WeekBlockExport[]? WeekBlocks = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SectionSourcePreferenceExport[]? SectionSourcePreferences = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CharacterIdentityDecisionsExport? CharacterIdentityDecisions = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CharacterRolesExport[]? CharacterRoles = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WantedItemExport[]? WantedItems = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CharacterGoldReserveExport[]? CharacterGoldReserves = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RestockTemplateExport[]? RestockTemplates = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SavedPlanExport[]? ProductionPlans = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CurrencyHistoryExport[]? CurrencyHistory = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlaceNoteExport[]? PlaceNotes = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GdkpCashExport[]? GdkpCash = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PvpBonusWeekNoteExport? PvpBonusWeekNote = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CombatLogCapture[]? CombatLogs = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GearTargetExport[]? GearTargets = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PrepWindowExport[]? PrepWindows = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] FarmSessionExport[]? FarmSessions = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SoftReserveExport[]? SoftReserves = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GuildPointExport[]? GuildPoints = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PlayWindowExport[]? PlayWindows = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpportunityPlanExport[]? OpportunityPlans = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OwnMailTransferExport[]? OwnMailTransfers = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpportunityLedgerLinkExport[]? OpportunityLedgerLinks = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LootAddonExport[]? LootAddonHistory = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] JournalNoteExport[]? JournalNotes = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WeeklyReflection[]? WeeklyReflections = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] TalentPlansExport[]? TalentPlans = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] BuyRule[]? BuyRules = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RosterPlanExport[]? RosterPlans = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WatchlistGroup[]? WatchlistGroups = null)
{
    /// <summary>Player-entered encounter prep notes, one per instance, boss and build.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public EncounterPrepNote[]? EncounterPrepNotes { get; init; }

    /// <summary>Player-authored reputation turn-in recipes and optional observation times.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TurnInRecipe[]? ReputationTurnIns { get; init; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement> FeatureSections { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Player-authored routes, including immutable versions retained by linked sessions.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AuthoredFarmRoute[]? FarmRoutes { get; init; }

    /// <summary>Private addon setup entries. Omitted from advisory snapshots and shareable exports.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AddonSetupExport[]? AddonSetupVault { get; init; }

    /// <summary>Optional trainer service names tracked per character.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TrackedWeaponTypesExport[]? TrackedWeaponTypes { get; init; }

    /// <summary>Optional player-entered profession specialization notes per character.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ProfessionSpecializationsExport[]? ProfessionSpecializations { get; init; }

    /// <summary>Optional player-defined groups of interchangeable consumables.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ConsumableGroupExport[]? ConsumableGroups { get; init; }
}

/// <summary>A plan and cash flow reference, never a second copy of the ledger fact.</summary>
public record OpportunityLedgerLinkExport(string CandidateKey, string LedgerEntryId)
{
    internal static OpportunityLedgerLinkExport[] From(IEnumerable<OpportunityPlans> plans, IEnumerable<LedgerLine> lines)
    {
        var eligible = lines.Where(OpportunityLedgerCash.CanAttribute).Select(line => line.Key).ToHashSet(StringComparer.Ordinal);
        return [.. plans.SelectMany(plan => plan.LedgerEntryIds.Where(eligible.Contains).Select(key => new OpportunityLedgerLinkExport(plan.CandidateKey, key)))
            .OrderBy(link => link.CandidateKey, StringComparer.Ordinal).ThenBy(link => link.LedgerEntryId, StringComparer.Ordinal)];
    }

    internal static string FarmKey(string key, IReadOnlyDictionary<Guid, Guid> sessions) =>
        key.Length >= 39 && key.StartsWith("farm:", StringComparison.Ordinal) && Guid.TryParseExact(key.AsSpan(5, 32), "N", out var stream) &&
            sessions.TryGetValue(stream, out var portable) && int.TryParse(key.AsSpan(38), out var index)
            ? CashFlowKeys.Farm(portable, index) : key;
}

public record OpportunityPlanExport(string CandidateKey, OpportunityPlanScenario Scenario,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? ValidUntil,
    OpportunityItemClaim[] ItemClaims, long GoldBudgetCopper, DateTimeOffset AdoptedAt, OpportunityPlanState State, bool EvidenceExpired,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] OpportunityPlanEvidence? Evidence)
{
    internal static OpportunityPlanExport From(OpportunityPlans plan)
    {
        var evidence = plan.Evidence is { } found && found.CanExport() ? found : null;
        return new(plan.CandidateKey, plan.Scenario, evidence?.ValidUntil, plan.ItemClaims, plan.GoldBudgetCopper,
            plan.AdoptedAt, plan.State, plan.EvidenceExpired, evidence);
    }
}

public record RestockTemplateExport(Guid Id, string Name, string? Class, CharacterRole? Role, RestockTemplateTarget[] Items, DateTimeOffset SavedAt)
{
    internal static RestockTemplateExport From(RestockTemplate template) =>
        new(template.Id.Value, template.Name, template.Class, template.Role, template.Items, template.SavedAt);
}

public record WantedItemExport(Guid OwnerId, int ItemId, long? TargetCopper, string? Note);

public record GearTargetExport(Guid CharacterId, int Slot, int ItemId)
{
    internal static GearTargetExport[]? From(GearTargetList? list) => list?.Targets is { Length: > 0 } targets
        ? [.. targets.OrderBy(target => target.CharacterId.Value).ThenBy(target => target.Slot).ThenBy(target => target.ItemId)
            .Select(target => new GearTargetExport(target.CharacterId.Value, target.Slot, target.ItemId))]
        : null;
}

public record ExportedGearSets(SourceCharacterKey CharacterKey, CharacterName CharacterName, GearSet[] Sets);

/// <summary>Which exported character a workspace character id stood for.</summary>
public record ExportedCharacterIdentity(Guid CharacterId, AccountAlias AccountAlias, SourceCharacterKey CharacterKey);
