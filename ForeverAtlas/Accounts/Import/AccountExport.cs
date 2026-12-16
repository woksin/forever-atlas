using ForeverAtlas.Agenda.PlaySessions.Observing;
using ForeverAtlas.Characters.WeaponSkills.Observing;
using ForeverAtlas.Progression.Gear.ItemSets.Observing;
using ForeverAtlas.Agenda.Repeatables.Observing;
using ForeverAtlas.Characters.Preparation;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.Quests.RewardChoices;
using ForeverAtlas.Farming.Gathering.Observing;
using ForeverAtlas.Progression.Quests.ItemNeeds;
using ForeverAtlas.Workshop.Enchanting.Yields;
using ForeverAtlas.Characters.Pets.Roster;
using ForeverAtlas.Progression.Sightings.Observing;
using ForeverAtlas.Progression.Instances.Recaps;
using System.Text.Json.Serialization;
using ForeverAtlas.Accounts.Import.AddonCost;
using ForeverAtlas.Progression.Quests.Watching;
using ForeverAtlas.Progression.Training.Visits;
using ForeverAtlas.Professions.Matrix.SkillLines;
using ForeverAtlas.Workshop.Crafting.VendorSightings;
using ForeverAtlas.Accounts.Import.ClientObservations;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Farming.LootLog.OwnLoot;
using ForeverAtlas.Inventory.ItemCatalog;

namespace ForeverAtlas.Accounts.Import;

[ExportAudienceAttribute(ExportAudience.Private)]
public record AccountExport(
    int SchemaVersion,
    string BatchId,
    string DeviceId,
    AccountAlias AccountAlias,
    ExportSource Source,
    ExportGame Game,
    DateTimeOffset ExportedAt,
    IEnumerable<ExportedCharacter> Characters,
    ItemInfoObservation[]? Items = null,
    LootLogExport? LootLog = null,
    ExportedWorldBuffTimers? WorldBuffTimers = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedEventCalendar? EventCalendar = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedApiCapabilities? ApiCapabilities = null)
{
    internal const string WorkspaceSnapshotSource = "workspace-export";
}

public record ExportSource(SourceName Id, SourceVersion Version, long ExportGeneration);

public record ExportGame(string Flavor, GameRegion Region, GameRuleset Ruleset, GameBuild Build);

public record ExportedCharacter(
    SourceCharacterKey SourceCharacterKey,
    CharacterName Name,
    string? Class,
    string? Race,
    int? Level,
    string? Faction,
    DateTimeOffset ObservedAt,
    ExportedSections Sections,
    GameRegion? Region = null,
    GameRuleset? Ruleset = null);

