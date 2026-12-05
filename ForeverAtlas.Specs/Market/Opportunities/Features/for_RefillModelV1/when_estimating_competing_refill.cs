using ForeverAtlas.Market;
using ForeverAtlas.Market.Opportunities;
using ForeverAtlas.Market.Opportunities.Features;
using ForeverAtlas.Market.Providers.Fixture;

namespace ForeverAtlas.Specs.Market.Opportunities.Features.for_RefillModelV1;

public class when_estimating_competing_refill : Specification
{
    static readonly MarketKey _market = FixtureMarketProvider.HordeMarketKey;
    static readonly MarketItemId _item = MarketItemId.For(_market, 8);
    static readonly DateTimeOffset _start = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(false, false, 2, 5)]
    [InlineData(true, false, 2, 0)]
    [InlineData(false, true, 2, 0)]
    [InlineData(false, false, 7, null)]
    public void should_measure_competing_additions_but_exclude_repricing_own_supply_and_gaps(bool repriced, bool own, int hours, int? unitsPerHour)
    {
        var previous = Book(0, new("existing", _item, 10, 200_000, false));
        var current = Book(hours, new(repriced ? "existing" : "new", _item, 10, 100_000, own));

        var result = RefillModelV1.Estimate([previous, current], 11_000, new());

        result.ShouldEqual((decimal?)unitsPerHour);
    }

    static FeatureBook Book(int hour, AuctionLot lot)
    {
        var at = _start.AddHours(hour);
        return new(new RawOrderBook(_market, _item, new(FixtureMarketProvider.Id, $"scan-{hour}", "fixture-v1", at, at, at.AddHours(2)),
            BookCoverage.Complete, LotExecutionMode.WholeLotOnly, true, null, [lot]).Normalize());
    }
}
