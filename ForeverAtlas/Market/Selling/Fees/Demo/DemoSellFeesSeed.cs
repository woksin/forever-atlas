using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Selling.Preferences;

namespace ForeverAtlas.Market.Selling.Fees.Demo;

/// <summary>The demo workspace's sell fees for the fixture market.</summary>
public sealed class DemoSellFeesSeed : IDemoSeed
{
    public int Position => 710;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var marketKey = FixtureMarketProvider.HordeMarket.Scope.Key;
        yield return new(SellPreferencesId.For(context.Workspace),
            new SellMarketFeesChanged(marketKey.Value, 500, null, "Sample auction fees"));
    }
}
