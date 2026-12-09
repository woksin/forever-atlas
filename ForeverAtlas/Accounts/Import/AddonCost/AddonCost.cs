using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import.AddonCost;

public record ExportedAddonCost(DateTimeOffset ObservedAt, double? MemoryKiB, double? CpuMilliseconds, long? SavedVariablesEstimatedBytes)
{
    const double MaximumCounter = 9_007_199_254_740_991;
    const long MaximumEstimatedBytes = 12 * 1024 * 1024;

    internal bool IsValid() => ObservedAt > DateTimeOffset.UnixEpoch &&
        (MemoryKiB is null or (>= 0 and <= MaximumCounter)) &&
        (CpuMilliseconds is null or (>= 0 and <= MaximumCounter)) &&
        (SavedVariablesEstimatedBytes is null or (> 0 and <= MaximumEstimatedBytes));
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-addon-cost-observed")]
public record CharacterAddonCostObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, ExportedAddonCost Reading);

[ReadModel]
public record CharacterAddonCost(CharacterId Id, WorkspaceId WorkspaceId, ExportedAddonCost Reading)
{
    public static ISubject<IEnumerable<CharacterAddonCost>> AddonCostsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<CharacterAddonCost>(row => row.WorkspaceId == workspaceId);

    public static CharacterAddonCost? Reduce(WorkspaceItemRemoved removed, CharacterAddonCost? current) => null;
    public static CharacterAddonCost? Reduce(CharacterRemovedWithWorkspace removed, CharacterAddonCost? current) => null;

    public static CharacterAddonCost Reduce(CharacterAddonCostObserved observed, CharacterAddonCost? current, EventContext context) =>
        current is not null && current.Reading.ObservedAt >= observed.Reading.ObservedAt ? current :
            new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Reading);
}
