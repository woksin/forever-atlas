using ForeverAtlas.Inventory.Restock.Substitutions;
using ForeverAtlas.Inventory.Restock.Substitutions.History;
using ForeverAtlas.Inventory.Restock.Substitutions.Removing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Inventory.Restock.Substitutions.History.for_ConsumableGroupUndo;

public class when_deciding_the_undo_of_a_group_change
{
    static readonly WorkspaceId _workspace = WorkspaceId.New();
    static readonly ConsumableGroupId _id = new(Guid.NewGuid());
    static readonly ConsumableGroup _earlier = new(_id, "Healing", [118, 858]);
    static readonly ConsumableGroup _later = new(_id, "Healing", [118, 858, 929]);

    static ConsumableGroupEntry Change(ConsumableGroup? before, ConsumableGroup? after) => new(7, DateTimeOffset.UnixEpoch, _id, before, after);

    [Fact]
    public void should_save_the_earlier_group_when_the_change_replaced_it() =>
        ConsumableGroupUndo.Decide(_workspace, Change(_earlier, _later)).ShouldEqual(new ConsumableGroupSaved(_workspace, _earlier));

    [Fact]
    public void should_save_the_group_back_when_the_change_removed_it() =>
        ConsumableGroupUndo.Decide(_workspace, Change(_earlier, null)).ShouldEqual(new ConsumableGroupSaved(_workspace, _earlier));

    [Fact]
    public void should_remove_the_group_when_the_change_created_it() =>
        ConsumableGroupUndo.Decide(_workspace, Change(null, _later)).ShouldEqual(new ConsumableGroupRemoved(_workspace, _id));
}
