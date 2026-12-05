using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Workspace.Listing;

[ReadModel]
[FromEvent<WorkspaceCreated>]
[RemovedWith<WorkspaceDeleted>]
public record Workspace(
    WorkspaceId Id,
    WorkspaceName Name,
    bool IsDemo,
    [SetFromContext<WorkspaceCreated>(nameof(EventContext.Occurred))] DateTimeOffset CreatedAt)
{
    public static ISubject<IEnumerable<Workspace>> AllWorkspaces(IReadModels rm) => rm.Observe<Workspace>();
}
