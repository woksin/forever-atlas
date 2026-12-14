using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("account-export-imported")]
public record AccountExportImported(
    WorkspaceId WorkspaceId,
    BatchKey BatchKey,
    AccountAlias AccountAlias,
    SourceName SourceName,
    SourceVersion SourceVersion,
    long ExportGeneration,
    GameBuild GameBuild,
    DateTimeOffset ExportedAt,
    int CharacterCount,
    bool IsDemo,
    bool? ViaConnector = null);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-observed")]
public record CharacterObserved(
    WorkspaceId WorkspaceId,
    ImportBatchId ImportBatchId,
    AccountAlias AccountAlias,
    SourceCharacterKey SourceCharacterKey,
    CharacterName Name,
    string? Class,
    string? Race,
    int? Level,
    string? Faction,
    GameRegion Region,
    GameRuleset Ruleset,
    DateTimeOffset ObservedAt,
    bool IsDemo);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("inventory-section-observed")]
public record InventorySectionObserved(
    ImportBatchId ImportBatchId,
    InventoryContainer Container,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedItem> Items,
    string? Source = null);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("auction-listings-observed")]
public record AuctionListingsObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedAuctionListing> Listings,
    string? Source = null);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("auction-posts-observed")]
public record AuctionPostsObserved(ImportBatchId ImportBatchId, DateTimeOffset ObservedAt, ObservedAuctionPost[] Posts, SourceName Source);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("equipment-observed")]
public record EquipmentObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<EquippedItem> Slots,
    int[]? EmptySlots = null);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("repair-quote-observed")]
public record RepairQuoteObserved(ImportBatchId ImportBatchId, ExportedRepairQuote Quote);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("professions-observed")]
public record ProfessionsObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedProfession> Skills,
    string? Source = null);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("currency-observed")]
public record CurrencyObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    Copper? Copper,
    IEnumerable<ObservedCurrency>? Currencies = null,
    string? Source = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool HasIndependentBalances = false);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("currency-balances-observed")]
public record CurrencyBalancesObserved(
    ImportBatchId ImportBatchId,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    ObservedCurrencyBalance[] Balances,
    string? Source);
