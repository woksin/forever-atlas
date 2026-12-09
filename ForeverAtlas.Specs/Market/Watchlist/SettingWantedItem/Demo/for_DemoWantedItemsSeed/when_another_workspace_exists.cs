using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Market.Watchlist.SettingWantedItem.Demo.for_DemoWantedItemsSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoWantedItemsSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspace() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldNotContain(otherWorkspace.ToString());

    [Fact] public void should_not_set_wanted_items_for_the_other_workspaces_characters() =>
        _events.Select(entry => ((WantedItemSet)entry.Event).OwnerId.ToString())
            .Intersect(otherContext.Characters.Values.Select(character => character.ToString())).ShouldBeEmpty();
}
