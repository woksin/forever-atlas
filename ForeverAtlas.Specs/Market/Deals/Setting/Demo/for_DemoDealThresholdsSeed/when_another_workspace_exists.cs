using ForeverAtlas.Market.Deals.Preferences;
using ForeverAtlas.Market.Deals.Setting.Demo;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Market.Deals.Setting.Demo.for_DemoDealThresholdsSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoDealThresholdsSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspaces_preferences() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldNotContain(DealPreferencesId.For(otherWorkspace).ToString());
}
