using Cratis.Arc.Commands;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Splits.Seats;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record AssignGroupSplitSeat(WorkspaceId WorkspaceId, GroupSplitId SplitId, int Seat, GroupMemberId? MemberId) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split,
        GroupMembersStore members, TimeProvider clock, ICommandContextAccessor context)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId) is { } refusal) return refusal;
        if (Seat < 1 || Seat > split!.SeatCount) return SplitChange.Error("Choose a seat in this split.");
        if (split.Seats[Seat - 1].MemberId == MemberId) return SplitChange.NoChange();
        if (MemberId is not null)
        {
            if (!SplitMemberCommandScope.HoldsLease(context)) return SplitChange.Error("Private group member storage is unavailable.");
            if (split.Seats.Any(seat => seat.MemberId == MemberId)) return SplitChange.Error("This member already has a seat.");
            try
            {
                if (!members.Contains(WorkspaceId.Value, MemberId)) return SplitChange.Error("Choose a saved group member.");
                members.Use(WorkspaceId.Value, [MemberId], clock.GetUtcNow());
            }
            catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
            {
                return SplitChange.Error("Private group member storage is unavailable.");
            }
        }
        return MemberId is null ? SplitChange.Fact(new GroupSplitSeatCleared(Seat)) : SplitChange.Fact(new GroupSplitSeatAssigned(Seat, MemberId));
    }
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record RecordGroupSplitSeatTime(WorkspaceId WorkspaceId, GroupSplitId SplitId, int Seat, int Minutes) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId) is { } refusal) return refusal;
        if (Seat < 1 || Seat > split!.SeatCount || Minutes is < 0 or > 10_080)
            return SplitChange.Error("Choose a seat and enter minutes present from 0 to 10080.");
        return split.Seats[Seat - 1].Minutes == Minutes ? SplitChange.NoChange() : SplitChange.Fact(new GroupSplitSeatTimeRecorded(Seat, Minutes));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-seat-assigned")]
public record GroupSplitSeatAssigned(int Seat, GroupMemberId MemberId);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-seat-cleared")]
public record GroupSplitSeatCleared(int Seat);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-seat-time-recorded")]
public record GroupSplitSeatTimeRecorded(int Seat, int Minutes);
