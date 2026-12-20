using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Market.Selling.Timing;

namespace ForeverAtlas.Specs.Market.Selling.Timing.for_SaleTiming;

public class when_summarizing_a_sale_sample : Specification
{
    [Theory]
    [InlineData(9, false)]
    [InlineData(10, true)]
    public void should_require_ten_sales_even_when_there_are_many_expiries(int saleCount, bool enoughSales)
    {
        var at = new DateTimeOffset(2026, 4, 1, 19, 0, 0, TimeSpan.Zero);
        var sale = new AuctionOutcomeHistory.Observation(CharacterId.New(), AuctionMailKind.Sale, null, null, at, false);
        var observations = Enumerable.Repeat(sale, saleCount)
            .Concat(Enumerable.Repeat(sale with { Kind = AuctionMailKind.Expired }, 20));

        var timing = SaleTimingBuckets.Bucketize(observations, TimeZoneInfo.Utc);

        timing.EnoughSales.ShouldEqual(enoughSales);
    }
}
