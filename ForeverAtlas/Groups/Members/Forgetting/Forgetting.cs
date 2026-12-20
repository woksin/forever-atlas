using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Members.Forgetting;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ForgetGroupMember(WorkspaceId WorkspaceId, GroupMemberId MemberId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => new(WorkspaceId.Value);

    // Forgetting an unknown or already forgotten member succeeds and records nothing. The reactor deletes the row once the fact is recorded.
    public Task<IEnumerable<object>> Handle(
        WorkspaceContents? workspace, GroupMembersStore store, TimeProvider clock, ICommandContextAccessor context) =>
        GroupMembersCommandScope.Change(context.Current, workspace, () =>
        {
            if (!store.Contains(WorkspaceId.Value, MemberId)) return null;
            var now = clock.GetUtcNow();
            store.Retire(WorkspaceId.Value, [MemberId], now);
            return new GroupMemberForgotten(MemberId, now);
        });
}

public class ForgetGroupMemberValidator : CommandValidator<ForgetGroupMember>
{
    public ForgetGroupMemberValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MemberId).NotNull().NotEqual(GroupMemberId.NotSet);
    }
}
