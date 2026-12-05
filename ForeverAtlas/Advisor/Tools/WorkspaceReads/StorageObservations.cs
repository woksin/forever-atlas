using ForeverAtlas.Inventory.MailRouting;
using ForeverAtlas.Inventory.Storage.Advising;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    const int MaximumStorageLocations = 20;

    public async Task<StorageObservations> Storage(WorkspaceToolScope scope, int page, CancellationToken token)
    {
        var overview = (await First(StorageOverview.StorageForWorkspace(scope.WorkspaceId, _models, _clock), token)).Single();
        var provenance = new Provenance("Forever Atlas storage advisor", _clock.GetUtcNow(), overview.IsDemo);
        return new(Observations(overview.Characters.Select(BagCapacity), page, provenance),
            Observations(overview.Characters.SelectMany(VendorCandidates), page, provenance),
            Observations(overview.Consolidation.Select(Consolidation), page, provenance));
    }

    static BagCapacityObservation BagCapacity(StorageCharacter character)
    {
        var bags = character.Bags;
        var general = bags.GeneralPurpose;
        return new(character.CharacterId.Value, Clip(character.Name), general?.FreeSlots, general?.TotalSlots, general?.Age ?? bags.CapacityAge)
        {
            SpecialContainers = bags.SpecialContainers
        };
    }

    static IEnumerable<StorageVendorObservation> VendorCandidates(StorageCharacter character) => character.VendorItems
        .Where(item => item.IsCandidate).OrderBy(item => item.ItemId)
        .Select(item => new StorageVendorObservation(character.CharacterId.Value, Clip(character.Name), item.ItemId, ClipText(item.ItemName),
            item.Quantity, item.UnitCopper, item.ValueCopper, item.CatalogObservedAt, character.Bags.Age, character.Bank.Age));

    static StorageConsolidationObservation Consolidation(StorageConsolidation item) => new(item.ItemId, ClipText(item.ItemName),
        item.Held, item.PlanNeed, item.RestockNeed, item.Surplus, item.StackSize, item.PartialStacks.Length,
        [.. item.PartialStacks.Take(MaximumStorageLocations).Select(row => new StoragePartialStackObservation(row.CharacterId.Value,
            Clip(row.CharacterName), row.Location, row.Count))]);
}

public sealed record StorageObservations(ObservationPage<BagCapacityObservation> BagCapacity,
    ObservationPage<StorageVendorObservation> VendorCandidates, ObservationPage<StorageConsolidationObservation> Consolidation);
public sealed record BagCapacityObservation(Guid CharacterId, string CharacterName, int? FreeSlots, int? TotalSlots,
    ObservedSectionAge CapacityAge)
{
    public StorageSpecialContainer[] SpecialContainers { get; init; } = [];
}
public sealed record StorageVendorObservation(Guid CharacterId, string CharacterName, int ItemId, string? ItemName,
    long Quantity, long? UnitCopper, long? ValueCopper, DateTimeOffset? CatalogObservedAt, ObservedSectionAge Bags, ObservedSectionAge Bank);
public sealed record StorageConsolidationObservation(int ItemId, string? ItemName, long Held, long PlanNeed, long RestockNeed,
    long Surplus, int? StackSize, int PartialStackLocationCount, StoragePartialStackObservation[] PartialStackLocations);
public sealed record StoragePartialStackObservation(Guid CharacterId, string CharacterName, string Location, int Count);
