using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Storage.Capacity;

/// <summary>Latest dated slot evidence for each side of a character's personal storage.</summary>
[ReadModel]
public record CharacterStorageCapacity(CharacterId Id, WorkspaceId WorkspaceId, DatedStorageCapacity? Bags, DatedStorageCapacity? Bank)
{
    public static CharacterStorageCapacity Reduce(StorageContainerCapacityObserved observed, CharacterStorageCapacity? current, EventContext context)
    {
        var capacity = new DatedStorageCapacity(observed.ObservedAt, observed.Capacity);
        current ??= new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, null, null);
        return observed.Section switch
        {
            InventoryContainer.Bags when IsNewer(capacity, current.Bags) => current with { Bags = capacity },
            InventoryContainer.Bank when IsNewer(capacity, current.Bank) => current with { Bank = capacity },
            _ => current
        };
    }

    public static CharacterStorageCapacity? Reduce(WorkspaceItemRemoved removed, CharacterStorageCapacity? current) => null;

    static bool IsNewer(DatedStorageCapacity candidate, DatedStorageCapacity? current) =>
        current is null || candidate.ObservedAt >= current.ObservedAt;
}

public record DatedStorageCapacity(DateTimeOffset ObservedAt, StorageCapacityObservation Slots);
