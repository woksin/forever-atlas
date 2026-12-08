using Cratis.Types;
using ForeverAtlas.Workspaces.Workspace.Backup;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Agenda.PlaySessions.Observing;
using ForeverAtlas.Characters.Preparation;
using System.Net;
using System.Text.Json.Serialization;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Agenda.Mailbox.Expiring;
using ForeverAtlas.Exporting;
using ForeverAtlas.Market.Opportunities.Plans;
using ForeverAtlas.Professions.Recipes.Bands;
using ForeverAtlas.Progression.Gear.ItemSets.Listing;
using ForeverAtlas.Progression.Gear.ItemSets.Observing;
using ForeverAtlas.Progression.Quests.Watching;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Agenda.WorldBuffs.Observing;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Roster.Currencies.History;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Talents.SpecSnapshot;
using ForeverAtlas.Characters.Travel.FlightMaps;
using ForeverAtlas.Characters.Travel.Hearth;
using ForeverAtlas.Agenda.RealmClock.Reading;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Inventory.GuildBank.Reference;
using ForeverAtlas.Inventory.Storage.Capacity;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Inventory.OutgoingMail.Transit;
using ForeverAtlas.Progression.Leveling.Experience;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Progression.Pvp.Observing;
using ForeverAtlas.Settings.Coverage.ObserverErrors;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Workspaces.Workspace.Import;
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
    readonly WorkspaceExportReader _reader = new(db, readModels, clock, json.Value.JsonSerializerOptions, sections);
    readonly FarmSessionBackupReader _farmSessions = new(eventLog, eventTypes);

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
internal sealed class WorkspaceExportReader(ForeverAtlasDbContext db, IReadModels readModels, TimeProvider clock, JsonSerializerOptions json, IInstancesOf<IWorkspaceBackupSection>? sections = null)
{
    internal IWorkspaceBackupSection[] Sections => sections?.ToArray() ?? [];

    IWorkspaceBackupSection[] OrderedSections => sections is null
        ? []
        : WorkspaceBackupSectionOrder.OrderSections(sections, WorkspaceImportFile.HandledSections);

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
        var orderedSections = OrderedSections;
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
        var currencyHistory = new List<CurrencyHistoryExport>();
        foreach (var character in characters.OrderBy(character => character.Id.Value))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (CurrencyHistoryExport.From(character.Id.Value, await readModels.GetInstanceById<CharacterCurrencyHistory>(character.Id.Value).WaitAsync(cancellationToken)) is { } history)
                currencyHistory.Add(history);
        }

        var overLimitFound = new List<ExportOverLimit>();
        AccountExport[] pages = [.. accounts, .. catalogPages, .. timerPages, .. lootPages, .. clientPages];
        if (pages.Length > WorkspaceImportLimits.MaxAccountExports)
            overLimitFound.Add(new("accountExports", pages.Length, WorkspaceImportLimits.MaxAccountExports));
        var export = new WorkspaceExport(2, workspace.IsDemo, pages,
            // The sections name characters by workspace identity; this is what lets an import find them again.
            CharacterIdentities: characters.Count == 0 ? null
                : [.. characters.Select(character => new ExportedCharacterIdentity(character.Id.Value, character.AccountAlias ?? alias, CharacterKey(character)))],
            CharacterIdentityDecisions: CharacterIdentityDecisionsExport.From(characters, await readModels.GetInstanceById<CharacterIdentityLedger>(workspaceId).WaitAsync(cancellationToken)),
            CurrencyHistory: currencyHistory.Count == 0 ? null : [.. currencyHistory]);
        // The merge snapshot is what neither flag asks for; a private export carries the journal, a stored backup the addon vault.
        var audience = includePrivateJournal ? BackupAudience.PrivateExport : includeAddonSetupVault ? BackupAudience.StoredBackup : BackupAudience.MergeSnapshot;
        var capture = new BackupCaptureContext(id, [.. characters.Select(character => new BackupCharacter(character.Id.Value, character.RetiredAt is not null))],
            characters.Select(character => character.Id.Value).ToHashSet(), audience, workspace.IsDemo, json);
        foreach (var section in orderedSections)
        {
            var value = await section.Capture(capture, cancellationToken);
            if (value is { } captured) export.FeatureSections.Add(section.Name, captured);
            // A limit that does not depend on the written value is reported whether or not a value was written.
            overLimitFound.AddRange(section.OverLimits(value, capture));
        }
        return new(export, [.. overLimitFound]);
    }

    /// <summary>The limits the workspace is over when exported to the audience; a stored backup also carries what a download leaves out.</summary>
    internal async Task<ExportOverLimit[]> OverLimitAsync(Guid workspaceId, CancellationToken cancellationToken, FarmSessionBackupReader? farmSessions = null,
        BackupAudience audience = BackupAudience.PrivateExport)
    {
        var orderedSections = OrderedSections;
        WorkspaceId id = workspaceId;
        var characters = await db.CharacterDirectory.Where(character => character.WorkspaceId == id)
            .Select(character => new { character.Id, character.RetiredAt }).ToArrayAsync(cancellationToken);
        var capture = new BackupCaptureContext(id, [.. characters.Select(character => new BackupCharacter(character.Id.Value, character.RetiredAt is not null))],
            characters.Select(character => character.Id.Value).ToHashSet(), audience, false, json);
        return await SectionLimits(orderedSections, capture, cancellationToken);
    }

    /// <summary>What each section reports over its limit when captured for the context's audience.</summary>
    internal static async Task<ExportOverLimit[]> SectionLimits(IEnumerable<IWorkspaceBackupSection> sections, BackupCaptureContext capture, CancellationToken cancellationToken)
    {
        var limits = new List<ExportOverLimit>();
        foreach (var section in sections)
            limits.AddRange(section.OverLimits(await section.Capture(capture, cancellationToken), capture));
        return [.. limits];
    }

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
/// The portable workspace file. The envelope (account exports, character identities and decisions, currency history) is typed here;
/// every other section is written by its discovered <see cref="IWorkspaceBackupSection"/> into <see cref="FeatureSections"/>.
/// </summary>
/// <param name="CharacterIdentityDecisions">Confirmed identity links, dismissed link suggestions and archived characters (ADR 0160). Absent when the player made none.</param>
/// <param name="CharacterIdentities">The workspace identity of every exported character, so character ids in the other sections can be mapped on import. Absent in files written before ADR 0136.</param>
/// <param name="CurrencyHistory">Retained dated currency balance observations per character (ADR 0200). Absent when there are none.</param>
public record WorkspaceExport(int SchemaVersion, bool IsDemo, AccountExport[] AccountExports,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedCharacterIdentity[]? CharacterIdentities = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CharacterIdentityDecisionsExport? CharacterIdentityDecisions = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CurrencyHistoryExport[]? CurrencyHistory = null)
{
    [JsonExtensionData]
    public Dictionary<string, JsonElement> FeatureSections { get; init; } = new(StringComparer.OrdinalIgnoreCase);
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

/// <summary>Which exported character a workspace character id stood for.</summary>
public record ExportedCharacterIdentity(Guid CharacterId, AccountAlias AccountAlias, SourceCharacterKey CharacterKey);
