using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Reactors;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Workspaces.PlayersMet;

internal static class PlayersMetWorkspaces
{
    internal static async Task<WorkspaceContents?> Active(Guid workspace, IReadModels models, CancellationToken token) =>
        await Committed<WorkspaceContents>(workspace, models, token) is { IsDeleted: false, IsDemo: false } active ? active : null;

    // Fold committed events even if the normal projection has not caught up with consent or deletion.
    internal static async Task<T?> Committed<T>(Guid id, IReadModels models, CancellationToken token) where T : class
    {
        var session = ReadModelSessionId.New();
        try
        {
            var model = await models.GetInstanceById<T>(id, session);
            token.ThrowIfCancellationRequested();
            return model;
        }
        finally { await models.DehydrateSession(session, typeof(T), id); }
    }

    internal static async Task<bool> Record(IEventLog log, Guid workspace, object fact) =>
        (await log.AppendMany([new EventForEventSourceId(new WorkspaceId(workspace), fact)])).IsSuccess;

    internal static async Task<bool> Prune(PlayersMetStore store, IEventLog log, Guid workspace, DateTimeOffset now)
    {
        var removed = store.Prune(workspace, now);
        return removed == 0 || await Record(log, workspace, new PlayersMetExpired(now, removed));
    }

    internal static bool StorageFailure(Exception error) => error is IOException or UnauthorizedAccessException or SqliteException;
}

[Reactor("maintain-private-players-met")]
internal sealed class PlayersMetCleanup(PlayersMetStore store, IEventLog log, TimeProvider clock, RetiredSources retired) : IReactor
{
    public Task Imported(AccountExportImported imported) => store.Locked(async () =>
    {
        try
        {
            if (await retired.IsRetired(imported.WorkspaceId)) return true;
            if (await PlayersMetWorkspaces.Prune(store, log, imported.WorkspaceId.Value, clock.GetUtcNow())) return true;
        }
        catch (Exception error) when (PlayersMetWorkspaces.StorageFailure(error)) { }
        throw new IOException("Private group history cleanup failed.");
    }, CancellationToken.None);

    public Task Deleted(WorkspaceDeleted deleted, EventContext context) => store.Locked(() =>
    {
        try
        {
            if (Guid.TryParse(context.EventSourceId.Value, out var workspace) && workspace != Guid.Empty)
                store.DeleteWorkspace(workspace);
            return Task.FromResult(true);
        }
        catch (Exception error) when (PlayersMetWorkspaces.StorageFailure(error))
        {
            // Retry the workspace deletion without logging a private file path or SQLite details.
            throw new IOException("Private group history cleanup failed.");
        }
    }, CancellationToken.None);
}

internal sealed class PlayersMetRetention(PlayersMetStore store, IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<PlayersMetRetention> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var interval = new PeriodicTimer(TimeSpan.FromHours(1), clock);
        do
        {
            try
            {
                foreach (var workspace in store.Workspaces())
                {
                    try { await Maintain(workspace, stoppingToken); }
                    catch (Exception error) when (PlayersMetWorkspaces.StorageFailure(error)) { Warn(); }
                }
            }
            catch (Exception error) when (PlayersMetWorkspaces.StorageFailure(error)) { Warn(); }
        } while (await interval.WaitForNextTickAsync(stoppingToken));
    }

    Task Maintain(Guid workspace, CancellationToken token) => store.Locked(async () =>
    {
        await using var scope = scopes.CreateAsyncScope();
        var models = scope.ServiceProvider.GetRequiredService<IReadModels>();
        var log = scope.ServiceProvider.GetRequiredService<IEventLog>();
        WorkspaceContents? contents;
        try { contents = await PlayersMetWorkspaces.Committed<WorkspaceContents>(workspace, models, token); }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            // Startup may precede Chronicle readiness; never interpret a failed read as a missing workspace.
            Warn();
            return false;
        }
        if (contents is { IsDeleted: true } or { IsDemo: true }) store.DeleteWorkspace(workspace);
        else if (contents is not null && contents.PlayersMet is not { Enabled: true }) store.Forget(workspace, null);
        else if (!await PlayersMetWorkspaces.Prune(store, log, workspace, clock.GetUtcNow())) Warn();
        return true;
    }, token);

    void Warn() => ReviewedDiagnostic.Log(logger, LogLevel.Warning, "Private group history cleanup could not complete.");
}
