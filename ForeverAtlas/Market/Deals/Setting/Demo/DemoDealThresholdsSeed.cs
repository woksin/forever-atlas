using ForeverAtlas.Accounts.Import.Demo;
using ForeverAtlas.Market.Deals.Preferences;

namespace ForeverAtlas.Market.Deals.Setting.Demo;

/// <summary>The demo workspace's deal thresholds.</summary>
public sealed class DemoDealThresholdsSeed : IDemoSeed
{
    public int Position => 700;

    public Task<IEnumerable<EventForEventSourceId>> Seed(DemoSeedContext context) => Task.FromResult(Events(context));

    static IEnumerable<EventForEventSourceId> Events(DemoSeedContext context)
    {
        var thresholds = DealThresholds.Default with { BelowTypicalPercent = 65, MinimumProfitCopper = 100, ShowStale = true };
        yield return new(DealPreferencesId.For(context.Workspace), new DealThresholdsSet(thresholds));
    }
}
