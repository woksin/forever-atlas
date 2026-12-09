namespace ForeverAtlas.Workspaces.Workspace.Erasure.Erasing;

// Never delivered by Chronicle replay. Each pass rehydrates the journal, including after process restart.
internal sealed class ErasureWorker(IServiceScopeFactory scopes) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var journal = scope.ServiceProvider.GetRequiredService<ErasureJournal>();
                var job = scope.ServiceProvider.GetRequiredService<ErasureJob>();
                foreach (var workspace in await journal.Workspaces(stoppingToken))
                    await job.Resume(workspace, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch
            {
                // Chronicle may not have initialized yet or an append may have failed. The next pass resumes from durable state.
            }
        }
    }
}
