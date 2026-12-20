using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Splits.Costs;

public enum SplitCostKind { Repairs, Consumables, LostDeposit, Other }

public record SplitCost(Guid Id, SplitCostKind Kind, long Copper)
{
    internal bool IsLostDeposit => Kind == SplitCostKind.LostDeposit;
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record RecordGroupSplitCost(WorkspaceId WorkspaceId, GroupSplitId SplitId, SplitCost Cost) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId) is { } refusal) return refusal;
        if (Cost is null || Cost.Id == Guid.Empty || !Enum.IsDefined(Cost.Kind) || Cost.Copper is <= 0 or > SplitChange.MaxCopper)
            return SplitChange.Error("Choose a cost type and enter a positive amount in copper.");
        if (split!.Costs.Any(cost => cost.Id == Cost.Id)) return SplitChange.NoChange();
        if (split.Costs.Length >= SplitChange.MaxRows) return SplitChange.Error("This split has reached its cost limit.");
        return SplitChange.Fact(new GroupSplitCostRecorded(Cost));
    }
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record RemoveGroupSplitCost(WorkspaceId WorkspaceId, GroupSplitId SplitId, Guid CostId) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId) is { } refusal) return refusal;
        return split!.Costs.Any(cost => cost.Id == CostId) ? SplitChange.Fact(new GroupSplitCostRemoved(CostId)) : SplitChange.NoChange();
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-cost-recorded")]
public record GroupSplitCostRecorded(SplitCost Cost);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-cost-removed")]
public record GroupSplitCostRemoved(Guid Id);
