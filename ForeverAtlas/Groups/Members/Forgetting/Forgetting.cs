using Cratis.Arc.Chronicle.Commands;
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

    // Forgetting an unknown or already forgotten member succeeds and records nothing.
    public async Task<IEnumerable<object>> Handle(WorkspaceContents? workspace, GroupMembersStore store, TimeProvider clock)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false })
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
        try
        {
            var removed = await store.Locked(() => Task.FromResult(store.Forget(WorkspaceId.Value, MemberId)), CancellationToken.None);
            return removed == 0 ? [] : [new GroupMemberForgotten(MemberId, clock.GetUtcNow())];
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }
}

public class ForgetGroupMemberValidator : CommandValidator<ForgetGroupMember>
{
    public ForgetGroupMemberValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.MemberId).NotNull().NotEqual(GroupMemberId.NotSet);
    }
}
