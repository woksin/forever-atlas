using ForeverAtlas.Progression.CombatLogs.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.CombatLogs.Listing;

[ReadModel]
public record CombatLogFile(CombatLogId Id, WorkspaceId WorkspaceId, CombatLogCapture Capture)
{
    public static ISubject<IEnumerable<CombatLogFile>> CombatLogsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<CombatLogFile>(file => file.WorkspaceId == workspaceId).AsLiveQuery();

    public static CombatLogFile Reduce(CombatLogImported imported, CombatLogFile? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), imported.WorkspaceId, imported.Capture);

    public static CombatLogFile? Reduce(WorkspaceItemRemoved removed, CombatLogFile? current) => null;
    public static CombatLogFile? Reduce(CombatLogRemovedWithWorkspace removed, CombatLogFile? current) => null;
}
