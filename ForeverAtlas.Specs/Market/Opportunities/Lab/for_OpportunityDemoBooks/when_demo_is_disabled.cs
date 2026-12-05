using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Lab;
using ForeverAtlas.Specs.Market.Opportunities.Lab.for_OpportunityScenario;

namespace ForeverAtlas.Specs.Market.Opportunities.Lab.for_OpportunityDemoBooks;

public class when_demo_is_disabled : Specification
{
    [Fact]
    public void should_not_publish_the_replay_books()
    {
        var result = OpportunityDemoBooks.ListOpportunityDemoBooks(ScenarioFixtures.Source(enabled: false));
        result.Status.ShouldEqual(OpportunityStatus.Blocked);
        result.Books.Length.ShouldEqual(0);
    }

    [Fact]
    public void should_refuse_a_direct_scenario_query()
    {
        var result = OpportunityScenario.EvaluateOpportunityScenario(MarketKey.NotSet, MarketItemId.NotSet,
            AcquisitionStrategy.PriceGapScenario, 1, "500000", 24, "14900", "8000", 500, "0", "0", 0, 0,
            false, false, ScenarioFixtures.Source(enabled: false));
        result.Reason.ShouldEqual(OpportunityReason.DemoDisabled);
    }
}
