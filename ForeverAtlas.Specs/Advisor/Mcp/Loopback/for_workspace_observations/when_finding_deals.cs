using ForeverAtlas.Advisor.Tools.WorkspaceReads;

namespace ForeverAtlas.Specs.Advisor.Mcp.Loopback.for_workspace_observations;

public class when_finding_deals : given.two_workspaces_with_scans
{
    DealObservations _result = null!;

    async Task Because() => _result = await Call(tools => tools.Deals(_market.Value, default));

    [Fact]
    public void should_find_a_comparison_from_the_granted_workspace_scan() =>
        _result.Deals.UntrustedObservations.Any(deal => deal.ItemId == OwnItem).ShouldBeTrue();

    [Theory]
    [InlineData(ForeignItem)]
    [InlineData(LegacyItem)]
    public void should_not_find_comparisons_from_scans_the_grant_does_not_own(int itemId) =>
        _result.Deals.UntrustedObservations.Any(deal => deal.ItemId == itemId).ShouldBeFalse();

    [Fact]
    public void should_only_count_the_granted_workspace_scan_as_evidence() => _result.ScannedItems.ShouldEqual(1);
}
