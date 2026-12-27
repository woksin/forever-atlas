using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.SupplyDrives.Closing;
using ForeverAtlas.Groups.SupplyDrives.HandIns.Recording;
using ForeverAtlas.Groups.SupplyDrives.HandIns.Voiding;
using ForeverAtlas.Groups.SupplyDrives.Needs.Adding;
using ForeverAtlas.Groups.SupplyDrives.Needs.ChangingAmount;
using ForeverAtlas.Groups.SupplyDrives.Needs.Removing;
using ForeverAtlas.Groups.SupplyDrives.Promises.Recording;
using ForeverAtlas.Groups.SupplyDrives.Promises.Withdrawing;
using ForeverAtlas.Groups.SupplyDrives.Starting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Groups.SupplyDrives.Listing;

// Backups store the number.
public enum SupplyEntryKind { Promise = 0, HandIn = 1 }

public record SupplyNeed(SupplyNeedId Id, int ItemId, int Amount);

public record SupplyEntry(SupplyEntryId Id, SupplyNeedId NeedId, GroupMemberId MemberId, SupplyEntryKind Kind, int Amount, bool Withdrawn);

// Entries keep their recorded order. Withdrawn entries and removed lines stay as receipts, so a late retry cannot revive them.
public record SupplyDrive(SupplyDriveId Id, string Name, string Date, bool Closed, SupplyNeed[] Needs, SupplyEntry[] Entries, SupplyNeedId[] RemovedNeeds);

[ReadModel]
public record SupplyDriveBook(WorkspaceId Id, SupplyDrive[] Drives)
{
    internal bool HasNeed(SupplyNeedId id) => Drives.Any(drive => drive.RemovedNeeds.Contains(id) || drive.Needs.Any(need => need.Id == id));
    internal bool HasEntry(SupplyEntryId id) => Drives.Any(drive => drive.Entries.Any(entry => entry.Id == id));

    public static SupplyDriveBook Reduce(SupplyDriveStarted started, SupplyDriveBook? current)
    {
        var book = current ?? new SupplyDriveBook(started.WorkspaceId, []);
        return book.Drives.Any(drive => drive.Id == started.DriveId) ? book
            : book with { Drives = [.. book.Drives, new(started.DriveId, started.Name, started.Date, false, [], [], [])] };
    }

    public static SupplyDriveBook? Reduce(SupplyNeedAdded added, SupplyDriveBook? current) => current?.HasNeed(added.NeedId) != false ? current
        : current.Change(added.DriveId, drive => drive with { Needs = [.. drive.Needs, new(added.NeedId, added.ItemId, added.Amount)] });

    public static SupplyDriveBook? Reduce(SupplyNeedAmountChanged changed, SupplyDriveBook? current) => current?.Change(changed.DriveId, drive => drive with
    {
        Needs = [.. drive.Needs.Select(need => need.Id == changed.NeedId ? need with { Amount = changed.Amount } : need)],
    });

    public static SupplyDriveBook? Reduce(SupplyNeedRemoved removed, SupplyDriveBook? current) => current?.Change(removed.DriveId, drive =>
        drive.RemovedNeeds.Contains(removed.NeedId) ? drive : drive with
        {
            Needs = [.. drive.Needs.Where(need => need.Id != removed.NeedId)],
            RemovedNeeds = [.. drive.RemovedNeeds, removed.NeedId],
        });

    public static SupplyDriveBook? Reduce(SupplyPromised promised, SupplyDriveBook? current) => current?.Record(promised.DriveId,
        new(promised.EntryId, promised.NeedId, promised.MemberId, SupplyEntryKind.Promise, promised.Amount, false));

    public static SupplyDriveBook? Reduce(SupplyPromiseWithdrawn withdrawn, SupplyDriveBook? current) =>
        current?.Withdraw(withdrawn.DriveId, withdrawn.EntryId, SupplyEntryKind.Promise);

    public static SupplyDriveBook? Reduce(SupplyHandedIn handedIn, SupplyDriveBook? current) => current?.Record(handedIn.DriveId,
        new(handedIn.EntryId, handedIn.NeedId, handedIn.MemberId, SupplyEntryKind.HandIn, handedIn.Amount, false));

    public static SupplyDriveBook? Reduce(SupplyHandInVoided voided, SupplyDriveBook? current) =>
        current?.Withdraw(voided.DriveId, voided.EntryId, SupplyEntryKind.HandIn);

    public static SupplyDriveBook? Reduce(SupplyDriveClosed closed, SupplyDriveBook? current) =>
        current?.Change(closed.DriveId, drive => drive with { Closed = true });

    public static SupplyDriveBook? Reduce(WorkspaceDeleted deleted, SupplyDriveBook? current) => null;

    SupplyDriveBook Change(SupplyDriveId id, Func<SupplyDrive, SupplyDrive> change) =>
        this with { Drives = [.. Drives.Select(drive => drive.Id == id ? change(drive) : drive)] };

    SupplyDriveBook Record(SupplyDriveId id, SupplyEntry entry) =>
        HasEntry(entry.Id) ? this : Change(id, drive => drive with { Entries = [.. drive.Entries, entry] });

    SupplyDriveBook Withdraw(SupplyDriveId id, SupplyEntryId entryId, SupplyEntryKind kind) => Change(id, drive => drive with
    {
        Entries = [.. drive.Entries.Select(entry => entry.Id == entryId && entry.Kind == kind ? entry with { Withdrawn = true } : entry)],
    });
}
