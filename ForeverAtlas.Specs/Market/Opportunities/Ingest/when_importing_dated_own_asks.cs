using Cratis.Chronicle.Events;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Ingest;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Market.Sources.WorkspaceScans;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Specs.Market.Opportunities.Ingest;

public class when_importing_dated_own_asks : Specification
{
    static readonly DateTimeOffset _observedAt = new(2026, 12, 5, 8, 0, 0, TimeSpan.Zero);
    static readonly MarketKey _market = MarketKey.For("eu", "pve", "horde");

    [Fact]
    public void should_keep_the_ask_but_offer_no_purchase_cost()
    {
        var imported = Import(new(_observedAt, 10, 20, null, 5, null));
        var context = Context(imported);
        var book = OwnScanBooks.From(imported, context).Single();

        book.Coverage.ShouldEqual(BookCoverage.SummaryOnly);
        book.SummaryLowestUnitCopper.ShouldEqual((long?)10);
        book.SummaryMedianUnitCopper.ShouldEqual((long?)20);
        book.SummaryQuantity.ShouldEqual((long?)5);
        AcquisitionWalker.Walk(book, AcquisitionStrategy.FixedQuantity, 1, context.Occurred).Reason.ShouldEqual(OpportunityReason.DepthUnavailable);
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData(-1L, null, null)]
    [InlineData(0L, null, null)]
    [InlineData(long.MaxValue, null, null)]
    [InlineData(20L, 10L, null)]
    [InlineData(10L, null, 0L)]
    public void should_not_store_an_impossible_or_missing_ask(long? lowest, long? median, long? quantity)
    {
        var imported = Import(new(_observedAt, lowest, median, null, quantity, null));
        OwnScanBooks.From(imported, Context(imported)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("inferred", AuctionatorScanProvider.Id)]
    [InlineData("observed", "ahledger")]
    [InlineData("observed", "auctionhouse-fyi")]
    public void should_not_store_unknown_scan_times_or_unpermitted_sources(string factType, string source)
    {
        var imported = Import(new(_observedAt, 10, null, null, null, null));
        var row = imported with { Observation = imported.Observation with { FactType = factType, ProviderId = source } };
        OwnScanBooks.From(row, Context(row)).ShouldBeEmpty();
    }

    [Fact]
    public void should_not_assign_a_scan_to_a_different_workspace()
    {
        var imported = Import(new(_observedAt, 10, null, null, null, null));
        OwnScanBooks.From(imported with { WorkspaceId = WorkspaceId.New() }, Context(imported)).ShouldBeEmpty();
    }

    static AuctionScanImportedIntoWorkspace Import(ObservedSnapshot point) => new(WorkspaceId.New(),
        new(_market, 414, "", "", AuctionatorScanProvider.Id, "local-house", AuctionatorScanProvider.SchemaVersion,
            FactTypes.Observed, _observedAt.AddMinutes(10), IsFixture: false, Snapshots: [point]));

    static EventContext Context(AuctionScanImportedIntoWorkspace imported) =>
        EventContext.EmptyWithEventSourceId(WorkspaceScanItemId.For(imported.WorkspaceId, imported.Observation.MarketKey, 414)) with
        {
            Occurred = imported.Observation.RetrievedAt
        };
}
