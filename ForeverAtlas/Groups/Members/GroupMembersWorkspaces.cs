using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.Events;
using Cratis.Chronicle.ReadModels;
using Cratis.Chronicle.Reactors;
using ForeverAtlas.Diagnostics.Logging;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Deletion;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Groups.Members;

internal static class GroupMembersWorkspaces
{
    internal static async Task<WorkspaceContents?> Active(Guid workspace, IReadModels models, CancellationToken token) =>
        await Committed(workspace, models, token) is { IsDeleted: false, IsDemo: false } active ? active : null;

    // Fold committed events even if the normal projection has not caught up with deletion.
    internal static async Task<WorkspaceContents?> Committed(Guid id, IReadModels models, CancellationToken token)
    {
        // No session: the 19.208 kernel refuses to dehydrate reducer sessions.
        var model = await models.GetInstanceById<WorkspaceContents>(id);
        token.ThrowIfCancellationRequested();
        return model;
    }

    internal static async Task<bool> Prune(
        GroupMembersStore store, IEventLog log, IEnumerable<IGroupMemberReferences> references, Guid workspace, DateTimeOffset now, CancellationToken token)
    {
        var inUse = new HashSet<Guid>();
        foreach (var source in references) inUse.UnionWith(await source.InUse(workspace, token));
        store.Prune(workspace, now, inUse);
        return await Deliver(store, log, workspace);
    }

    // The deletion and its fact are committed together, so an append that failed earlier is retried here and then removed.
    internal static async Task<bool> Deliver(GroupMembersStore store, IEventLog log, Guid workspace)
    {
        foreach (var pending in store.Pending(workspace))
        {
            object fact = pending.MemberId is { } member
                ? new GroupMemberForgotten(member, pending.At)
                : new GroupMembersPruned(pending.At, pending.RemovedCount);
            bool appended;
            try { appended = (await log.AppendMany([new EventForEventSourceId(new WorkspaceId(workspace), fact)])).IsSuccess; }
            catch (Exception) { return false; }
            if (!appended) return false;
            store.Delivered(workspace, pending.Id);
        }

        return true;
    }

    internal static bool StorageFailure(Exception error) => error is IOException or UnauthorizedAccessException or SqliteException;
}

[Reactor("maintain-private-group-members")]
internal sealed class GroupMembersCleanup(GroupMembersStore store) : IReactor
{
    public Task Deleted(WorkspaceDeleted deleted, EventContext context) => store.Locked(() =>
    {
        try
        {
            if (Guid.TryParse(context.EventSourceId.Value, out var workspace) && workspace != Guid.Empty)
                store.DeleteWorkspace(workspace);
            return Task.FromResult(true);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            // Retry the workspace deletion without logging a private file path or SQLite details.
            throw new IOException("Private group member cleanup failed.");
        }
    }, CancellationToken.None);
}

internal sealed class GroupMembersRetention(GroupMembersStore store, IServiceScopeFactory scopes, TimeProvider clock,
    ILogger<GroupMembersRetention> logger) : BackgroundService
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
                    catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error)) { Warn(); }
                }
            }
            catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error)) { Warn(); }
        } while (await interval.WaitForNextTickAsync(stoppingToken));
    }

    Task Maintain(Guid workspace, CancellationToken token) => store.Locked(async () =>
    {
        await using var scope = scopes.CreateAsyncScope();
        var models = scope.ServiceProvider.GetRequiredService<IReadModels>();
        var log = scope.ServiceProvider.GetRequiredService<IEventLog>();
        WorkspaceContents? contents;
        try { contents = await GroupMembersWorkspaces.Committed(workspace, models, token); }
        catch (Exception) when (!token.IsCancellationRequested)
        {
            // Startup may precede Chronicle readiness; never interpret a failed read as a missing workspace.
            Warn();
            return false;
        }
        if (contents is { IsDeleted: true } or { IsDemo: true }) store.DeleteWorkspace(workspace);
        else if (contents is not null && !await GroupMembersWorkspaces.Deliver(store, log, workspace)) Warn();
        else if (contents is not null && !await GroupMembersWorkspaces.Prune(
            store, log, scope.ServiceProvider.GetServices<IGroupMemberReferences>(), workspace, clock.GetUtcNow(), token)) Warn();
        return true;
    }, token);

    void Warn() => ReviewedDiagnostic.Log(logger, LogLevel.Warning, "Private group member cleanup could not complete.");
}
