using Cratis.Chronicle.Events;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Specs.Groups.Members.for_GroupMembersCleanup;

public class when_the_workspace_is_deleted : Specification
{
    [Fact]
    public async Task should_remove_only_that_workspaces_private_file()
    {
        using var members = new PrivateMembersStore();
        var deleted = WorkspaceId.New();
        var kept = WorkspaceId.New();
        members.Store.Add(deleted.Value, new GroupMemberId(Guid.NewGuid()), "DeletedLabel", DateTimeOffset.UnixEpoch);
        members.Store.Add(kept.Value, new GroupMemberId(Guid.NewGuid()), "KeptLabel", DateTimeOffset.UnixEpoch);

        await new GroupMembersCleanup(members.Store).Deleted(new WorkspaceDeleted(), EventContext.EmptyWithEventSourceId(deleted));

        members.Store.Workspaces().ShouldEqual([kept.Value]);
    }
}
