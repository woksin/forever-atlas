using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Prices.BuyTiming;
using Timing = ForeverAtlas.Market.Prices.BuyTiming.BuyTiming;

namespace ForeverAtlas.Specs.Market.Prices.BuyTiming.for_BuyTiming;

public class when_comparing_asks_with_the_items_median : Specification
{
    BuyTimingCell[] _grid = [];

    void Because()
    {
        var sunday = new DateTimeOffset(2026, 4, 12, 22, 0, 0, TimeSpan.Zero);
        var lastSunday = sunday.AddDays(-7);
        _grid = Timing.Grid([
            new(sunday, 50, "scan"),
            new(lastSunday.AddHours(1), 100, "scan"), new(sunday.AddHours(1), 100, "scan"), new(sunday.AddHours(1).AddMinutes(15), 100, "scan"),
            new(lastSunday.AddHours(2), 200, "scan"), new(sunday.AddHours(2), 200, "scan"), new(sunday.AddHours(2).AddMinutes(15), 200, "scan"),
        ], [
            new(lastSunday, TimeSpan.FromHours(1), 2, 2, 50, 50, 50, lastSunday, lastSunday.AddMinutes(15), "scan"),
            new(lastSunday.AddDays(-1), TimeSpan.FromDays(1), 100, 100, 5000, 5000, 5000, lastSunday.AddDays(-1), lastSunday.AddDays(-1), "scan"),
        ], TimeZoneInfo.FindSystemTimeZoneById("Europe/Oslo"));
    }

    [Fact]
    public void should_index_raw_and_hourly_asks_against_the_median_in_local_time() =>
        _grid.Where(cell => cell.PriceIndex.HasValue).ShouldEqual([new(0, 0, 0.5m), new(0, 1, 1m), new(0, 2, 2m)]);
}
