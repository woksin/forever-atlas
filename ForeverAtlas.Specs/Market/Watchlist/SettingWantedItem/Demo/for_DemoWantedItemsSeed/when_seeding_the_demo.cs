using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Market.Watchlist.SettingWantedItem.Demo.for_DemoWantedItemsSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoWantedItemsSeed().Seed(context)];

    [Fact] public void should_sit_at_position_730() => new DemoWantedItemsSeed().Position.ShouldEqual(730);

    [Fact] public void should_want_a_wand_for_the_tailor_then_mageweave_for_the_courier() =>
        _events.Select(entry => (entry.EventSourceId.ToString(), entry.Event)).ShouldEqual(new (string, object)[]
        {
            (workspace.ToString(), new WantedItemSet(context.Character(Aster), Wand, 30, null)),
            (workspace.ToString(), new WantedItemSet(context.Character(Ember), BoltOfMageweave, null, null))
        });
}
