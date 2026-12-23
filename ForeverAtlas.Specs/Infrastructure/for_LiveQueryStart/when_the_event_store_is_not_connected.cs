using Cratis.Chronicle;
using Cratis.Chronicle.Connections;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace ForeverAtlas.Specs.Infrastructure.for_LiveQueryStart;

[PerFactSpecificationLifecycle]
public class when_the_event_store_is_not_connected : Specification
{
    readonly FakeTimeProvider _clock = new();
    readonly IChronicleClient _chronicle = Substitute.For<IChronicleClient>();
    bool _connected;
    bool _opened;

    void Establish()
    {
        var store = Substitute.For<IEventStore>();
        store.Connection.Lifecycle.IsConnected.Returns(true);
        _chronicle.GetEventStore(Arg.Any<EventStoreName>(), Arg.Any<EventStoreNamespaceName?>())
            .Returns(_ => _connected ? Task.FromResult(store) : Task.FromException<IEventStore>(new ConnectionTimedOut()));
    }

    [Fact]
    public async Task should_open_the_live_query_stream_once_it_connects()
    {
        var request = Request("/.cratis/queries/sse");
        _clock.Advance(LiveQueryStart.BetweenAttempts);
        var openedEarly = _opened;

        _connected = true;
        await AdvanceUntilDone(request, LiveQueryStart.BetweenAttempts);

        (openedEarly, _opened).ShouldEqual((false, true));
    }

    [Fact]
    public async Task should_open_the_live_query_stream_when_the_wait_is_over()
    {
        await AdvanceUntilDone(Request("/.cratis/queries/sse"), LiveQueryStart.MaximumWait);

        _opened.ShouldBeTrue();
    }

    [Fact]
    public async Task should_not_hold_other_requests()
    {
        await Request("/.cratis/me");

        _opened.ShouldBeTrue();
    }

    Task Request(string path)
    {
        var http = new DefaultHttpContext();
        http.Request.Method = HttpMethods.Get;
        http.Request.Path = path;
        var options = Options.Create(new ChronicleAspNetCoreOptions { EventStore = "ForeverAtlas" });
        return new LiveQueryStart(
            _ =>
            {
                _opened = true;
                return Task.CompletedTask;
            },
            _chronicle, options, Substitute.For<IHostApplicationLifetime>(), _clock).InvokeAsync(http);
    }

    // Continuations run on the thread pool, so the next delay may be registered after an advance.
    async Task AdvanceUntilDone(Task request, TimeSpan step)
    {
        for (var attempt = 0; attempt < 200 && !request.IsCompleted; attempt++)
        {
            _clock.Advance(step);
            await Task.Delay(5, TestContext.Current.CancellationToken);
        }

        await request.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);
    }
}
