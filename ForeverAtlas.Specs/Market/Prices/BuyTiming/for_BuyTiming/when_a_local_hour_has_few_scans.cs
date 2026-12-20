using ForeverAtlas.Market.Analytics;
using Timing = ForeverAtlas.Market.Prices.BuyTiming.BuyTiming;

namespace ForeverAtlas.Specs.Market.Prices.BuyTiming.for_BuyTiming;

public class when_a_local_hour_has_few_scans : Specification
{
    [Theory]
    [InlineData(2, 2, null)]
    [InlineData(3, 1, null)]
    [InlineData(3, 2, 1)]
    public void should_require_three_priced_scans_in_two_different_weeks(int pricedScans, int weeks, int? expectedIndex)
    {
        var monday = new DateTimeOffset(2026, 4, 6, 10, 0, 0, TimeSpan.Zero);
        var points = Enumerable.Range(0, pricedScans).Select(scan => new AnalyticalPoint(monday.AddDays(7 * (scan % weeks)).AddMinutes(scan), 100, "scan"))
            .Append(new(monday.AddDays(14), null, "scan"));

        var grid = Timing.Grid(points, [], TimeZoneInfo.Utc);

        grid.Single(cell => cell.Day == 0 && cell.Hour == 10).PriceIndex.ShouldEqual((decimal?)expectedIndex);
    }
}
