using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_reading_sell_through_outcomes : given.two_workspaces_with_auction_outcomes
{
    SellThroughObservations _result = null!;

    async Task Because() => _result = await Call(tools => tools.SellThrough(default));

    [Fact]
    public void should_only_return_the_granted_workspace_item() =>
        _result.Outcomes.UntrustedObservations.Single().ItemId.ShouldEqual(OwnItem);

    [Fact]
    public void should_count_the_granted_workspace_sale() =>
        _result.Outcomes.UntrustedObservations.Single().Sold.ShouldEqual(1);
}
