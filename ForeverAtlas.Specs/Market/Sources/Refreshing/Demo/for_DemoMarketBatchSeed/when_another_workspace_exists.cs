using ForeverAtlas.Market;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Sources.Refreshing.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Market.Sources.Refreshing.Demo.for_DemoMarketBatchSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoMarketBatchSeed().Seed(context)];

    [Fact] public void should_not_target_either_workspace_or_their_characters() =>
        _events.Select(entry => entry.EventSourceId.ToString()).Intersect(context.Characters.Values.Concat(otherContext.Characters.Values)
            .Select(character => character.ToString()).Append(workspace.ToString()).Append(otherWorkspace.ToString())).ShouldBeEmpty();

    [Fact] public void should_record_no_workspace_scan_import() =>
        _events.Select(entry => entry.Event.GetType().Name).Contains("AuctionScanImportedIntoWorkspace").ShouldBeFalse();

    [Fact] public void should_observe_only_the_fixture_horde_market() =>
        _events.Select(entry => entry.Event).OfType<MarketSnapshotsObserved>()
            .All(observed => observed.MarketKey == FixtureMarketProvider.HordeMarketKey).ShouldBeTrue();
}
