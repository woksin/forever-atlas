using Cratis.Chronicle.Reactors;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Settings.Blizzard.Profile;

[Reactor("delete-blizzard-workspace-profile")]
internal sealed class ProfileCleanup(ProfileFlow flow) : IReactor
{
    public Task Deleted(WorkspaceDeleted deleted, EventContext context) =>
        Guid.TryParse(context.EventSourceId.Value, out var workspace) && workspace != Guid.Empty
            ? flow.RemoveWorkspace(workspace) : Task.CompletedTask;
}
