using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Inventory.Reservations.Listing;

[ReadModel]
[FromEvent<ItemReserveSet>]
public record ItemReserve(
    ItemReserveId Id,
    WorkspaceId WorkspaceId,
    int ItemId,
    int Quantity,
    string Earmark,
    [SetFromContext<ItemReserveSet>(nameof(EventContext.Occurred))] DateTimeOffset SetAt)
{
    public static ISubject<IEnumerable<ItemReserve>> ReservesInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<ItemReserve>(reserve => reserve.WorkspaceId == workspaceId);
}
