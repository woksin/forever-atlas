using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Queries.ModelBound;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Exporting;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Groups.SupplyDrives.Listing;

public record SupplyEntryRow(SupplyEntry Entry, string Label);

// Entries are the live ones only. Own stock is null on a closed drive, where it is not read.
public record SupplyLineRow(SupplyNeed Need, SupplyTotals Totals, OwnStock? OwnStock, SupplyEntryRow[] Entries);
public record SupplyDriveRow(SupplyDriveId Id, string Name, string Date, bool Closed, SupplyLineRow[] Lines);

[ReadModel]
[LocalOperation(LocalAccess.DirectLoopback | LocalAccess.PrivateRead)]
public record SupplyDrivesPage(SupplyDriveRow[] Drives, GroupMemberRow[] Members)
{
    [NotAnExport("Private local UI, including member labels.")]
    public static async Task<SupplyDrivesPage> ForSupplyDrives(Guid workspaceId, GroupMembersStore members, AccountSnapshots snapshots,
        IReadModels models, CancellationToken cancellationToken)
    {
        // Loading own stock can be slow, so do it before taking the member lock.
        var before = await models.GetInstanceById<SupplyDriveBook>(workspaceId).WaitAsync(cancellationToken);
        var stock = before?.Drives.Any(drive => !drive.Closed && drive.Needs.Length > 0) == true
            ? await snapshots.Read(new WorkspaceId(workspaceId), models).WaitAsync(cancellationToken) : null;
        try
        {
            return await members.Locked(async () =>
            {
                if (await GroupMembersWorkspaces.Active(workspaceId, models, cancellationToken) is null)
                    throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
                var book = await models.GetInstanceById<SupplyDriveBook>(workspaceId).WaitAsync(cancellationToken);
                return View(book, members.Read(workspaceId), stock);
            }, cancellationToken);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }

    internal static SupplyDrivesPage View(SupplyDriveBook? book, GroupMemberRow[] members, AccountSnapshot? stock)
    {
        var labels = members.ToDictionary(member => member.Id, member => member.Label);
        var drives = book?.Drives ?? [];
        return new([.. drives.Where(drive => !drive.Closed).OrderBy(drive => drive.Date, StringComparer.Ordinal)
            .Concat(drives.Where(drive => drive.Closed).OrderByDescending(drive => drive.Date, StringComparer.Ordinal))
            .Select(drive => new SupplyDriveRow(drive.Id, drive.Name, drive.Date, drive.Closed, [.. drive.Needs.Select(need => LineOf(drive, need))]))], members);

        SupplyLineRow LineOf(SupplyDrive drive, SupplyNeed need) => new(need, SupplyMath.Totals(need, drive.Entries),
            drive.Closed ? null : stock is null ? new(null, false, null) : OwnStock.For(stock, need.ItemId),
            [.. drive.Entries.Where(entry => entry.NeedId == need.Id && !entry.Withdrawn)
                .Select(entry => new SupplyEntryRow(entry, labels.GetValueOrDefault(entry.MemberId, GroupMembersStore.ForgottenLabel)))]);
    }
}
