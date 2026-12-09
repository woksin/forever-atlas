using ForeverAtlas.Inventory.Reservations.History;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Inventory.Reservations.History.for_ItemReserveUndo;

public class when_deciding_the_undo_of_a_reserve_change
{
    const int Item = 2589;

    static readonly WorkspaceId workspace = WorkspaceId.New();

    static ReserveLevel Level(int quantity, string earmark) => new(Item, new(quantity), new(earmark));

    [Theory]
    [InlineData(4, "raid", 4, "raid")] // The reserve replaced an earlier one.
    [InlineData(null, null, 0, "")] // The reserve was the first one, so the undo clears it.
    public void should_set_the_reserve_back_to_what_it_was_before_the_change(int? priorQuantity, string? priorEarmark, int quantity, string earmark)
    {
        var before = priorQuantity is { } prior ? Level(prior, priorEarmark!) : null;

        var (compensation, problem) = ItemReserveUndo.Decide(workspace, before, Level(9, "guild"));

        problem.ShouldBeNull();
        compensation.ShouldEqual(new ItemReserveSet(workspace, Item, quantity, earmark));
    }

    [Fact]
    public void should_refuse_when_the_stream_holds_no_reserve()
    {
        var (compensation, problem) = ItemReserveUndo.Decide(workspace, Level(4, "raid"), null);

        compensation.ShouldBeNull();
        problem.ShouldEqual("That change cannot be undone.");
    }
}
