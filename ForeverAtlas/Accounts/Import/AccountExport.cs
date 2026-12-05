using System.Text.Json.Serialization;

namespace ForeverAtlas.Accounts.Import;

public record AccountExport(
    int SchemaVersion,
    string BatchId,
    string DeviceId,
    AccountAlias AccountAlias,
    ExportSource Source,
    ExportGame Game,
    DateTimeOffset ExportedAt,
    IEnumerable<ExportedCharacter> Characters);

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
    ExportedMountJournal? Mounts = null);

public record ExportedInventory(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedItem>? Items);

public record ExportedEquipment(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<EquippedItem>? Slots);

public record ExportedProfessions(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedProfession>? Skills);

public record ExportedCurrency(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    Copper? Copper);

public record ObservedItem(int ItemId, string Location, int Quantity);

public record EquippedItem(int Slot, int ItemId);

public record ObservedProfession(string ProfessionKey, int Skill, int? MaxSkill, int[] KnownRecipeIds);
