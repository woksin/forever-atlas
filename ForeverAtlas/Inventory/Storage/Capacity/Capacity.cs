using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Inventory.Storage.Capacity;

/// <summary>Latest slot evidence for each side of a character's personal storage.</summary>
[ReadModel]
public record CharacterStorageCapacity(CharacterId Id, WorkspaceId WorkspaceId, DatedStorageCapacity? Bags, DatedStorageCapacity? Bank)
{
    public static ISubject<IEnumerable<CharacterStorageCapacity>> StorageCapacityForCharacter(
        WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        models.Observe<CharacterStorageCapacity>(capacity => capacity.WorkspaceId == workspaceId && capacity.Id == characterId);

    public static ISubject<IEnumerable<CharacterStorageCapacity>> StorageCapacityInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<CharacterStorageCapacity>(capacity => capacity.WorkspaceId == workspaceId);

    public static CharacterStorageCapacity Reduce(StorageContainerCapacityObserved observed, CharacterStorageCapacity? current, EventContext context)
    {
        var capacity = new DatedStorageCapacity(observed.ObservedAt, observed.Capacity, observed.Source);
        current ??= new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, null, null);
        return observed.Section switch
        {
            InventoryContainer.Bags when IsNewer(capacity, current.Bags) => current with { Bags = capacity },
            InventoryContainer.Bank when IsNewer(capacity, current.Bank) => current with { Bank = capacity },
            _ => current
        };
    }

    public static CharacterStorageCapacity? Reduce(WorkspaceItemRemoved removed, CharacterStorageCapacity? current) => null;
    public static CharacterStorageCapacity? Reduce(CharacterRemovedWithWorkspace removed, CharacterStorageCapacity? current) => null;

    static bool IsNewer(DatedStorageCapacity candidate, DatedStorageCapacity? current)
    {
        if (current is null) return true;
        if (candidate.ObservedAt is null)
            return current.ObservedAt is null && candidate.Source is not null && candidate.Source == current.Source;

        return Nullable.Compare(candidate.ObservedAt, current.ObservedAt) >= 0;
    }
}

public record DatedStorageCapacity(DateTimeOffset? ObservedAt, StorageCapacityObservation Slots, SourceName? Source = null);
