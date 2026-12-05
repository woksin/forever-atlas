using System.Reactive.Linq;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Accounts.Import.ClientObservations;

[ReadModel]
public record ClientObservationsView(WorkspaceId WorkspaceId, CalendarSighting[] Calendar, ApiCapabilityInterval[] Capabilities)
{
    public static ISubject<IEnumerable<ClientObservationsView>> ClientObservationsInWorkspace(WorkspaceId workspaceId, IReadModels models) =>
        models.Observe<WorkspaceContents>(contents => contents.Id == workspaceId && !contents.IsDeleted)
            .Select(rows => rows.Select(contents => new ClientObservationsView(workspaceId,
                contents.ClientObservations?.Calendar ?? [], contents.ClientObservations?.Capabilities ?? [])))
            .AsLiveQuery();
}
