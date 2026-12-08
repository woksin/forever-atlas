using ForeverAtlas.Market.Portfolio;
using ForeverAtlas.Market.Portfolio.Demo;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Market.Portfolio.Demo.for_DemoPortfolioSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoPortfolioSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspaces_position() =>
        _events.Select(entry => entry.EventSourceId.ToString())
            .ShouldNotContain(PositionId.For(otherWorkspace, FixtureMarketProvider.HordeMarketKey, SilkCloth).ToString());

    [Fact] public void should_not_record_a_trade_for_the_other_workspace() =>
        _events.Select(entry => ((ManualTradeRecorded)entry.Event).WorkspaceId).Contains(otherWorkspace).ShouldBeFalse();
}
