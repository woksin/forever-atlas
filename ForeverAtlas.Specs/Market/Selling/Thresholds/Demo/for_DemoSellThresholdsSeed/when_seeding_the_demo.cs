using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Thresholds;
using ForeverAtlas.Market.Selling.Thresholds.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Market.Selling.Thresholds.Demo.for_DemoSellThresholdsSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoSellThresholdsSeed().Seed(context)];

    [Fact] public void should_sit_at_position_711() => new DemoSellThresholdsSeed().Position.ShouldEqual(711);

    [Fact] public void should_set_the_demo_sell_threshold() =>
        _events.Select(entry => (entry.EventSourceId.ToString(), entry.Event)).ShouldEqual(new (string, object)[]
        {
            (SellPreferencesId.For(workspace).ToString(), new SellThresholdsSet(new(24, ConfidenceClasses.Medium, true)))
        });
}
