using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Inventory.ItemCatalog.Listing;

public record ItemInfoId(Guid Value) : EventSourceId<Guid>(Value)
{
    public static ItemInfoId For(WorkspaceId workspaceId, int itemId) =>
        new(ObservationIdentifier.For("item-info", workspaceId, itemId.ToString(CultureInfo.InvariantCulture)));
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("item-info-observed")]
public record ItemInfoObserved(WorkspaceId WorkspaceId, ItemInfoObservation Observation);

[ReadModel]
public record ItemInfo(ItemInfoId Id, WorkspaceId WorkspaceId, ItemInfoObservation Observation)
{
    public static ISubject<IEnumerable<ItemInfo>> ItemInfoInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<ItemInfo>(item => item.WorkspaceId == workspaceId);

    public static ItemInfo Reduce(ItemInfoObserved observed, ItemInfo? current, EventContext context) =>
        current is not null && current.Observation.ObservedAt >= observed.Observation.ObservedAt
            ? current
            : new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.Observation);

    public static ItemInfo? Reduce(WorkspaceItemRemoved removed, ItemInfo? current) => null;
    public static ItemInfo? Reduce(ItemInfoRemovedWithWorkspace removed, ItemInfo? current) => null;
}
