using System.Net;
using System.Text;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.AuctionHouseTk;
using ForeverAtlas.Market.Sources.Refreshing;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Specs.Market.Providers.AuctionHouseTk;

public class when_refreshing_from_an_untrusted_provider : Specification
{
    const string ValidScreener = """{"f":["id","min"],"rows":[[414,100]],"ts":"2026-12-04T11:00:00Z"}""";
    static readonly DateTimeOffset _retrievedAt = new(2026, 12, 4, 12, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task should_refuse_an_oversize_body_even_without_content_length(bool declareLength)
    {
        using var body = new PaddedJson(ValidScreener);
        using var content = new StreamContent(body);
        content.Headers.ContentType = new("application/json");
        if (declareLength) content.Headers.ContentLength = body.TotalBytes;
        await ShouldRefuse(content);
        Assert.True(body.BytesRead < body.TotalBytes);
    }

    [Fact]
    public async Task should_refuse_json_with_the_wrong_content_type() => await ShouldRefuse(Json(ValidScreener, "text/html"));

    [Fact]
    public async Task should_refuse_json_beyond_the_depth_limit()
    {
        var ahead = new string('[', 32) + "0" + new string(']', 32);
        await ShouldRefuse(Json(ValidScreener.Insert(1, $"\"extra\":{ahead},")));
    }

    [Theory]
    [InlineData("""{"f":["id","min"],"ts":"2026-12-04T11:00:00Z"}""")]
    [InlineData("""{"f":["id","min","MIN"],"rows":[[414,100,110]],"ts":"2026-12-04T11:00:00Z"}""")]
    [InlineData("""{"f":["id","min"],"rows":[[414,100],[415,"100"]],"ts":"2026-12-04T11:00:00Z"}""")]
    [InlineData("""{"f":["id","min","med"],"rows":[[414,100,1e100]],"ts":"2026-12-04T11:00:00Z"}""")]
    [InlineData("""{"f":["id","min","qty"],"rows":[[414,100,10.5]],"ts":"2026-12-04T11:00:00Z"}""")]
    [InlineData("""{"f":["id","min"],"rows":[[414]],"ts":"2026-12-04T11:00:00Z"}""")]
    [InlineData("""{"f":["id","min"],"rows":[[414,100],[414,110]],"ts":"2026-12-04T11:00:00Z"}""")]
    public async Task should_not_emit_partial_facts_from_an_invalid_screener(string response) => await ShouldRefuse(Json(response));

    [Theory]
    [InlineData("253402300800")]
    [InlineData("9223372036854775807")]
    [InlineData("\"2026-12-04T12:10:01Z\"")]
    [InlineData("\"2026-12-02T11:59:59Z\"")]
    [InlineData("\"2026-12-04T11:00:00\"")]
    public async Task should_not_emit_facts_for_an_unusable_timestamp(string value) =>
        await ShouldRefuse(Json(ValidScreener.Replace("\"2026-12-04T11:00:00Z\"", value, StringComparison.Ordinal)));

    [Theory]
    [InlineData("2026-12-04T12:00:01Z")]
    [InlineData("2026-12-04T12:10:00Z")]
    public async Task should_clamp_an_observation_within_provider_clock_skew_to_retrieval_time(string timestamp)
    {
        var (_, events) = await Refresh(Json(ValidScreener.Replace("2026-12-04T11:00:00Z", timestamp, StringComparison.Ordinal)));
        events.OfType<MarketSnapshotsObserved>().Single().Snapshots.Single().ObservedAt.ShouldEqual(_retrievedAt);
    }

    [Fact]
    public async Task should_round_fractional_asks_to_whole_copper()
    {
        var (_, events) = await Refresh(Json("""{"f":["id","min","med"],"rows":[[414,999.75,1250.5]],"ts":"2026-12-04T11:00:00Z"}"""));
        var snapshot = events.OfType<MarketSnapshotsObserved>().Single().Snapshots.Single();
        (snapshot.MinAskCopper, snapshot.MedianAskCopper).ShouldEqual(((long?)1000, (long?)1250));
    }

    [Fact]
    public async Task should_surface_a_failure_if_every_row_is_implausible() =>
        await ShouldRefuse(Json(ValidScreener.Replace("[414,100]", "[414,-1]", StringComparison.Ordinal)));

    [Theory]
    [InlineData("[415,-1,200,10]")]
    [InlineData("[415,100000000001,null,10]")]
    [InlineData("[415,100000000000.1,null,10]")]
    [InlineData("[415,201,200,10]")]
    [InlineData("[415,100.4,100.3,10]")]
    [InlineData("[415,100,200,-1]")]
    [InlineData("[415,100,200,10000001]")]
    public async Task should_count_the_rejected_row_and_record_provenance_only_for_the_plausible_observation(string rejected)
    {
        var body = """{"f":["id","min","med","qty"],"rows":[[414,100,200,null],""" + rejected +
            """],"ts":"2026-12-04T11:00:00Z"}""";
        var (outcome, events) = await Refresh(Json(body));

        outcome.Succeeded.ShouldBeTrue();
        outcome.RejectedRows.ShouldEqual(1);
        var observation = events.OfType<MarketSnapshotsObserved>().Single();
        observation.ItemId.ShouldEqual(414);
        observation.ProviderId.Value.ShouldEqual(AuctionHouseTkProvider.Id);
        observation.ProviderMarketKey.ShouldEqual("test");
        observation.SchemaVersion.ShouldEqual(AuctionHouseTkProvider.SchemaVersion);
        observation.RetrievedAt.ShouldEqual(_retrievedAt);
        observation.Snapshots.Single().Quantity.ShouldBeNull();
        events.OfType<MarketBatchIngested>().Single().RejectedRows.ShouldEqual(1);
    }

    [Theory]
    [InlineData("""{"markets":{}}""")]
    [InlineData("""[{"key":"test","grp":"PvE","region":{},"house":"Alliance"}]""")]
    public async Task should_refuse_invalid_market_discovery(string discovery)
    {
        var (outcome, events) = await Refresh(Json(ValidScreener), discovery);
        outcome.Succeeded.ShouldBeFalse();
        Assert.IsType<MarketRefreshFailed>(Assert.Single(events)).FailureClass.ShouldEqual(FailureClasses.SchemaChanged);
    }

    static async Task ShouldRefuse(HttpContent response)
    {
        var (outcome, events) = await Refresh(response);
        outcome.Succeeded.ShouldBeFalse();
        Assert.IsType<MarketRefreshFailed>(Assert.Single(events)).FailureClass.ShouldEqual(FailureClasses.SchemaChanged);
    }

    static async Task<(MarketRefreshOutcome Outcome, object[] Events)> Refresh(HttpContent content,
        string discovery = """[{"key":"test","grp":"PvE","region":"EU","house":"Alliance"}]""")
    {
        using (content)
        using (var http = new HttpClient(new ProviderResponse(discovery, content)))
        {
            var clock = Substitute.For<TimeProvider>();
            clock.GetUtcNow().Returns(_retrievedAt);
            var provider = new AuctionHouseTkProvider(http, Options.Create(new AuctionHouseTkOptions
            {
                Enabled = true,
                TermsReviewedOn = new DateOnly(2026, 1, 1),
                Markets = ["test"]
            }), clock);
            var (outcome, events) = await new RefreshMarketData(provider.Descriptor.Id).Handle(new MarketProviderRegistry([provider]), clock);
            return (outcome, events.Select(entry => entry.Event).ToArray());
        }
    }

    static StringContent Json(string body, string mediaType = "application/json") => new(body, Encoding.UTF8, mediaType);

    sealed class ProviderResponse(string discovery, HttpContent screener) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = request.RequestUri?.AbsolutePath == "/api/markets" ? Json(discovery) : screener
            });
    }

    // Valid JSON with trailing whitespace, generated as it is read so the test also exercises an unknown-length stream.
    sealed class PaddedJson(string json) : Stream
    {
        readonly byte[] _json = Encoding.UTF8.GetBytes(json);
        int _position;

        internal int TotalBytes => 9 * 1024 * 1024;
        internal int BytesRead => _position;
        public override bool CanRead => true;
        public override bool CanWrite => false;
        public override bool CanSeek => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override int Read(byte[] buffer, int offset, int count)
        {
            var bytes = Math.Min(count, TotalBytes - _position);
            var written = buffer.AsSpan(offset, bytes);
            written.Fill((byte)' ');
            if (_position < _json.Length) _json.AsSpan(_position, Math.Min(bytes, _json.Length - _position)).CopyTo(written);
            _position += bytes;
            return bytes;
        }
    }
}
