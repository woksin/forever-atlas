using ForeverAtlas.Market.Portfolio;
using ForeverAtlas.Market.Portfolio.Demo;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Specs.Market.Portfolio.Demo.for_DemoPortfolioSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoPortfolioSeed().Seed(context)];

    [Fact] public void should_sit_at_position_740() => new DemoPortfolioSeed().Position.ShouldEqual(740);

    [Fact] public void should_record_a_purchase_six_days_back_then_a_sale_three_days_back() =>
        _events.Select(entry => (entry.EventSourceId.ToString(), entry.Event)).ShouldEqual(new (string, object)[]
        {
            (PositionId.For(workspace, FixtureMarketProvider.HordeMarketKey, SilkCloth).ToString(),
                new ManualTradeRecorded(workspace, FixtureMarketProvider.HordeMarketKey, SilkCloth, "Silk Cloth", TradeSide.Buy,
                    20, 250, 0, anchor.AddDays(-6), "Sample purchase")),
            (PositionId.For(workspace, FixtureMarketProvider.HordeMarketKey, SilkCloth).ToString(),
                new ManualTradeRecorded(workspace, FixtureMarketProvider.HordeMarketKey, SilkCloth, "Silk Cloth", TradeSide.Sell,
                    8, 600, 240, anchor.AddDays(-3), "Sample sale"))
        });
}