public record ExportedSections(
    ExportedInventory? Bags = null,
    ExportedInventory? Bank = null,
    ExportedEquipment? Equipment = null,
    ExportedProfessions? Professions = null,
    ExportedCurrency? Currency = null,
    ExportedQuests? Quests = null,
    ExportedReputation? Reputation = null,
    ExportedAttunements? Attunements = null,
    ExportedMountJournal? Mounts = null,
    ExportedInventory? Mail = null,
    ExportedAuctions? Auctions = null,
    ExportedLockouts? Lockouts = null,
    ExportedAuctionMail? AuctionMail = null,
    ExportedClientBuild? ClientBuild = null,
    ExportedTalents? Talents = null,
    ExportedInstanceEntries? InstanceEntries = null,
    ExportedRecipes? Recipes = null,
    ExportedForeverProgression? ForeverProgression = null,
    ExportedWorldBuffs? WorldBuffs = null,
    ExportedPlayedTime? PlayedTime = null,
    ExportedOutgoingMail? OutgoingMail = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedCurrencyBalances? CurrencyBalances = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedXpGains? XpGains = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedDeaths? Deaths = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedHearth? Hearth = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedFlightMap[]? FlightMaps = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedRepairQuote? RepairQuote = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedPvpProgress? PvpProgress = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedSpecSnapshot? SpecSnapshot = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedAddonCost? AddonCost = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedTrainerVisits? TrainerVisits = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedWatchedQuests? WatchedQuests = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedObserverErrors? ObserverErrors = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedOwnLoot? OwnLoot = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedRecipeVendorSightings? RecipeVendorSightings = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedProfessionSkillLines? ProfessionSkillLines = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedCollectionIds? Companions = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedCollectionIds? Titles = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedCollectionIds? Toys = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedGuildBank? GuildBank = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedInstanceRecaps? InstanceRecaps = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedRareSightings? RareSightings = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedHunterPets? HunterPets = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedDisenchantYields? DisenchantYields = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedQuestItemNeeds? QuestItemNeeds = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedGatheringNodes? GatheringNodes = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedQuestRewardOffers? QuestRewardOffers = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedActiveBuffs? ActiveBuffs = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedPersonalWorldBuffs? PersonalWorldBuffs = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ExportedRealmClock? RealmClock = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExportedRepeatableQuests? RepeatableQuests { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExportedWeaponSkillLines? WeaponSkillLines { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExportedItemSetProgress? ItemSetProgress { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonConverter(typeof(PlaySessionsJsonConverter))]
    public ExportedPlaySessions? PlaySessions { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExportedOwnMailTransfer[]? OwnMailTransfers { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExportedRecipeBands? RecipeBands { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExportedAuctionPosts? AuctionPosts { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ExportedQuickNote[]? QuickNotes { get; init; }
}

public record ExportedInventory(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedItem>? Items,
    IEnumerable<ObservedMailExpiry>? Mails = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] StorageCapacityObservation? Capacity = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateTimeOffset? CapacityObservedAt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CapacitySource = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] InboxObservationMetadata? Inbox = null)
{
    internal DateTimeOffset? CapacityDate => CapacityObservedAt ?? ObservedAt;
    internal DateTimeOffset? InboxDate => Inbox?.ObservedAt ?? ObservedAt;
    internal SectionCompleteness InboxCompleteness => Inbox?.Completeness ?? Completeness;

    internal bool HasValidBagBindings(InventoryContainer container) => Items is null || Items.All(item =>
        item is null or { Binding: null, TradeWindow: null } ||
        (container == InventoryContainer.Bags && item.CanCarryBagBinding &&
            ObservedAt > DateTimeOffset.UnixEpoch &&
            Completeness is SectionCompleteness.Partial or SectionCompleteness.Complete &&
            (item.Binding is null || Enum.IsDefined(item.Binding.Value)) && (item.TradeWindow?.IsValid(ObservedAt) ?? true)));

    internal bool HasValidCapacity(InventoryContainer section) => Capacity is null
        ? CapacityObservedAt is null && CapacitySource is null
        : CapacityDate is not null && (CapacityObservedAt is not null || Completeness is SectionCompleteness.Complete or SectionCompleteness.Partial) &&
            (CapacitySource is null or { Length: > 0 and <= 100 }) && Capacity.IsValid(section);

    internal bool HasValidInbox() => Mails is null ? Inbox is null : MailExpiry.ValidRows(Mails) &&
        (Inbox?.Completeness is null || Enum.IsDefined(Inbox.Completeness.Value)) &&
        (Inbox?.Source is null or { Length: > 0 and <= 100 }) &&
        (!Mails.Any(row => row.AttachedMoneyCopper.HasValue) && Inbox?.AttachedMoneyComplete is null ||
            InboxDate is not null && (InboxCompleteness is SectionCompleteness.Complete or SectionCompleteness.Partial) &&
            (Inbox?.AttachedMoneyComplete != true || Mails.All(row => row.AttachedMoneyCopper.HasValue)));
}

/// <summary>
/// The character's own auction house listings. Absence of a listing proves nothing about a sale.
/// </summary>
public record ExportedAuctions(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedAuctionListing>? Listings);

public record ExportedEquipment(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<EquippedItem>? Slots,
    int[]? EmptySlots = null)
{
    public const int MaximumObservedSlots = 31;

    internal bool HasValidEmptySlots() => EmptySlots is null ||
        (EmptySlots.Length <= MaximumObservedSlots && EmptySlots.All(slot => slot is >= 0 and < MaximumObservedSlots) &&
            EmptySlots.Distinct().Count() == EmptySlots.Length &&
            !EmptySlots.Intersect((Slots ?? []).Select(item => item.Slot)).Any());
}

public record ExportedProfessions(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedProfession>? Skills);

public record ExportedCurrency(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    Copper? Copper,
    IEnumerable<ObservedCurrency>? Currencies = null);

/// <summary>Non-copper balances, observed independently of a character's gold.</summary>
public record ExportedCurrencyBalances(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    ObservedCurrencyBalance[] Balances,
    string? Source = null)
{
    public const int MaximumBalances = 500;

    internal bool IsValid() => Enum.IsDefined(Completeness) &&
        (Completeness != SectionCompleteness.Complete || ObservedAt.HasValue) &&
        (Source is null or { Length: > 0 and <= 100 }) &&
        Balances is not null && (Completeness != SectionCompleteness.Unknown || Balances.Length == 0) &&
        ValidBalances(Balances);

    static bool ValidBalances(ObservedCurrencyBalance[] balances) =>
        balances.Length <= MaximumBalances &&
        balances.All(balance => balance is { CurrencyId: > 0, Quantity: >= 0, MaxQuantity: null or >= 0, Name: null or { Length: <= 200 } }) &&
        balances.Select(balance => balance.CurrencyId).Distinct().Count() == balances.Length;
}

/// <summary>One balance as the source gave it. Missing names and maximums are unknown.</summary>
public record ObservedCurrencyBalance(int CurrencyId, string? Name, [property: JsonRequired] long Quantity, long? MaxQuantity = null)
{
    internal static ObservedCurrencyBalance FromLegacy(ObservedCurrency row) => new(row.CurrencyId, row.Name, row.Quantity);
}

/// <summary>The legacy non-copper currency row carried with the money observation.</summary>
public record ObservedCurrency(int CurrencyId, string? Name, long Quantity);

/// <summary>
/// One observed stack. <paramref name="Bound"/> is whether the client reported the stack as bound or restricted:
/// null when the source does not say, which is every source but the Forever Atlas addon on a client that exposes it.
/// Unknown is never read as unbound (ADR 0128).
/// </summary>
public record ObservedItem(int ItemId, string Location, int Quantity, bool? SuffixFree = null, bool? Bound = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? VendorSellCopper = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    [property: JsonConverter(typeof(JsonStringEnumConverter<ItemBinding>))] ItemBinding? Binding = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GroupLootTradeWindow? TradeWindow = null)
{
    internal bool CanCarryBagBinding => this is { ItemId: > 0, Quantity: > 0, Location.Length: > 0 and <= 64 };

    // These positive observations restrict the stack even when a source omits the legacy flag.
    internal ObservedItem WithBindingRestriction() => Binding is ItemBinding.Soulbound or ItemBinding.Account || TradeWindow is not null
        ? this with { Bound = true } : this;
}

/// <summary>A client-reported total to repair at the last player-opened repairer. Not a current price.</summary>
public record ExportedRepairQuote(DateTimeOffset ObservedAt, [property: JsonRequired] long Copper)
{
    internal const long MaxClientCopper = 9_007_199_254_740_991;

    internal bool IsValid() => ObservedAt > DateTimeOffset.UnixEpoch && Copper is >= 0 and <= MaxClientCopper;
}

/// <summary>
/// One own listing. A null buyout or expiry is unknown, never zero; the buyout is for the whole listing, not per unit.
/// </summary>
public record ObservedAuctionListing(int ItemId, int Quantity, long? AuctionId, long? BuyoutCopper, DateTimeOffset? ExpiresAt);

public record EquippedItem(
    int Slot,
    int ItemId,
    int? DurabilityCurrent = null,
    int? DurabilityMaximum = null,
    int? EnchantId = null,
    int? ItemLevel = null,
    bool? SuffixFree = null)
{
    internal bool HasValidAuditFields() => EnchantId is not < 0 && ItemLevel is not <= 0 &&
        ((DurabilityCurrent is null && DurabilityMaximum is null) ||
            (DurabilityCurrent is >= 0 && DurabilityMaximum is > 0 && DurabilityCurrent <= DurabilityMaximum));
}

public record ObservedProfession(string ProfessionKey, int Skill, int? MaxSkill, int[] KnownRecipeIds);
