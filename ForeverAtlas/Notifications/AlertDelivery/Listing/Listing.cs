using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Notifications.AlertDelivery.Recording;
using ForeverAtlas.Notifications.AlertHistory;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Notifications.AlertDelivery.Listing;

[ReadModel]
public record AlertDeliveryLog(AlertId Id, WorkspaceId WorkspaceId, string Kind, string Title, string Detail, string? Reason, DateTimeOffset At)
{
    public static AlertDeliveryLog Reduce(AlertFired fired, AlertDeliveryLog? current, EventContext context) =>
        current ?? new(IdFrom(context), fired.WorkspaceId, fired.Kind, fired.Title, fired.Detail, null, fired.FiredAt);

    public static AlertDeliveryLog Reduce(AlertHeldBack held, AlertDeliveryLog? current, EventContext context) =>
        current ?? new(IdFrom(context), held.WorkspaceId, held.Kind, held.Title, held.Detail, held.Reason, held.At);

    public static AlertDeliveryLog? Reduce(WorkspaceItemRemoved removed, AlertDeliveryLog? current) => null;
    public static AlertDeliveryLog? Reduce(AlertRemovedWithWorkspace removed, AlertDeliveryLog? current) => null;

    public static ISubject<IEnumerable<AlertDeliveryLog>> AlertDeliveryInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<AlertDeliveryLog>(row => row.WorkspaceId == workspaceId)
            .Select(rows => rows.OrderByDescending(row => row.At).ThenBy(row => row.Id.Value).AsEnumerable())
            .AsLiveQuery();

    static AlertId IdFrom(EventContext context) => new(Guid.Parse(context.EventSourceId.Value));
}
