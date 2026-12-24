using ForeverAtlas.Groups.Splits.Pot;
using ForeverAtlas.Groups.Splits.Starting;

namespace ForeverAtlas.Specs.Groups.Splits.StartingFromRun;

public class when_an_item_cannot_be_added : Specification
{
    [Fact]
    public async Task should_start_the_split_with_the_others_and_name_the_missing_ones()
    {
        var scenario = new RunSplitScenario(RunSplitScenario.Run("run-1", loot: [new(10, 1), new(20, 10_001)]));

        var (response, events, _) = await scenario.Start(scenario.Command("run-1", 10, 20, 30));

        response!.MissingItemIds.ShouldContainOnly(20, 30);
        events.Select(entry => entry.Event).OfType<GroupSplitStarted>().ShouldNotBeEmpty();
        events.Select(entry => entry.Event).OfType<GroupSplitPotItemAdded>().Single().Item.ItemId.ShouldEqual(10);
    }
}
