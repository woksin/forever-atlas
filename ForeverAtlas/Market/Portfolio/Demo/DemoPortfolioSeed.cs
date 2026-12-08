using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Market.Providers.Fixture;
using static ForeverAtlas.Professions.Catalog.SyntheticCatalog;

namespace ForeverAtlas.Market.Portfolio.Demo;

/// <summary>The demo workspace's two manual silk cloth trades.</summary>
public sealed class DemoPortfolioSeed : IDemoSeed
{
    public int Position => 740;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var marketKey = FixtureMarketProvider.HordeMarket.Scope.Key;
        var workspace = context.Workspace;
        var now = context.Now;
        var position = PositionId.For(workspace, marketKey, SilkCloth);
        yield return new(position, new ManualTradeRecorded(workspace, marketKey, SilkCloth, "Silk Cloth", TradeSide.Buy,
            20, 250, 0, now.AddDays(-6), "Sample purchase"));
        yield return new(position, new ManualTradeRecorded(workspace, marketKey, SilkCloth, "Silk Cloth", TradeSide.Sell,
            8, 600, 240, now.AddDays(-3), "Sample sale"));
    }
}
