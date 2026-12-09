using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Workspaces.Workspace.Creation;

[Command]
public record CreateWorkspace(WorkspaceName Name)
{
    public (WorkspaceId, WorkspaceCreated) Handle([GeneratedValue] WorkspaceId id) => (id, new(Name, false));
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("workspace-created")]
public record WorkspaceCreated(WorkspaceName Name, bool IsDemo);
