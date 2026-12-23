using Cratis.Chronicle;
using Microsoft.Extensions.Options;

namespace ForeverAtlas;

/// <summary>
/// Holds a new live-query stream until the event store answers. The HTTP listener starts before Chronicle does, and
/// the browser never retries a live query that failed because the store was not connected yet.
/// </summary>
internal sealed class LiveQueryStart(
    RequestDelegate next, IChronicleClient chronicle, IOptions<ChronicleAspNetCoreOptions> options, IHostApplicationLifetime lifetime, TimeProvider clock)
{
    /// <summary>After this the stream opens anyway, so the page reports the failure instead of loading forever.</summary>
    internal static readonly TimeSpan MaximumWait = TimeSpan.FromSeconds(60);
    internal static readonly TimeSpan BetweenAttempts = TimeSpan.FromMilliseconds(500);

    public async Task InvokeAsync(HttpContext http)
    {
        // Only the stream: the browser sends its subscriptions after the stream has opened.
        if (HttpMethods.IsGet(http.Request.Method) && http.Request.Path.Equals("/.cratis/queries/sse", StringComparison.OrdinalIgnoreCase))
        {
            using var stopping = CancellationTokenSource.CreateLinkedTokenSource(http.RequestAborted, lifetime.ApplicationStopping);
            try
            {
                await WaitForEventStore(stopping.Token);
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested)
            {
                return;
            }
        }

        await next(http);
    }

    async Task WaitForEventStore(CancellationToken cancellationToken)
    {
        using var budget = new CancellationTokenSource(MaximumWait, clock);
        using var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, budget.Token);
        try
        {
            while (!await IsConnected(waiting.Token)) await Task.Delay(BetweenAttempts, clock, waiting.Token);
        }
        catch (OperationCanceledException) when (budget.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            // The budget is spent.
        }
    }

    async Task<bool> IsConnected(CancellationToken cancellationToken)
    {
        try
        {
            var store = await chronicle.GetEventStore(options.Value.EventStore).WaitAsync(cancellationToken);
            return store.Connection.Lifecycle.IsConnected;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Chronicle logs its own connection failures; the next attempt decides.
            return false;
        }
    }
}
