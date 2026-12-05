using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Characters.Roster.Detail;

[ReadModel]
public record CharacterDetail(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    CharacterName Name,
    string? Class,
    string? Race,
    int? Level,
    string? Faction,
    GameRegion Region,
    GameRuleset Ruleset,
    DateTimeOffset LastObservedAt,
    bool IsDemo,
    IEnumerable<ImportBatchId> Batches,
    InventorySection? Bags = null,
    InventorySection? Bank = null,
    EquipmentSection? Equipment = null,
    ProfessionsSection? Professions = null,
    CurrencySnapshot? Currency = null,
    AccountAlias? AccountAlias = null,
    SourceCharacterKey? SourceCharacterKey = null,
    ExportedMountJournal? Mounts = null,
    InventorySection? Mail = null,
    AuctionSection? Auctions = null,
    ExportedClientBuild? ClientBuild = null)
{
    public static async Task<CharacterDetail?> CharacterById(CharacterId id, IReadModels rm) =>
        await rm.GetInstanceById<CharacterDetail>(id.Value);

    public static ISubject<IEnumerable<CharacterEquipment>> EquipmentInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId && character.Equipment != null)
            .Select(characters => characters.Select(character => new CharacterEquipment(character.Id, character.Equipment!)))
            .AsLiveQuery();

    public static CharacterDetail? Reduce(WorkspaceItemRemoved removed, CharacterDetail? current) => null;

    public static CharacterDetail? Reduce(CharacterContextSet mapping, CharacterDetail? current) => current is null ? null : current with
    {
        Region = mapping.Region ?? current.Region,
        Ruleset = mapping.Ruleset ?? current.Ruleset,
        Faction = mapping.Faction ?? current.Faction
    };

    public static CharacterDetail Reduce(CharacterObserved observed, CharacterDetail? current, EventContext context)
    {
        if (current is null)
        {
            var id = new CharacterId(Guid.Parse(context.EventSourceId.Value));
            return new(id, observed.WorkspaceId, observed.Name, observed.Class, observed.Race, observed.Level, observed.Faction,
                observed.Region, observed.Ruleset, observed.ObservedAt, observed.IsDemo, [observed.ImportBatchId],
                AccountAlias: observed.AccountAlias, SourceCharacterKey: observed.SourceCharacterKey);
        }

        if (!current.Batches.Contains(observed.ImportBatchId))
        {
            current = current with { Batches = [.. current.Batches, observed.ImportBatchId] };
        }

        return observed.ObservedAt < current.LastObservedAt ? current : current with
        {
            Name = observed.Name,
            Class = observed.Class,
            Race = observed.Race,
            Level = observed.Level,
            Faction = string.IsNullOrWhiteSpace(observed.Faction) || observed.Faction == "Unknown" ? current.Faction : observed.Faction,
            Region = observed.Region == GameRegion.Unknown ? current.Region : observed.Region,
            Ruleset = observed.Ruleset == GameRuleset.Unknown ? current.Ruleset : observed.Ruleset,
            AccountAlias = observed.AccountAlias,
            SourceCharacterKey = observed.SourceCharacterKey,
            LastObservedAt = observed.ObservedAt
        };
    }

    public static CharacterDetail? Reduce(InventorySectionObserved observed, CharacterDetail? current) =>
        current is null ? null : observed.Container switch
        {
            InventoryContainer.Bags when ShouldReplace(current.Bags, observed) => current with { Bags = InventoryFrom(observed) },
            InventoryContainer.Bank when ShouldReplace(current.Bank, observed) => current with { Bank = InventoryFrom(observed) },
            InventoryContainer.Mail when ShouldReplace(current.Mail, observed) => current with { Mail = InventoryFrom(observed) },
            _ => current
        };

    public static CharacterDetail? Reduce(AuctionListingsObserved observed, CharacterDetail? current) =>
        current is not null && SectionProvenanceMerge.ShouldReplace(current.Auctions?.Completeness, current.Auctions?.ObservedAt,
            current.Auctions?.Source, observed.Completeness, observed.ObservedAt, observed.Source)
            ? current with { Auctions = new(observed.Completeness, observed.ObservedAt,
                observed.Completeness == SectionCompleteness.Unknown ? null : observed.Listings, observed.Source) }
            : current;

    public static CharacterDetail? Reduce(EquipmentObserved observed, CharacterDetail? current) =>
        current is not null && SectionMerge.ShouldReplace(current.Equipment?.Completeness, current.Equipment?.ObservedAt,
            observed.Completeness, observed.ObservedAt)
            ? current with { Equipment = new(observed.Completeness, observed.ObservedAt, observed.Slots, observed.EmptySlots) }
            : current;

    public static CharacterDetail? Reduce(ProfessionsObserved observed, CharacterDetail? current) =>
        current is not null && SectionMerge.ShouldReplace(current.Professions?.Completeness, current.Professions?.ObservedAt,
            observed.Completeness, observed.ObservedAt)
            ? current with { Professions = new(observed.Completeness, observed.ObservedAt, observed.Skills) }
            : current;

    public static CharacterDetail? Reduce(MountJournalObserved observed, CharacterDetail? current) =>
        current is not null && SectionMerge.ShouldReplace(current.Mounts?.Completeness, current.Mounts?.ObservedAt,
            observed.Snapshot.Completeness, observed.Snapshot.ObservedAt)
            ? current with { Mounts = observed.Snapshot } : current;

    public static CharacterDetail? Reduce(ClientBuildObserved observed, CharacterDetail? current) =>
        current is not null && SectionMerge.ShouldReplace(current.ClientBuild?.Completeness, current.ClientBuild?.ObservedAt,
            observed.Snapshot.Completeness, observed.Snapshot.ObservedAt)
            ? current with { ClientBuild = observed.Snapshot } : current;

    public static CharacterDetail? Reduce(CurrencyObserved observed, CharacterDetail? current) =>
        current is not null && SectionProvenanceMerge.ShouldReplace(current.Currency?.Completeness, current.Currency?.ObservedAt,
            current.Currency?.Source, observed.Completeness, observed.ObservedAt, observed.Source)
            ? current with { Currency = new(observed.Completeness, observed.ObservedAt, observed.Copper, observed.Source, observed.Currencies) }
            : current;

    static bool ShouldReplace(InventorySection? current, InventorySectionObserved observed) =>
        SectionProvenanceMerge.ShouldReplace(current?.Completeness, current?.ObservedAt, current?.Source,
            observed.Completeness, observed.ObservedAt, observed.Source);

    static InventorySection InventoryFrom(InventorySectionObserved observed) =>
        new(observed.Completeness, observed.ObservedAt, observed.Completeness == SectionCompleteness.Unknown ? null : observed.Items, observed.Source);
}

public record InventorySection(SectionCompleteness Completeness, DateTimeOffset? ObservedAt, IEnumerable<ObservedItem>? Items, string? Source = null);

public record AuctionSection(SectionCompleteness Completeness, DateTimeOffset? ObservedAt, IEnumerable<ObservedAuctionListing>? Listings, string? Source = null);

public record CharacterEquipment(CharacterId Id, EquipmentSection Equipment);

public record EquipmentSection(
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<EquippedItem> Slots,
    int[]? EmptySlots = null);

public record ProfessionsSection(SectionCompleteness Completeness, DateTimeOffset? ObservedAt, IEnumerable<ObservedProfession> Skills);

public record CurrencySnapshot(SectionCompleteness Completeness, DateTimeOffset? ObservedAt, Copper? Copper,
    string? Source = null, IEnumerable<ObservedCurrency>? Currencies = null);
