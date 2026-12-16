using System.Diagnostics.CodeAnalysis;
using ForeverAtlas.Characters.Preparation;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Arc.Validation;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.EventSequences;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Accounts.Import.History;
using ForeverAtlas.Characters.Identity;
using ForeverAtlas.Characters.Journal.InGame;
using ForeverAtlas.Characters.Journal.Listing;
using ForeverAtlas.Characters.Talents.SpecSnapshot;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.Listing;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Inventory.ItemCatalog;
using ForeverAtlas.Inventory.ItemCatalog.Listing;
using ForeverAtlas.Ledger.OwnTransfers;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.Importing;

[Command]
public record ImportAccountExport(WorkspaceId WorkspaceId, [property: NotAudited] AccountExport Export, bool? ViaConnector = null) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is not null && !string.IsNullOrWhiteSpace(Export?.BatchId)
        ? ImportBatchId.For(WorkspaceId, Export.BatchId)
        : EventSourceId.Unspecified;

    public Result<ImportWorkspaceDecision, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (workspace is { IsDeleted: true })
            return ValidationResult.Error("This workspace has been deleted.", [nameof(WorkspaceId)]);
        if (workspace is null && ViaConnector is true)
            return ValidationResult.Error("Pair the connector with an existing workspace.", [nameof(WorkspaceId)]);
        if (ViaConnector is true && workspace?.IsDemo is true)
            return ValidationResult.Error("Choose a real workspace for connector imports.", [nameof(WorkspaceId)]);
        return new ImportWorkspaceDecision(workspace is not null, workspace?.ItemInfo ?? [], workspace?.LootWindowIds?.Select(id => id.Value).ToArray() ?? [], workspace?.IdentityRoutes, workspace?.ClientObservations, SpecSnapshots: workspace?.SpecSnapshots, AuctionPosts: workspace?.AuctionPosts);
    }

    [Unprotected("The receipt lookup skips notes that are already imported; Chronicle enforces uniqueness. The injected workspace, journal and batch still guard the append.")]
    public async Task<(ImportAccountExportOutcome, IEnumerable<EventForEventSourceId>)> Handle(
        ImportBatch? existing, ImportWorkspaceDecision workspace, [LookUpBy(nameof(WorkspaceId))] JournalNoteBook? book,
        ICommandPipeline pipeline, CancellationToken cancellationToken, IHttpContextAccessor requests, IEventLog log, IEventTypes eventTypes)
    {
        // A recorded batch may still contain notes that did not fit. Retry only those notes, not the other observations.
        var (outcome, notes) = await new QuickNoteImport(new(log, eventTypes)).Plan(
            this, IdentityRoutes.Resolver(workspace.IdentityRoutes), book, cancellationToken);
        if (existing is not null) return (outcome, notes);

        var observations = Translate(workspace);
        if (!BuffEvidence.CanReadPersonalLog(requests.HttpContext))
            observations = observations.Where(observation => observation.Event is not PersonalWorldBuffGainsObserved);
        observations = await WithoutCompletedTransfers(observations, pipeline, cancellationToken);
        return (outcome, observations.Concat(notes));
    }

    internal IEnumerable<EventForEventSourceId> Translate(ImportWorkspaceDecision workspace)
    {
        // A confirmed link decides the stream once, when the batch is first recorded; the same batch is never recorded twice.
        var route = IdentityRoutes.Resolver(workspace.IdentityRoutes);
        var translated = ImportTranslation.Translate(WorkspaceId, Export, isDemo: false, viaConnector: ViaConnector, route: route);
        var updates = NewItemObservations(workspace.ItemInfo);
        var loot = NewLootWindows(workspace.LootWindowIds);
        var clientObservations = NewClientObservations(workspace).ToArray();
        var specs = SpecSnapshotChanges.From(Export.Characters,
            character => route(CharacterId.For(WorkspaceId, Export.AccountAlias, character.SourceCharacterKey)), workspace.SpecSnapshots);
        if (specs.Length > 0)
        {
            var batchId = ImportBatchId.For(WorkspaceId, Export.BatchId);
            translated = translated.Concat(specs.Select(entry => new EventForEventSourceId(entry.CharacterId,
                new CharacterSpecObserved(WorkspaceId, batchId, entry.Snapshot))));
        }
        var (accepted, auctionPosts) = AuctionPostWatermarks.Accept(translated, Export, workspace.AuctionPosts);
        translated = accepted;
        if (workspace.ShouldIndex || updates.Length + loot.Length + clientObservations.Length + specs.Length + auctionPosts.Length > 0)
            translated = translated.Append(WorkspaceImportIndexed.For(WorkspaceId, Export, route, specs.Length > 0 ? specs : null,
                auctionPosts.Length > 0 ? auctionPosts : null));

        if (updates.Length > 0)
        {
            translated = translated.Concat(updates.Select(update => new EventForEventSourceId(update.Id, new ItemInfoObserved(WorkspaceId, update.Item))))
                .Append(new(WorkspaceId, new WorkspaceItemInfoIndexed([.. updates.Select(update => new WorkspaceItemInfoEntry(update.Id.Value, update.Item.ObservedAt))])));
        }
        translated = translated.Concat(clientObservations);
        if (loot.Length == 0) return translated;
        var provenance = new LootLogProvenance(ImportBatchId.For(WorkspaceId, Export.BatchId), Export.Source.Id, Export.Source.Version, Export.Game.Build);
        return translated.Concat(loot.Select(entry => new EventForEventSourceId(entry.Id, new LootWindowObserved(WorkspaceId, entry.Window, provenance))))
            .Append(new(WorkspaceId, new WorkspaceLootWindowsIndexed([.. loot.Select(entry => entry.Id.Value)])));
    }

    static async Task<IEnumerable<EventForEventSourceId>> WithoutCompletedTransfers(
        IEnumerable<EventForEventSourceId> observations, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var pending = new List<EventForEventSourceId>();
        foreach (var observation in observations)
        {
            if (observation.Event is OwnMailTransferCompleted)
            {
                CheckOwnMailTransferPresence.RequireReadProtection();
                var check = await pipeline.Execute(new CheckOwnMailTransferPresence(new OwnMailTransferId(Guid.Parse(observation.EventSourceId.Value))), cancellationToken);
                if (!check.IsSuccess)
                    throw new OwnMailTransferPresenceCheckFailed(check);
                if (check.ResponsePayload is not bool completed)
                    throw new InvalidOperationException("The own mail transfer presence check did not return a decision.");
                if (completed)
                    continue;
            }
            pending.Add(observation);
        }
        return pending;
    }

    IEnumerable<EventForEventSourceId> NewClientObservations(ImportWorkspaceDecision workspace)
    {
        var retained = workspace.ClientObservations ?? WorkspaceClientObservations.Empty;
        if (retained.NewCalendar(Export.EventCalendar, workspace.IsMerge) is { } calendar)
            yield return new(WorkspaceId, calendar);
        if (retained.NewCapabilities(Export.ApiCapabilities) is { } capabilities)
            yield return new(WorkspaceId, capabilities);
    }

    (ItemInfoId Id, ItemInfoObservation Item)[] NewItemObservations(WorkspaceItemInfoEntry[] itemInfo)
    {
        if (Export.Items is not { Length: > 0 } items) return [];
        var retained = itemInfo.ToDictionary(item => item.Id, item => item.ObservedAt);
        return [.. items.Select(item => (Id: ItemInfoId.For(WorkspaceId, item.ItemId), Item: item))
            .Where(update => retained.GetValueOrDefault(update.Id.Value) < update.Item.ObservedAt)];
    }

    (LootWindowId Id, LootWindowObservation Window)[] NewLootWindows(Guid[] retained)
    {
        if (Export.LootLog is not { Windows.Length: > 0 } log) return [];
        var known = retained.ToHashSet();
        return [.. log.Windows.Select(window => (Id: LootWindowId.For(WorkspaceId, window.RecordId), Window: window))
            .Where(row => !known.Contains(row.Id.Value))];
    }

    public sealed record ImportWorkspaceDecision(
        bool ShouldIndex, WorkspaceItemInfoEntry[] ItemInfo, Guid[] LootWindowIds, CharacterIdentityRoute[]? IdentityRoutes = null,
        WorkspaceClientObservations? ClientObservations = null, bool IsMerge = false,
        SpecSnapshotIndexEntry[]? SpecSnapshots = null, AuctionPostWatermark[]? AuctionPosts = null);
}

