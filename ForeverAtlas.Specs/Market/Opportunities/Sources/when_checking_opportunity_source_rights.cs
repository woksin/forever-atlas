using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Auctionator;

namespace ForeverAtlas.Specs.Market.Opportunities.Sources;

public class when_checking_opportunity_source_rights : Specification
{
    [Theory]
    [InlineData("ahledger")]
    [InlineData("auctionhouse-fyi")]
    [InlineData("auctionhouse-tk")]
    [InlineData("unregistered-source")]
    public void should_block_durable_evidence_and_disclosure_without_a_grant(string source)
    {
        SourceRights.CanPersist(source, SourceCapabilities.ItemSummary).ShouldBeFalse();
        SourceRights.CanPersist(source, SourceCapabilities.DerivedPersistence).ShouldBeFalse();
        SourceRights.CanExport(source, SourceCapabilities.ItemSummary).ShouldBeFalse();
        SourceRights.CanShowToAi(source, SourceCapabilities.ItemSummary).ShouldBeFalse();
    }

    [Fact]
    public void should_permit_own_price_summaries_only_for_local_research()
    {
        SourceRights.CanPersist(AuctionatorScanProvider.Id, SourceCapabilities.ItemSummary).ShouldBeTrue();
        SourceRights.CanPersist(AuctionatorScanProvider.Id, SourceCapabilities.AggregateDepth).ShouldBeFalse();
        SourceRights.CanExport(AuctionatorScanProvider.Id, SourceCapabilities.ItemSummary).ShouldBeFalse();
        SourceRights.CanShowToAi(AuctionatorScanProvider.Id, SourceCapabilities.ItemSummary).ShouldBeFalse();
    }
}
