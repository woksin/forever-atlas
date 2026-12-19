using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Notifications.AlertDelivery.Recording;
using ForeverAtlas.Notifications.AlertHistory;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Notifications.AlertDelivery.Listing;

[ReadModel]
public record AlertDeliveryLog(AlertId Id, WorkspaceId WorkspaceId, AlertKey Key, string Kind, string Title, string Detail, string? Reason, DateTimeOffset At)
{
    public static AlertDeliveryLog Reduce(AlertFired fired, AlertDeliveryLog? current, EventContext context) =>
        current ?? new(IdFrom(context), fired.WorkspaceId, fired.Key, fired.Kind, fired.Title, fired.Detail, null, fired.FiredAt);

    public static AlertDeliveryLog Reduce(AlertHeldBack held, AlertDeliveryLog? current, EventContext context) =>
        current ?? new(IdFrom(context), held.WorkspaceId, held.Key, held.Kind, held.Title, held.Detail, held.Reason, held.At);

    public static AlertDeliveryLog? Reduce(WorkspaceItemRemoved removed, AlertDeliveryLog? current) => null;
    public static AlertDeliveryLog? Reduce(AlertRemovedWithWorkspace removed, AlertDeliveryLog? current) => null;

    public static ISubject<IEnumerable<AlertDeliveryLog>> AlertDeliveryInWorkspace(WorkspaceId workspaceId, string timeZoneId, IReadModels models)
    {
        var zone = timeZoneId is { Length: > 0 and <= 128 } && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var found)
            ? found
            : TimeZoneInfo.Utc;
        return models.Observe<AlertDeliveryLog>(row => row.WorkspaceId == workspaceId)
            .Select(rows => DeliveryOutcomes.Merge(rows, zone)).AsLiveQuery();
    }

    static AlertId IdFrom(EventContext context) => new(Guid.Parse(context.EventSourceId.Value));
}

internal static class DeliveryOutcomes
{
    internal static IEnumerable<AlertDeliveryLog> Merge(IEnumerable<AlertDeliveryLog> rows, TimeZoneInfo zone)
    {
        // Quiet holds also write AlertFired for Alert History. Only the held row belongs in this log.
        var entries = rows.ToArray();
        var held = entries.Where(row => row.Reason == "quiet-hours").Select(Occurrence).ToHashSet();
        return entries.Where(row => row.Reason is not null || !held.Contains(Occurrence(row)))
            .OrderByDescending(row => row.At).ThenBy(row => row.Id.Value);

        (WorkspaceId, AlertKey, string, DateOnly) Occurrence(AlertDeliveryLog row) =>
            (row.WorkspaceId, row.Key, row.Kind, DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(row.At, zone).DateTime));
    }
}