public record ImportAccountExportOutcome(int SkippedQuickNotes);

[Command, ProtocolOnly]
internal sealed record CheckOwnMailTransferPresence(OwnMailTransferId TransferSource)
{
    public bool Handle([LookUpBy(nameof(TransferSource))] OwnMailTransferPresence? transfer)
    {
        RequireReadProtection();
        return transfer?.Completed == true;
    }

    // The import and the nested check resolve their effective protection independently.
    internal static void RequireReadProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }
}

internal sealed class OwnMailTransferPresenceCheckFailed(CommandResult result) : Exception("The own mail transfer presence check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class OwnMailTransferPresenceCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = context.Type == typeof(ImportAccountExport) && exception is OwnMailTransferPresenceCheckFailed failure
            ? failure.Result
            : null;
        return result is not null;
    }
}

public class ImportAccountExportValidator : CommandValidator<ImportAccountExport>
{
    public ImportAccountExportValidator() : this(false) { }

    internal ImportAccountExportValidator(bool workspaceSnapshot)
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        // Generated load data and a player's observations never share a workspace (ADR 0197).
        RuleFor(command => command.WorkspaceId).Must(workspace => !Stress.StressWorkspace.Is(workspace)).WithMessage(Stress.StressWorkspace.Refusal);
        RuleFor(command => command.Export).NotNull().DependentRules(() =>
        {
            RuleFor(command => command.Export.SchemaVersion).Equal(1);
            RuleFor(command => command.Export.BatchId).NotEmpty();
            RuleFor(command => command.Export.AccountAlias).NotNull();
            RuleFor<AccountAlias>(command => command.Export.AccountAlias).Must(alias => HasSourceIdentity(alias?.Value))
                .When(command => command.Export.Characters?.Any(character => character?.Sections is { Mounts: not null } or { Companions: not null } or { Titles: not null } or { Toys: not null } or { InstanceEntries: not null } or { InstanceRecaps: not null } or { DisenchantYields: not null } or { HunterPets: not null } or { RareSightings: not null } or { QuestRewardOffers: not null } or { GatheringNodes: not null } or { QuestItemNeeds: not null } or { RepeatableQuests: not null } or { ForeverProgression: not null } or { PlayedTime: not null } or { OutgoingMail: not null } or { XpGains: not null } or { Deaths: not null } or { PvpProgress: not null } or { TrainerVisits: not null } or { WatchedQuests: not null } or { OwnLoot: not null } or { GuildBank: not null } or { RecipeVendorSightings: not null } or { ProfessionSkillLines: not null } or { WeaponSkillLines: not null } or { ItemSetProgress: not null } or { QuickNotes: not null }) is true);
            RuleFor(command => command.Export.Source).NotNull();
            RuleFor(command => command.Export.Game).NotNull();
            RuleFor(command => command.Export.Items).Must(ValidItemInfo);
            RuleFor(command => command.Export.LootLog).Must((command, log) => ValidLootLog(command.Export, log));
            RuleFor(command => command.Export.WorldBuffTimers).Must(timers => timers is null || timers.IsValid());
            RuleFor(command => command.Export.EventCalendar).Must(ValidCalendar);
            RuleFor(command => command.Export.ApiCapabilities).Must(ValidCapabilities);
            RuleFor(command => command.Export.Characters)
                .Must((command, characters) => ValidCharacterCount(command, characters, workspaceSnapshot))
                .WithMessage("An account export must contain 1 to 200 characters.")
                .DependentRules(() => RuleForEach(command => command.Export.Characters).NotNull()
                    .Must((command, character) => ExportedOwnMailTransfer.ValidCharacter(command.Export, character))
                    .WithMessage("The completed own mail transfer evidence is invalid.")
                    .Must((command, character) => character is null || QuickNoteImport.Valid(command.Export, character))
                    .WithMessage("The in-game journal notes are invalid.").ChildRules(character =>
                {
                    character.RuleFor(value => value.SourceCharacterKey).NotNull();
                    character.RuleFor(value => value.SourceCharacterKey).Must(key => HasSourceIdentity(key?.Value))
                        .When(value => value?.Sections is { Mounts: not null } or { Companions: not null } or { Titles: not null } or { Toys: not null } or { InstanceEntries: not null } or { InstanceRecaps: not null } or { DisenchantYields: not null } or { HunterPets: not null } or { RareSightings: not null } or { QuestRewardOffers: not null } or { GatheringNodes: not null } or { QuestItemNeeds: not null } or { RepeatableQuests: not null } or { ForeverProgression: not null } or { PlayedTime: not null } or { OutgoingMail: not null } or { XpGains: not null } or { Deaths: not null } or { PvpProgress: not null } or { TrainerVisits: not null } or { WatchedQuests: not null } or { OwnLoot: not null } or { GuildBank: not null } or { RecipeVendorSightings: not null } or { ProfessionSkillLines: not null } or { WeaponSkillLines: not null } or { ItemSetProgress: not null } or { ActiveBuffs: not null } or { PersonalWorldBuffs: not null });
                    character.RuleFor(value => value.Name).NotNull();
                    character.RuleFor(value => value.Sections).NotNull().ChildRules(sections =>
                    {
                        sections.RuleFor(value => value.Bags).Must(ValidInventory).Must(ValidVendorPrices)
                            .Must(section => section?.HasValidCapacity(InventoryContainer.Bags) ?? true)
                            .Must(section => section?.HasValidBagBindings(InventoryContainer.Bags) ?? true);
                        sections.RuleFor(value => value.Bank).Must(ValidInventory).Must(ValidVendorPrices)
                            .Must(section => section?.HasValidCapacity(InventoryContainer.Bank) ?? true)
                            .Must(section => section?.HasValidBagBindings(InventoryContainer.Bank) ?? true);
                        sections.RuleFor(value => value.GuildBank).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.Mail).Must(ValidInventory)
                            .Must(section => section?.Capacity is null && section?.Items?.Any(item => item?.VendorSellCopper is not null) is not true);
                        sections.RuleFor(value => value.Mail).Must(ValidMailExpiries)
                            .Must(section => section?.HasValidBagBindings(InventoryContainer.Mail) ?? true);
                        sections.RuleFor(value => value.Auctions).Must(ValidAuctions);
                        sections.RuleFor(value => value.AuctionPosts).Must(ValidAuctionPosts);
                        sections.RuleFor(value => value.AuctionMail).Must(ValidAuctionMail);
                        sections.RuleFor(value => value.Equipment).Must(ValidEquipment);
                        sections.RuleFor(value => value.RepairQuote).Must(quote => quote is null || quote.IsValid());
                        sections.RuleFor(value => value.AddonCost).Must(ValidAddonCost);
                        sections.RuleFor(value => value.Professions).Must(ValidProfessions);
                        sections.RuleFor(value => value.Recipes).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.RecipeBands).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.RecipeVendorSightings).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.ProfessionSkillLines).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.WeaponSkillLines).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.ItemSetProgress).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.Lockouts).Must(ValidLockouts);
                        sections.RuleFor(value => value.RepeatableQuests).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.QuestItemNeeds).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.GatheringNodes).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.QuestRewardOffers).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.RareSightings).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.HunterPets).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.DisenchantYields).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.InstanceRecaps).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.InstanceEntries).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.ActiveBuffs).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.PersonalWorldBuffs).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.WorldBuffs).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.PlayedTime).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.XpGains).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.Deaths).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.TrainerVisits).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.Companions).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.Titles).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.Toys).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.OwnLoot).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.WatchedQuests).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.OutgoingMail).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.PvpProgress).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.Quests).Must(section => section is null ||
                            WithinSectionLimit(section.Completed, MaximumQuestRows) && WithinSectionLimit(section.Active, MaximumQuestRows) &&
                            WithinSectionLimit(section.ActiveNames, 200)).WithMessage("The quest section contains too many rows.");
                        sections.RuleFor(value => value.Reputation).Must(section => section is null || WithinSectionLimit(section.Factions))
                            .WithMessage("The reputation section contains too many factions.").Must(ValidStandingRows);
                        sections.RuleFor(value => value.Attunements).Must(section => section is null || WithinSectionLimit(section.Attunements))
                            .WithMessage("The attunement section contains too many rows.");
                        sections.RuleFor(value => value.ForeverProgression).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.Talents).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.SpecSnapshot).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.ClientBuild).Must(ValidClientBuild);
                        sections.RuleFor(value => value.ObserverErrors).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.Hearth).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.RealmClock).Must(section => section is null || section.IsValid());
                        sections.RuleFor(value => value.FlightMaps).Must(ExportedFlightMap.ValidCollection);
                        sections.RuleFor(value => value.Mounts).Must(section => section is null || section.IsPositiveSnapshot());
                        sections.RuleFor(value => value.Currency).Must(ValidCurrency).WithState(_ => "currency-observation");
                        sections.RuleFor(value => value.CurrencyBalances).Must(balances => balances?.IsValid() ?? true).WithState(_ => "currency-balances-observation");
                    });
                }));
        });
    }

    static bool ValidCharacterCount(ImportAccountExport command, IEnumerable<ExportedCharacter>? characters, bool workspaceSnapshot)
    {
        var count = characters?.Take(201).Count();
        return count is >= 1 and <= 200 || (count == 0 && (IsCatalogPage(command) || IsWorldBuffTimerPage(command) || IsClientObservationPage(command) ||
            (workspaceSnapshot && command.Export.LootLog is { Windows.Length: > 0 })));
    }

    static bool IsCatalogPage(ImportAccountExport command) => command.ViaConnector is not true &&
        command.Export.Source?.Id?.Value == AccountExport.WorkspaceSnapshotSource &&
        command.Export.Items is { Length: > 0 };

    // World buff timer events belong to the account, so a file or snapshot page can carry them without a character.
    static bool IsWorldBuffTimerPage(ImportAccountExport command) => command.ViaConnector is not true &&
        command.Export.WorldBuffTimers?.Events?.Any() is true;

    static bool IsClientObservationPage(ImportAccountExport command) => command.ViaConnector is not true &&
        command.Export.Source?.Id?.Value == AccountExport.WorkspaceSnapshotSource &&
        (command.Export.EventCalendar?.Rows is { Length: > 0 } || command.Export.ApiCapabilities?.Rows is { Length: > 0 });

    static bool ValidCalendar(ExportedEventCalendar? calendar) => calendar is null || calendar.IsValid();

    static bool ValidCapabilities(ExportedApiCapabilities? capabilities) => capabilities is null || capabilities.IsValid();

    static bool ValidAddonCost(ExportedAddonCost? cost) => cost?.IsValid() ?? true;

    static bool ValidItemInfo(ItemInfoObservation[]? items) => items is null ||
        (items.Length <= ItemInfoObservation.MaximumRows && items.All(item => item is not null && item.IsValid()) &&
            items.Select(item => item.ItemId).Distinct().Count() == items.Length);

    static bool HasSourceIdentity(string? key) => !string.IsNullOrWhiteSpace(key) && !key.Trim().Equals("Unknown", StringComparison.OrdinalIgnoreCase);

    static bool ValidInventory(ExportedInventory? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) && WithinSectionLimit(section.Items) &&
            (section.Items is null || section.Items.All(item => item is { Quantity: >= 0 })));

    static bool ValidVendorPrices(ExportedInventory? section) => section?.Items is null || section.Items.All(item =>
        item?.VendorSellCopper is null || (item.VendorSellCopper is >= 0 and <= ExportedRepairQuote.MaxClientCopper &&
            section.ObservedAt > DateTimeOffset.UnixEpoch && section.Completeness is SectionCompleteness.Complete or SectionCompleteness.Partial));

    static bool ValidMailExpiries(ExportedInventory? section) => section is null || section.HasValidInbox();

    static bool ValidAuctions(ExportedAuctions? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) && WithinSectionLimit(section.Listings) &&
            (section.Listings is null || section.Listings.All(listing => listing is { ItemId: > 0, Quantity: > 0 } &&
                listing.AuctionId is null or > 0 && listing.BuyoutCopper is null or > 0)));

    static bool ValidLockouts(ExportedLockouts? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) &&
            (section.Instances is null || (section.Instances.Take(101).Count() <= 100 &&
                section.Instances.All(instance => instance is { Name.Length: > 0 and <= 96 }))));

    static bool ValidLootLog(AccountExport export, LootLogExport? log) => log is null ||
        (export.Source?.Id?.Value == "forever-atlas-addon" && LootWindowObservation.IsPlain(export.Source.Version?.Value) &&
            LootWindowObservation.IsPlain(export.Game?.Build?.Value) && log.IsValid());

    static bool ValidStandingRows(ExportedReputation? section) => section is not { Standings: { } rows } ||
        (ValidObservation(section.Completeness, section.ObservedAt) && rows.Take(201).Count() <= 200 && rows.All(ValidStandingRow));

    static bool ValidStandingRow(ObservedFactionStanding? row) => row is { FactionId: null or >= 0 } &&
        (row.FactionId.HasValue || row.Name is not null) && ValidObservedText(row.Name, 128);

    static bool ValidClientBuild(ExportedClientBuild? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) && section is
            { TocVersion: null or > 0, ProjectId: null or > 0, ActiveSeasonId: null or >= 0 } &&
            ValidClientBuildText(section));

    static bool ValidClientBuildText(ExportedClientBuild section) =>
        ValidObservedText(section.Version, 32) && ValidObservedText(section.Build, 32) &&
        ValidObservedText(section.Date, 32) && ValidObservedText(section.Realm, 128) &&
        ValidObservedText(section.NormalizedRealm, 128) && ValidObservedText(section.Portal, 32);

    static bool ValidObservedText(string? value, int maximum) => value is null ||
        (value.Length <= maximum && !string.IsNullOrWhiteSpace(value));

    static bool ValidAuctionPosts(ExportedAuctionPosts? section) => section is null || section.IsValid();

    static bool ValidAuctionMail(ExportedAuctionMail? section)
    {
        if (section is null) return true;
        if (section.Version is not (1 or ExportedAuctionMail.CurrentVersion) || !ValidObservation(section.Completeness, section.ObservedAt)) return false;
        if (section.Returns is { } rows && (section.Version != ExportedAuctionMail.CurrentVersion ||
            rows.Length > ExportedAuctionMail.MaximumRecords || rows.Any(row => row is null || !row.IsValid()))) return false;

        var available = ExportedAuctionMail.MaximumRecords - (section.Returns?.Length ?? 0);
        return section.Records is null || (section.Records.Take(available + 1).Count() <= available &&
            section.Records.All(record => record is not null && record.IsValid()));
    }

    static bool ValidEquipment(ExportedEquipment? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) && WithinSectionLimit(section.Slots) &&
            (section.Slots is null || section.Slots.All(item => item is not null && item.HasValidAuditFields())) &&
            section.HasValidEmptySlots());

    static bool ValidProfessions(ExportedProfessions? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) && WithinSectionLimit(section.Skills) &&
            (section.Skills is null || section.Skills.All(skill => skill is not null && WithinSectionLimit(skill.KnownRecipeIds))));

    static bool ValidCurrency(ExportedCurrency? section) => section is null ||
        (ValidObservation(section.Completeness, section.ObservedAt) &&
            (section.Completeness == SectionCompleteness.Complete
                ? section.Copper is { Value: >= 0 }
                : section.Copper is null or { Value: > 0 }) &&
            (section.Currencies is null || section.Currencies.Take(MaxCurrencies + 1).Count() <= MaxCurrencies &&
                section.Currencies.All(currency => currency is { CurrencyId: > 0, Quantity: >= 0 } && (currency.Name is null or { Length: <= 200 })) &&
                section.Currencies.Select(currency => currency.CurrencyId).Distinct().Count() == section.Currencies.Count()));

    const int MaxCurrencies = ExportedCurrencyBalances.MaximumBalances;

    static bool ValidObservation(SectionCompleteness completeness, DateTimeOffset? observedAt) =>
        Enum.IsDefined(completeness) && (completeness != SectionCompleteness.Complete || observedAt.HasValue);

    /// <summary>Rows one section list may hold; the workspace import checks the same cap on the parsed file.</summary>
    internal const int MaximumSectionRows = 5000;
    internal const int MaximumQuestRows = 50_000;

    static bool WithinSectionLimit<T>(IEnumerable<T>? values, int maximum = MaximumSectionRows) =>
        values is null || values.Take(maximum + 1).Count() <= maximum;
}
