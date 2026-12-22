using System.Net;
using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Settings.Storage.Overview;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace ForeverAtlas.Specs.Settings.Storage.Overview.for_StorageOverview;

public sealed class when_chronicle_files_are_not_on_this_machine : IDisposable
{
    readonly string _folder = Directory.CreateTempSubdirectory("atlas-storage-").FullName;

    [Fact]
    public async Task should_not_report_earlier_chronicle_files_or_event_counts()
    {
        var chronicle = Path.Combine(_folder, "chronicle.db");
        await File.WriteAllTextAsync(chronicle, "stale", TestContext.Current.CancellationToken);
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Storage:ChronicleFilesLocal"] = "false",
            ["Storage:ChronicleDatabasePath"] = chronicle,
            ["Cratis:Chronicle:EventStore"] = "ForeverAtlas",
            ["ConnectionStrings:Market"] = $"Data Source={Path.Combine(_folder, "market.db")}"
        }).Build();
        var http = new DefaultHttpContext();
        http.Request.Method = HttpMethods.Get;
        http.Request.Scheme = "http";
        http.Request.Host = new HostString("localhost");
        http.Connection.LocalIpAddress = IPAddress.Loopback;
        http.Connection.RemoteIpAddress = IPAddress.Loopback;
        var requests = Substitute.For<IHttpContextAccessor>();
        requests.HttpContext.Returns(http);

        var overview = await StorageOverview.LocalStorageOverview(
            configuration, requests, new MarketAnalyticsStore(configuration), TestContext.Current.CancellationToken);

        Assert.Equal("market.db", Assert.Single(overview!.Stores).Name);
        Assert.False(overview.EventCountsAvailable);
        Assert.Empty(overview.EventCounts);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);
}
