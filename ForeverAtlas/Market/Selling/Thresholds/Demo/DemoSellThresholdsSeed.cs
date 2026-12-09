using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Selling.Preferences;

namespace ForeverAtlas.Market.Selling.Thresholds.Demo;

/// <summary>The demo workspace's sell thresholds.</summary>
public sealed class DemoSellThresholdsSeed : IDemoSeed
{
    public int Position => 711;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        yield return new(SellPreferencesId.For(context.Workspace), new SellThresholdsSet(new(24, ConfidenceClasses.Medium, true)));
    }
}
