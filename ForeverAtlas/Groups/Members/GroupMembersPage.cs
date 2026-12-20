using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Members;

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback)]
public record GroupMembersPage(IEnumerable<GroupMemberRow> Members)
{
    public static async Task<GroupMembersPage> ForWorkspace(
        Guid workspaceId, GroupMembersStore store, IReadModels models, CancellationToken cancellationToken)
    {
        try
        {
            return await store.Locked(async () =>
            {
                if (await GroupMembersWorkspaces.Active(workspaceId, models, cancellationToken) is null)
                    throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
                return new GroupMembersPage(store.Read(workspaceId));
            }, cancellationToken);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }
}
