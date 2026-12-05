using System.Globalization;
using System.Net;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.AuctionHouseTk;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Specs.Market.Providers.AuctionHouseTk;

public class when_fetching_snapshots_with_an_out_of_range_timestamp : Specification
{
    [Theory]
    [InlineData(253402300800L)]
    [InlineData(long.MaxValue)]
    public async Task should_report_a_schema_failure(long seconds)
    {
        using var http = new HttpClient(new ProviderResponse(seconds));
        var provider = new AuctionHouseTkProvider(http, Options.Create(new AuctionHouseTkOptions
        {
            Enabled = true,
            TermsReviewedOn = new DateOnly(2026, 1, 1)
        }));
        var market = new DiscoveredMarket("test", new("EU", "PvE", "Alliance"), "Test market");

        var result = await provider.FetchSnapshots(market, DateTimeOffset.UnixEpoch, CancellationToken.None);

        result.FailureClass.ShouldEqual(FailureClasses.SchemaChanged);
    }

    sealed class ProviderResponse(long seconds) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"f\":[\"id\",\"min\"],\"rows\":[[1,100]],\"ts\":" + seconds.ToString(CultureInfo.InvariantCulture) + "}")
            });
    }
}
