using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Market.Selling.Thresholds.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Market.Selling.Thresholds.Demo.for_DemoSellThresholdsSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoSellThresholdsSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspaces_preferences() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldNotContain(SellPreferencesId.For(otherWorkspace).ToString());
}
