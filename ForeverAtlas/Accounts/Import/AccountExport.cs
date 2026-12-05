using System.Text.Json.Serialization;
using ForeverAtlas.Farming.LootLog;
using ForeverAtlas.Inventory.ItemCatalog;

namespace ForeverAtlas.Accounts.Import;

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
    ExportedWorldBuffTimers? WorldBuffTimers = null)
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
    ExportedOutgoingMail? OutgoingMail = null);

public record ExportedInventory(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedItem>? Items,
    IEnumerable<ObservedMailExpiry>? Mails = null);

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

/// <summary>
/// One currency balance as the source gave it. <paramref name="Name"/> is null when the source stores only the id; no name is invented.
/// </summary>
public record ObservedCurrency(int CurrencyId, string? Name, long Quantity);

/// <summary>
/// One observed stack. <paramref name="Bound"/> is whether the client reported the stack as bound to its character:
/// null when the source does not say, which is every source but the Forever Atlas addon on a client that exposes it.
/// Unknown is never read as unbound (ADR 0128).
/// </summary>
public record ObservedItem(int ItemId, string Location, int Quantity, bool? SuffixFree = null, bool? Bound = null);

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
