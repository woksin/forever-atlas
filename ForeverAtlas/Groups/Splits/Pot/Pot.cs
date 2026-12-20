using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Groups.Splits.Pot;

public record SplitItem(int ItemId, int Quantity, long EstimateUnitCopper);

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record AddGroupSplitPotItem(WorkspaceId WorkspaceId, GroupSplitId SplitId, SplitItem Item) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId) is { } refusal) return refusal;
        if (Item is not { ItemId: > 0, Quantity: > 0 and <= SplitChange.MaxQuantity, EstimateUnitCopper: >= 0 and <= SplitChange.MaxEstimateUnitCopper })
            return SplitChange.Error("Enter an item ID, a positive quantity and an optional estimate in copper per item.");
        var previous = split!.Items.SingleOrDefault(item => item.ItemId == Item.ItemId);
        if (previous == Item) return SplitChange.NoChange();
        if (previous is not null) return SplitChange.Error("Remove the previous pot item before adding a correction.");
        if (split.Items.Length >= SplitChange.MaxRows) return SplitChange.Error("This split has reached its pot item limit.");
        return SplitChange.Fact(new GroupSplitPotItemAdded(Item));
    }
}

[Command]
[LocalOperation(LocalAccess.DirectLoopback)]
public record RemoveGroupSplitPotItem(WorkspaceId WorkspaceId, GroupSplitId SplitId, int ItemId) : IGroupSplitCommand
{
    public Result<IEnumerable<object>, ValidationResult> Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, GroupSplit? split)
    {
        if (SplitChange.Check(workspace, split, WorkspaceId) is { } refusal) return refusal;
        if (split!.Sales.Any(sale => sale.ItemId == ItemId)) return SplitChange.Error("Unlink this item's sales before removing it.");
        return split.Items.Any(item => item.ItemId == ItemId) ? SplitChange.Fact(new GroupSplitPotItemRemoved(ItemId)) : SplitChange.NoChange();
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-pot-item-added")]
public record GroupSplitPotItemAdded(SplitItem Item);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("group-split-pot-item-removed")]
public record GroupSplitPotItemRemoved(int ItemId);
