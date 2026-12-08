using System.Text.Json.Serialization;
using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.PlayersMet.Disabling;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record DisablePlayersMet(WorkspaceId WorkspaceId) : ICanProvideEventSourceId
{
    [JsonConverter(typeof(PlayersMetWorkspaceIdJsonConverter))]
    public WorkspaceId WorkspaceId { get; init; } = WorkspaceId ?? ForeverAtlas.Workspaces.WorkspaceId.NotSet;

    public EventSourceId GetEventSourceId() => new(WorkspaceId.Value);

    public Task<IEnumerable<object>> Handle(
        WorkspaceContents? workspace, PlayersMetStore store, TimeProvider clock, ICommandContextAccessor context) =>
        PlayersMetCommandScope.Change(context.Current, workspace, requireEnabled: false, _ =>
        {
            var removed = store.Forget(WorkspaceId.Value, null);
            return new PlayersMetDisabled(clock.GetUtcNow(), removed);
        });
}
