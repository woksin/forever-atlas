using Cratis.Arc.Chronicle.ReadModels;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Splits.Costs;
using ForeverAtlas.Groups.Splits.Linking;
using ForeverAtlas.Groups.Splits.Pot;
using ForeverAtlas.Groups.Splits.Rules;
using ForeverAtlas.Security;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Splits.Statement;

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record SplitListRow(GroupSplitId Id, string Instance, string Date, int SeatCount, bool Closed, bool IsSample)
{
    public static async Task<IEnumerable<SplitListRow>> SplitsInWorkspace(WorkspaceId workspaceId, IReadModels models, CancellationToken token)
    {
        var workspace = await models.GetInstanceById<WorkspaceContents>(workspaceId.Value).WaitAsync(token);
        if (workspace is not { IsDeleted: false }) return [];
        if (workspace.IsDemo) return [Of(SplitQueries.Sample(workspaceId))];
        var splits = await models.Current<GroupSplit>(split => split.WorkspaceId == workspaceId).WaitAsync(token);
        return splits.OrderByDescending(split => split.Date, StringComparer.Ordinal).ThenBy(split => split.Id.Value).Select(Of);
    }

    static SplitListRow Of(GroupSplit split) => new(split.Id, split.Instance, split.Date, split.SeatCount, split.ClosedAt is not null, SplitQueries.IsSample(split));
}

internal static class SplitQueries
{
    static readonly GroupSplitId _sampleId = new(new Guid("3038b253-5b3c-4913-9346-6551edd2b18d"));

    internal static bool IsSample(GroupSplit split) => split.Id == _sampleId;

    internal static GroupSplit Sample(WorkspaceId workspace) => new(_sampleId, workspace, new CharacterId(Guid.Empty), "Sample dungeon",
        "2026-01-17", 3, null, new(SplitWeighting.Equal, 5, true, true), [new(1), new(2), new(3)], [new(2589, 8, 45)],
        [new("sample", SplitSaleSource.AuctionMail, 2589, 5, 10003, 500, 100)], [new(Guid.Empty, SplitCostKind.Repairs, 300)], []);

    internal static async Task<GroupSplit?> Find(WorkspaceId workspace, GroupSplitId id, IReadModels models, CancellationToken token)
    {
        if (workspace is null || workspace == WorkspaceId.NotSet || id is null) return null;
        var contents = await models.GetInstanceById<WorkspaceContents>(workspace.Value).WaitAsync(token);
        if (contents is not { IsDeleted: false }) return null;
        if (contents.IsDemo) return id == _sampleId ? Sample(workspace) : null;
        var split = await models.GetInstanceById<GroupSplit>(id.Value).WaitAsync(token);
        return split?.WorkspaceId == workspace ? split : null;
    }

    internal static async Task<IReadOnlyDictionary<GroupMemberId, string>> Labels(GroupSplit split, GroupMembersStore members, CancellationToken token)
    {
        try { return await members.Locked(() => Task.FromResult(members.Labels(split.WorkspaceId.Value, split.MemberIds)), token); }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }
}
