using System.Text.Json;
using ForeverAtlas.Market.Opportunities.Features;
using ForeverAtlas.Specs.Market.Opportunities.Lab.for_OpportunityScenario;

namespace ForeverAtlas.Specs.Market.Opportunities.Features.for_RefillModelV1;

public class when_bounding_sellable_units : Specification
{
    JsonElement _demand;

    void Establish() => _demand = ScenarioFixtures.Read().GetProperty("heuristicDemand");

    [Theory]
    [InlineData(true)]
    [InlineData(false)] // MR33
    public void should_bound_sales_after_competition_only_when_eligible_demand_is_known(bool demandKnown)
    {
        var result = RefillModelV1.SellableUnits(_demand.GetProperty("positionUnits").GetInt64(),
            demandKnown ? _demand.GetProperty("eligibleDemand").GetDecimal() : null, _demand.GetProperty("competitorAhead").GetDecimal(),
            _demand.GetProperty("refill").GetDecimal(), _demand.GetProperty("shareBasisPoints").GetInt32());

        result.ShouldEqual(demandKnown ? _demand.GetProperty("expectedSellableUnits").GetInt64() : (long?)null);
    }
}
