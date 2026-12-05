using Cratis.Chronicle;
using ForeverAtlas.Settings.Storage.Retention;

namespace ForeverAtlas.Market.Analytics;

/// <summary>Applies the installation's price-history policy independently of request handling.</summary>
internal sealed class MarketRetentionService(
    MarketAnalyticsStore store, IChronicleClient chronicle, IConfiguration configuration, IHostApplicationLifetime lifetime, TimeProvider clock,
    ILogger<MarketRetentionService> logger) : BackgroundService
{
    const int MaximumBatchesPerSource = 256;
    static readonly TimeSpan _cadence = TimeSpan.FromDays(1);
    static readonly TimeSpan _betweenBatches = TimeSpan.FromMilliseconds(25);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
        try
        {
            await started.Task.WaitAsync(stoppingToken);
            using var timer = new PeriodicTimer(_cadence, clock);
            do
            {
                try
                {
                    await Retain(stoppingToken);
                }
                catch (Exception error) when (!stoppingToken.IsCancellationRequested)
                {
                    logger.LogWarning(error, "Scheduled market price history retention did not complete.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal host shutdown.
        }
    }

    async Task Retain(CancellationToken cancellationToken)
    {
        var sources = await store.RetentionSources(cancellationToken);
        if (sources.Length == 0 || configuration["Cratis:Chronicle:EventStore"] is not { Length: > 0 } storeName) return;

        var eventStore = await chronicle.GetEventStore(storeName, EventStoreNamespaceName.Default).WaitAsync(cancellationToken);
        var saved = await eventStore.ReadModels.GetInstanceById<MarketRetention>(MarketRetentionId.Installation.Value).WaitAsync(cancellationToken);
        var now = clock.GetUtcNow();
        foreach (var source in sources)
        {
            var plan = MarketRetention.RuleFor(saved, source).PlanAt(now);
            for (var batch = 0; batch < MaximumBatchesPerSource; batch++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!await store.RetainBatch(plan, cancellationToken)) break;
                await Task.Delay(_betweenBatches, clock, cancellationToken);
            }
        }
    }
}
