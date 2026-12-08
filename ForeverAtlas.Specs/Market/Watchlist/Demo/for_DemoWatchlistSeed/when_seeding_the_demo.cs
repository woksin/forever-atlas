using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Market.Watchlist.Demo.for_DemoWatchlistSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoWatchlistSeed().Seed(context)];

    [Fact] public void should_sit_at_position_720() => new DemoWatchlistSeed().Position.ShouldEqual(720);

    [Fact] public void should_watch_silk_cloth_and_then_set_its_alert_threshold() =>
        _events.Select(entry => (entry.EventSourceId.ToString(), entry.Event)).ShouldEqual(new (string, object)[]
        {
            (WatchlistEntryId.For(workspace, FixtureMarketProvider.HordeMarketKey, SilkCloth).ToString(),
                new ItemAddedToWatchlist(workspace, FixtureMarketProvider.HordeMarketKey, SilkCloth)),
            (WatchlistEntryId.For(workspace, FixtureMarketProvider.HordeMarketKey, SilkCloth).ToString(),
                new WatchlistAlertThresholdSet(workspace, FixtureMarketProvider.HordeMarketKey, SilkCloth, 350, null))
        });
}
