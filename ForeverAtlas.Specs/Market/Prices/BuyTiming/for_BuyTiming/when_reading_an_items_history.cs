using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Prices.BuyTiming;
using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Market.Providers.Fixture;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;
using Timing = ForeverAtlas.Market.Prices.BuyTiming.BuyTiming;

namespace ForeverAtlas.Specs.Market.Prices.BuyTiming.for_BuyTiming;

public class when_reading_an_items_history : Specification
{
    [Theory]
    [InlineData(false, 10)]
    [InlineData(true, 11)]
    public async Task should_read_only_the_requested_item_window_and_fixture_scope(bool isFixture, int expectedHour)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "market.db");
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Market"] = $"Data Source={path};Pooling=False",
            }).Build();
            var analytics = new MarketAnalyticsStore(config);
            var monday = new DateTimeOffset(2026, 4, 6, 0, 0, 0, TimeSpan.Zero);
            var now = monday.AddDays(10);
            var market = MarketKey.For("eu", "pve", "alliance");
            var cancellationToken = TestContext.Current.CancellationToken;
            await analytics.Record(Scans(market, 414, false, monday.AddHours(10)), 1, cancellationToken);
            await analytics.Record(Scans(market, 414, true, monday.AddHours(11)), 2, cancellationToken);
            await analytics.Record(Scans(market, 415, isFixture, monday.AddHours(12)), 1, cancellationToken);
            await analytics.Record(Scans(market, 414, isFixture, monday.AddDays(-56).AddHours(13)), 3, cancellationToken);

            var result = await Timing.BuyTimingForItem(market, 414, isFixture, "UTC", analytics, new FakeTimeProvider(now), cancellationToken);

            result.Cells.Where(cell => cell.PriceIndex.HasValue).ShouldEqual([new BuyTimingCell(0, expectedHour, 1m)]);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    static MarketSnapshotsObserved Scans(MarketKey market, int itemId, bool fixture, DateTimeOffset at) =>
        new(market, itemId, "Item", ItemCategories.Other, fixture ? FixtureMarketProvider.Id : AuctionatorScanProvider.Id,
            "test", "1", FactTypes.Observed, at.AddMinutes(15), fixture,
            [new(at, 100, null, null, null, null), new(at.AddMinutes(15), 100, null, null, null, null),
             new(at.AddDays(-7), 100, null, null, null, null)]);
}
