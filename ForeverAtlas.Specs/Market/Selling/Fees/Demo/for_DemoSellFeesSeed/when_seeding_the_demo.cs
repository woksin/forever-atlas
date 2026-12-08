using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Selling.Fees;
using ForeverAtlas.Market.Selling.Fees.Demo;
using ForeverAtlas.Market.Selling.Preferences;
using ForeverAtlas.Specs.Accounts.Import.Demo.given;

namespace ForeverAtlas.Specs.Market.Selling.Fees.Demo.for_DemoSellFeesSeed;

public class when_seeding_the_demo : a_demo_seed_context
{
    EventForEventSourceId[] _events = [];

    async Task Because() => _events = [.. await new DemoSellFeesSeed().Seed(context)];

    [Fact] public void should_sit_at_position_710() => new DemoSellFeesSeed().Position.ShouldEqual(710);

    [Fact] public void should_set_the_sample_fees_for_the_fixture_market() =>
        _events.Select(entry => (entry.EventSourceId.ToString(), entry.Event)).ShouldEqual(new (string, object)[]
        {
            (SellPreferencesId.For(workspace).ToString(),
                new SellMarketFeesChanged(FixtureMarketProvider.HordeMarket.Scope.Key.Value, 500, null, "Sample auction fees"))
        });
}
