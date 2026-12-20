using ForeverAtlas.Market;
using ForeverAtlas.Market.Analytics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;
using Timing = ForeverAtlas.Market.Prices.BuyTiming.BuyTiming;

namespace ForeverAtlas.Specs.Market.Prices.BuyTiming.for_BuyTiming;

public class when_the_store_is_unavailable : Specification
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task should_return_no_history_when_unconfigured_or_unreadable(bool configureInvalidFile)
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var values = new Dictionary<string, string?>();
            var cancellationToken = TestContext.Current.CancellationToken;
            if (configureInvalidFile)
            {
                var path = Path.Combine(directory.FullName, "market.db");
                await File.WriteAllTextAsync(path, "Not a SQLite database", cancellationToken);
                values.Add("ConnectionStrings:Market", $"Data Source={path};Pooling=False");
            }
            var analytics = new MarketAnalyticsStore(new ConfigurationBuilder().AddInMemoryCollection(values).Build());
            var market = MarketKey.For("eu", "pve", "alliance");

            var result = await Timing.BuyTimingForItem(market, 414, false, "UTC", analytics, new FakeTimeProvider(), cancellationToken);

            result.Cells.ShouldBeEmpty();
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
