using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Notifications.AlertHistory.Acknowledging;
using ForeverAtlas.Notifications.AlertHistory.Recording;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Notifications.AlertHistory.Listing;

[ReadModel]
[FromEvent<AlertFired>]
[RemovedWith<WorkspaceItemRemoved>]
[RemovedWith<AlertRemovedWithWorkspace>]
public record FiredAlert(
    AlertId Id,
    WorkspaceId WorkspaceId,
    AlertKey Key,
    string Kind,
    string Title,
    string Detail,
    CharacterId? CharacterId,
    DateTimeOffset FiredAt,
    [SetFromContext<AlertAcknowledged>(nameof(EventContext.Occurred))] DateTimeOffset? AcknowledgedAt = null)
{
    // Browser market notifications do not retain the input's workspace lineage or disclosure rights.
    internal bool CanDiscloseToAdvisor() => Kind == "agenda";

    public static ISubject<IEnumerable<FiredAlert>> AlertsInWorkspace(
        WorkspaceId workspaceId, IReadModels rm, string? kind = null, CharacterId? characterId = null, bool? acknowledged = null) =>
        rm.Observe<FiredAlert>(alert => alert.WorkspaceId == workspaceId)
            .Select(alerts => alerts.Where(alert => (kind is null || alert.Kind == kind) &&
                    (characterId is null || alert.CharacterId == characterId) &&
                    (acknowledged is null || (alert.AcknowledgedAt is not null) == acknowledged.Value))
                .OrderByDescending(alert => alert.FiredAt).ThenBy(alert => alert.Id.Value).AsEnumerable())
            .AsLiveQuery();

    public static async Task<FiredAlert?> AlertByIdInWorkspace(AlertId id, WorkspaceId workspaceId, IReadModels rm) =>
        await rm.GetInstanceById<FiredAlert>(id.Value) is { } alert && alert.WorkspaceId == workspaceId ? alert : null;
}
