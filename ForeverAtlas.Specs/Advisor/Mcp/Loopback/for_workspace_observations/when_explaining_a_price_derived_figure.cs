using ForeverAtlas.Inventory.Holdings;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_explaining_a_price_derived_figure : given.two_workspaces_with_scans
{
    [Theory]
    [InlineData("sell-through-adjusted-value:81501")]
    [InlineData("market-price-quote:81501")]
    [InlineData("gold-goal-feasibility:4d3f21c4-81ea-46a1-8a0d-f25457bd8930:liquid-stock")]
    public async Task should_not_return_market_evidence(string figureId)
    {
        var result = await Call(tools => tools.ExplainFigure(figureId, default));

        result.Knowledge.ShouldEqual(Knowledge.Unknown);
        result.Inputs.ShouldBeNull();
        result.UntrustedSources.Length.ShouldEqual(0);
        (result.Reason is not null).ShouldBeTrue();
    }
}
