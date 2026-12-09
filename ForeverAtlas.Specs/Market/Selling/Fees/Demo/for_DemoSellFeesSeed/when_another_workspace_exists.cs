using ForeverAtlas.Market.Selling.Fees.Demo;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Market.Selling.Fees.Demo.for_DemoSellFeesSeed;

public class when_another_workspace_exists : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoSellFeesSeed().Seed(context)];

    [Fact] public void should_not_target_the_other_workspaces_preferences() =>
        _events.Select(entry => entry.EventSourceId.ToString()).ShouldNotContain(SellPreferencesId.For(otherWorkspace).ToString());
}
