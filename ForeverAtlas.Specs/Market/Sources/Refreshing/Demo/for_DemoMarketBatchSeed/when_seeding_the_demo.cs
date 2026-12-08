using ForeverAtlas.Market;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Sources.Refreshing.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using static ForeverAtlas.Accounts.Import.DemoAccountFixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Market.Sources.Refreshing.Demo.for_DemoMarketBatchSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoMarketBatchSeed().Seed(context)];

    [Fact] public void should_sit_at_position_750() => new DemoMarketBatchSeed().Position.ShouldEqual(750);

    [Fact] public void should_observe_the_seven_fixture_items_in_order_on_their_shared_streams() =>
        _events.Where(entry => entry.Event is MarketSnapshotsObserved)
            .Select(entry => (entry.EventSourceId.ToString(), ((MarketSnapshotsObserved)entry.Event).ItemId))
            .ShouldEqual(new[] { SilkCloth, MageweaveCloth, BoltOfSilk, BoltOfMageweave, SilkenThread, BlackMageweaveVest, Wand }
                .Select(item => (MarketItemId.For(FixtureMarketProvider.HordeMarketKey, item).ToString(), item)));

    [Fact] public void should_end_with_one_batch_ingested_fact_covering_the_seven_items() =>
        ((MarketBatchIngested)_events[^1].Event).ItemCount.ShouldEqual(7);

    [Fact] public void should_record_the_scan_four_hours_before_now() =>
        ((MarketBatchIngested)_events[^1].Event).RetrievedAt.ShouldEqual(anchor.AddHours(-4));

    [Fact] public void should_append_nothing_beyond_the_shared_facts() =>
        _events.Length.ShouldEqual(8);
}
