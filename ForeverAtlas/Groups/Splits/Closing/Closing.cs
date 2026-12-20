using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Groups.Splits.Seats;
using Cratis.Arc.Commands;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Splits.Closing;

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record CloseGroupSplit(WorkspaceId WorkspaceId, GroupSplitId SplitId) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split, TimeProvider clock)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId, edit: false) is { } refusal) return refusal;
        if (!SplitMath.Calculate(split!).Ready) return SplitChange.Error("Record time present before closing a time-weighted split.");
        return SplitChange.Fact(new GroupSplitClosed(clock.GetUtcNow()));
    }
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record ReopenGroupSplit(WorkspaceId WorkspaceId, GroupSplitId SplitId) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split,
        GroupMembersStore members, TimeProvider clock, ICommandContextAccessor context)
    {
        if (split is null || workspace is not { IsDeleted: false, IsDemo: false } || split.WorkspaceId != WorkspaceId || workspace.Id != WorkspaceId)
            return SplitChange.Error("Choose a split in the active workspace.");
        if (split.ClosedAt is null) return SplitChange.NoChange();
        if (!split.MemberIds.Any()) return SplitChange.Fact(new GroupSplitReopened());
        if (!SplitMemberCommandScope.HoldsLease(context)) return SplitChange.Error("Private group member storage is unavailable.");
        try { members.Use(WorkspaceId.Value, split.MemberIds, clock.GetUtcNow()); }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            return SplitChange.Error("Private group member storage is unavailable.");
        }
        return SplitChange.Fact(new GroupSplitReopened());
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-closed")]
public record GroupSplitClosed(DateTimeOffset At);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-reopened")]
public record GroupSplitReopened;
