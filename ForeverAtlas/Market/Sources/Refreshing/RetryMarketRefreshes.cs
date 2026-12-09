using Cratis.Chronicle;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.AuctionHouseTk;
using ForeverAtlas.Market.Sources.Health;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Market.Sources.Refreshing;

internal sealed class RetryMarketRefreshes(IServiceScopeFactory scopes, IChronicleClient chronicle, IHostApplicationLifetime lifetime, TimeProvider clock,
    ILogger<RetryMarketRefreshes> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = lifetime.ApplicationStarted.Register(() => started.TrySetResult());
        try
        {
            await started.Task.WaitAsync(stoppingToken);
            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
            do
            {
                try { await Retry(stoppingToken); }
                catch (Exception) when (!stoppingToken.IsCancellationRequested)
                {
                    ReviewedDiagnostic.Log(logger, LogLevel.Warning, "A scheduled market refresh could not complete.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { }
    }

    async Task Retry(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var registry = services.GetRequiredService<MarketProviderRegistry>();
        if (registry.Find(AuctionHouseTkProvider.Id)?.Descriptor is not { Policy.Enabled: true } source) return;
        var options = services.GetRequiredService<IOptions<ChronicleAspNetCoreOptions>>().Value;
        var store = await chronicle.GetEventStore(options.EventStore, EventStoreNamespaceName.Default).WaitAsync(token);
        var models = store.ReadModels;
        var health = await models.Current<SourceHealth>(row => row.ProviderId == source.Id).WaitAsync(token);
        if (RefreshRetry.For(source, [.. health]) is not { NextRetryAt: { } due } retry || due > clock.GetUtcNow()) return;

        var (_, facts) = await new RefreshMarketData(retry.Provider).Refresh(registry, clock, retry.Pending, models, token);
        var batch = facts.ToArray();
        if (batch.Length == 0) return;
        token.ThrowIfCancellationRequested();
        if (!(await store.EventLog.AppendMany(batch)).IsSuccess)
            ReviewedDiagnostic.Log(logger, LogLevel.Warning, "Scheduled market refresh observations were not stored.");
    }
}
