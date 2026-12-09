using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;

namespace ForeverAtlas.Workspaces.PlayersMet.Enabling;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record EnablePlayersMet(WorkspaceId WorkspaceId) : ICanProvideEventSourceId, ISourceRetirementRefusal
{
    [JsonConverter(typeof(PlayersMetWorkspaceIdJsonConverter))]
    public WorkspaceId WorkspaceId { get; init; } = WorkspaceId ?? ForeverAtlas.Workspaces.WorkspaceId.NotSet;

    public EventSourceId GetEventSourceId() => new(WorkspaceId.Value);

    Exception ISourceRetirementRefusal.CreateRetirementException() => new PlayersMetRequestFailure(PlayersMetRequestFailure.InactiveWorkspace);

    public Task<IEnumerable<object>> Handle(
        WorkspaceContents? workspace, PlayersMetStore store, TimeProvider clock, ICommandContextAccessor context) =>
        PlayersMetCommandScope.Change(context.Current, workspace, requireEnabled: false, current =>
        {
            if (current.PlayersMet is { Enabled: true }) return null;
            store.Forget(WorkspaceId.Value, null);
            return new PlayersMetEnabled(clock.GetUtcNow());
        });
}
