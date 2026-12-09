using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Specs.Market.Opportunities.Lab.for_OpportunityScenario;

namespace ForeverAtlas.Specs.Market.Opportunities.for_OrderBookObservation;

public class when_normalizing_book_depth : Specification
{
    [Theory]
    [InlineData(-1, 1)]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -1)]
    public void should_refuse_non_positive_levels(long price, long units) =>
        Catch.Exception(() => Divisible(new PriceLevel(price, units)).Normalize()).ShouldBeOfExactType<ArgumentException>();

    [Theory]
    [InlineData(100_000_000_001L, null)]
    [InlineData(10_000L, 100_000_000_001L)]
    public void should_refuse_out_of_range_summary_asks(long lowest, long? median)
    {
        var raw = Divisible() with
        {
            Coverage = BookCoverage.SummaryOnly,
            ExecutionMode = LotExecutionMode.Unknown,
            Levels = null,
            DivisibleOwnershipVerified = false,
            SummaryLowestUnitCopper = lowest,
            SummaryMedianUnitCopper = median
        };

        Catch.Exception(() => raw.Normalize()).ShouldBeOfExactType<ArgumentException>();
    }

    [Fact]
    public void should_refuse_duplicate_price_tiers() =>
        Catch.Exception(() => Divisible(new(10, 1), new(10, 2)).Normalize()).ShouldBeOfExactType<ArgumentException>();

    [Fact]
    public void should_refuse_overflowed_depth_totals() =>
        Catch.Exception(() => Divisible(new PriceLevel(long.MaxValue, 2)).Normalize()).ShouldBeOfExactType<OverflowException>();

    [Fact]
    public void should_refuse_duplicate_lots() =>
        Catch.Exception(() => WholeLots([(1, 12, "same", false), (2, 20, "same", false)]).Normalize())
            .ShouldBeOfExactType<ArgumentException>();

    [Fact]
    public void should_not_treat_missing_depth_as_complete_empty_depth() =>
        Catch.Exception(() => (Divisible() with { Levels = null }).Normalize()).ShouldBeOfExactType<ArgumentException>();

    [Fact]
    public void should_keep_bid_only_and_own_lots_out_of_an_exact_purchase()
    {
        var book = WholeLots([(1, null, "bid", false), (1, 5, "own", true), (2, 11, "fractional", false), (1, 6, "higher", false)]).Normalize();
        var result = AcquisitionWalker.Walk(book, AcquisitionStrategy.PriceGapScenario, 1, book.Evidence.ObservedAt);
        result.Reason.ShouldEqual(OpportunityReason.OwnLotsInBook);
        book.BidOnly.Single().Id.ShouldEqual("bid");

        var cover = AcquisitionWalker.Walk(book, AcquisitionStrategy.FixedQuantity, 2, book.Evidence.ObservedAt);
        var fill = cover.Fill!;
        fill.Lots.Single().Id.ShouldEqual("fractional");
        fill.CostCopper.ShouldEqual(11L);
    }

    [Fact]
    public void should_compare_fractional_unit_asks_without_rounding()
    {
        var book = WholeLots([(1, 6, "integer", false), (2, 11, "fractional", false)]).Normalize();
        var result = AcquisitionWalker.Walk(book, AcquisitionStrategy.PriceGapScenario, 1, book.Evidence.ObservedAt);
        var fill = result.Fill!;
        fill.Lots.Single().Id.ShouldEqual("fractional");
        fill.NextAsk.ShouldEqual(new UnitAsk(6, 1));
    }

    static RawOrderBook Divisible(params PriceLevel[] levels)
    {
        var demo = ScenarioFixtures.Source().Books.Single(book => book.Strategy == AcquisitionStrategy.PriceGapScenario).Book;
        return new(demo.Market, demo.Item, demo.Evidence, BookCoverage.Complete, LotExecutionMode.DivisibleUnits, true, levels, null, true);
    }

    static RawOrderBook WholeLots((int Units, long? Buyout, string Id, bool? Owned)[] lots)
    {
        var demo = ScenarioFixtures.Source().Books.Single(book => book.Strategy == AcquisitionStrategy.FixedQuantity).Book;
        return new(demo.Market, demo.Item, demo.Evidence, BookCoverage.Complete, LotExecutionMode.WholeLotOnly, true, null,
            lots.Select(lot => new AuctionLot(lot.Id, demo.Item, lot.Units, lot.Buyout, lot.Owned)).ToArray());
    }
}
