using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Deals.Setting;
using ForeverAtlas.Market.Deals.Setting.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Market.Deals.Setting.Demo.for_DemoDealThresholdsSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoDealThresholdsSeed().Seed(context)];

    [Fact] public void should_sit_at_position_700() => new DemoDealThresholdsSeed().Position.ShouldEqual(700);

    [Fact] public void should_set_the_demo_thresholds_on_the_workspace_preferences() =>
        _events.Select(entry => (entry.EventSourceId.ToString(), entry.Event)).ShouldEqual(new (string, object)[]
        {
            (DealPreferencesId.For(workspace).ToString(),
                new DealThresholdsSet(DealThresholds.Default with { BelowTypicalPercent = 65, MinimumProfitCopper = 100, ShowStale = true }))
        });
}
