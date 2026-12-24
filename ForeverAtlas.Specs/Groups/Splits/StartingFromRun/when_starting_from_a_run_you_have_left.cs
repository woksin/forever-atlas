using ForeverAtlas.Groups.Splits;
using ForeverAtlas.Groups.Splits.Pot;
using ForeverAtlas.Groups.Splits.Starting;

namespace ForeverAtlas.Specs.Groups.Splits.StartingFromRun;

public class when_starting_from_a_run_you_have_left : Specification
{
    [Fact]
    public async Task should_add_only_the_ticked_items_with_the_recap_quantity_and_no_estimate()
    {
        var scenario = new RunSplitScenario(RunSplitScenario.Run("run-1", loot: [new(10, 3), new(20, 1)]));

        var (response, events, refused) = await scenario.Start(scenario.Command("run-1", 10, 10));

        refused.ShouldBeFalse();
        response!.MissingItemIds.ShouldBeEmpty();
        var split = events.Where(entry => entry.EventSourceId == GroupSplitId.ForRun(scenario.WorkspaceId, "run-1")).Select(entry => entry.Event).ToArray();
        split.OfType<GroupSplitStarted>().Single().SeatCount.ShouldEqual(5);
        split.OfType<GroupSplitPotItemAdded>().Single().Item.ShouldEqual(new SplitItem(10, 3, 0));
        events.Single(entry => entry.EventSourceId == scenario.WorkspaceId).Event.ShouldEqual(new WorkspaceGroupSplitIndexed(response.SplitId.Value));
    }
}
