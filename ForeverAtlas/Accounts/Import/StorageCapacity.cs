using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Slot evidence independent of the completeness of the item list.</summary>
public record StorageCapacityObservation([property: JsonRequired] bool Complete, StorageContainerSlots[] Containers)
{
    internal const int MaximumContainers = 8;
    internal const int MainBankId = -1;

    // The account export contract requires a known total for every row. Adapters can record free-only evidence directly.
    internal bool IsValid(InventoryContainer section) => Containers is { Length: >= 1 and <= MaximumContainers } &&
        Containers.All(row => row is not null && row.IsValid(section)) &&
        Containers.DistinctBy(row => row.Id).Count() == Containers.Length &&
        (!Complete || (section == InventoryContainer.Bank ? Containers.Length == MaximumContainers : Containers.Count(row => row.Id >= 0) == 5));
}

public record StorageContainerSlots(
    [property: JsonRequired] int Id,
    [property: JsonRequired, JsonIgnore(Condition = JsonIgnoreCondition.Never)] int? Slots,
    int? FreeSlots, int? BagItemId, int? BagSubclass,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] uint? BagFamily = null)
{
    internal const int MaximumSlots = 480;

    internal bool IsValid(InventoryContainer section) => InScope(section) && ValidCounts() && ValidBag();

    bool InScope(InventoryContainer section) => section switch
    {
        InventoryContainer.Bags => Id is -2 or (>= 0 and <= 4),
        InventoryContainer.Bank => Id is StorageCapacityObservation.MainBankId or (>= 5 and <= 11),
        _ => false
    };

    bool ValidCounts() => Slots is >= 0 and <= MaximumSlots && (Id > 0 || Slots > 0) &&
        (FreeSlots is null || FreeSlots >= 0 && FreeSlots <= Slots);

    bool ValidBag() => (BagItemId is null || Id > 0 && Slots > 0 && BagItemId > 0) &&
        (BagSubclass is null || BagItemId is not null && BagSubclass is >= 0 and <= 255) &&
        (BagFamily is null || Slots > 0);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("storage-container-capacity-observed")]
public record StorageContainerCapacityObserved(
    WorkspaceId WorkspaceId, ImportBatchId BatchId, InventoryContainer Section, DateTimeOffset? ObservedAt, StorageCapacityObservation Capacity,
    SourceName? Source = null);
