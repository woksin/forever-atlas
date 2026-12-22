using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Council;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Members.Forgetting;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ForgetGroupMember(WorkspaceId WorkspaceId, GroupMemberId MemberId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => new(WorkspaceId.Value);

    // Forgetting an unknown or already forgotten member succeeds and records nothing. The reactor deletes the label after the fact.
    public Task<(GroupMemberForgotten? Fact, ForgetMemberPrivateData? Operation)> Handle(
        WorkspaceContents? workspace, GroupMembersStore store, ProfileStore profiles, TimeProvider clock, ICommandContextAccessor context) =>
        GroupMembersCommandScope.Decide<(GroupMemberForgotten?, ForgetMemberPrivateData?)>(context.Current, workspace, () =>
        {
            var known = store.Contains(WorkspaceId.Value, MemberId);
            var profile = profiles.Read(WorkspaceId.Value, MemberId).SingleOrDefault();
            if (!known && profile is null) return (null, null);
            var now = clock.GetUtcNow();
            return (known ? new(MemberId, now) : null, new(WorkspaceId, MemberId, now, known, profile));
        });
}

public sealed class ForgetMemberPrivateData : ICommandOperation
{
    readonly WorkspaceId _workspace;
    readonly GroupMemberId _member;
    readonly DateTimeOffset _now;
    readonly bool _retire;
    readonly StoredProfile? _profile;
    bool _retired;

    internal ForgetMemberPrivateData(WorkspaceId workspace, GroupMemberId member, DateTimeOffset now, bool retire, StoredProfile? profile) =>
        (_workspace, _member, _now, _retire, _profile) = (workspace, member, now, retire, profile);

    public void Execute(GroupMembersStore members, ProfileStore profiles)
    {
        try
        {
            if (_retire) _retired = members.Retire(_workspace.Value, [_member], _now) > 0;
            if (_profile is not null) profiles.Forget(_workspace.Value, [_member]);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            // Arc only compensates operations that completed; roll back any partial write here.
            UndoRetirement(members);
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }

    public void Compensate(GroupMembersStore members, ProfileStore profiles)
    {
        try
        {
            UndoRetirement(members);
            if (_profile is not null) profiles.Save(_workspace.Value, _profile);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }

    void UndoRetirement(GroupMembersStore members)
    {
        if (!_retired) return;
        try { members.UndoRetirement(_workspace.Value, _member, _now); }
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
