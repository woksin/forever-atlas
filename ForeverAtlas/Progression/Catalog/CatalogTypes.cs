using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Catalog;

/// <summary>
/// Provenance carried by every catalog row. A row without a known license is not shipped.
/// </summary>
public record CatalogProvenance(string Source, DateTimeOffset RetrievedAt, GameBuild GameBuild, string LicenseLabel, bool IsFixture);

public record CatalogVersion(string Version, GameBuild GameBuild, bool IsFixture, string Note);

public record StatValue(StatKey Stat, decimal Value);

public record CatalogItem(
    ItemKey Key,
    string Name,
    GearSlotType SlotType,
    IEnumerable<StatValue> Stats,
    CatalogProvenance Provenance,
    int? RequiredLevel = null,
    IEnumerable<string>? Classes = null,
    bool UniqueEquipped = false,
    string? SetKey = null,
    string? WeaponType = null,
    BindRule Bind = BindRule.Unknown);

/// <summary>
/// One way to obtain an item. Null chance, cost or time means unknown; it is never filled in with a guess.
/// </summary>
public record AcquisitionSource(
    string PathKey,
    ItemKey Item,
    AcquisitionKind Kind,
    string Description,
    EvidenceLabel Evidence,
    CatalogProvenance Provenance,
    ContentKey? Content = null,
    decimal? DropChance = null,
    int? SampleCount = null,
    Copper? VendorCost = null,
    FactionKey? Faction = null,
    ReputationStanding? RequiredStanding = null,
    QuestKey? Quest = null,
    string? Profession = null,
    int? RequiredSkill = null,
    int? MinutesLow = null,
    int? MinutesHigh = null);

public record WeightSetDefinition(
    string Key,
    string Name,
    GearRole Role,
    int Version,
    IEnumerable<StatValue> Weights,
    string SourceLabel,
    CatalogProvenance Provenance);

public record ContentEntry(
    ContentKey Key,
    string Name,
    ContentType Type,
    CatalogProvenance Provenance,
    int? MinLevel = null,
    AttunementKey? Attunement = null,
    ResetRule Reset = ResetRule.Unknown,
    bool ReleaseConfirmed = false,
    string? ReleaseSourceUrl = null,
    IEnumerable<string>? Bosses = null);

/// <summary>
/// A prep checklist line for a piece of content. An unverified mechanic is never presented as a requirement.
/// </summary>
public record PrepTemplateItem(
    string Key,
    ContentKey Content,
    PrepCategory Category,
    string Label,
    bool MechanicVerified,
    CatalogProvenance Provenance,
    string? Note = null);

public record AttunementDefinition(AttunementKey Key, string Name, ContentKey Content, IEnumerable<QuestKey> Steps, CatalogProvenance Provenance);

public record FactionEntry(FactionKey Key, string Name, CatalogProvenance Provenance);

public record ReputationSource(
    string Key,
    FactionKey Faction,
    string Description,
    bool Repeatable,
    EvidenceLabel Evidence,
    CatalogProvenance Provenance,
    int? ReputationPerCompletion = null,
    int? MinutesPerCompletion = null,
    ReputationStanding? UsableUntil = null);

public record TrainingEntry(
    string Key,
    TrainingKind Kind,
    string Name,
    int RequiredLevel,
    string Benefit,
    CatalogProvenance Provenance,
    Copper? Cost = null,
    string? Class = null,
    string? Profession = null,
    int? RequiredSkill = null);

public record QuestEntry(
    QuestKey Key,
    string Name,
    string Zone,
    int MinLevel,
    CatalogProvenance Provenance,
    IEnumerable<QuestKey>? Prerequisites = null,
    string? Faction = null,
    string? Class = null,
    int? Experience = null,
    Copper? RewardCopper = null,
    int? Minutes = null,
    bool Group = false,
    bool Dungeon = false,
    bool PvpRisk = false,
    string? ChainKey = null,
    AttunementKey? Attunement = null);
