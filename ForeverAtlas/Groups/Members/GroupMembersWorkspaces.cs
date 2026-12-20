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

    // The ids are retired and the fact committed first; the reactor deletes the rows. Retired ids cannot be added again,
    // so a repeated append or a redelivery for the same ids is harmless.
    internal static async Task<bool> Prune(
        GroupMembersStore store, IEventLog log, IEnumerable<IGroupMemberReferences> references, Guid workspace, DateTimeOffset now, CancellationToken token)
    {
        var inUse = new HashSet<Guid>();
        foreach (var source in references) inUse.UnionWith(await source.InUse(workspace, token));
        var expired = store.Expired(workspace, now, inUse);
        if (expired.Length > 0) store.Retire(workspace, expired, now);
        return expired.Length == 0 ||
            (await log.AppendMany([new EventForEventSourceId(new WorkspaceId(workspace), new GroupMembersPruned(now, expired))])).IsSuccess;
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

    public Task Forgotten(GroupMemberForgotten forgotten, EventContext context) => Remove(context, [forgotten.MemberId]);

    public Task Pruned(GroupMembersPruned pruned, EventContext context) => Remove(context, pruned.MemberIds);

    Task Remove(EventContext context, IEnumerable<GroupMemberId> ids) => store.Locked(() =>
    {
        try
        {
            if (Guid.TryParse(context.EventSourceId.Value, out var workspace) && workspace != Guid.Empty)
                store.Forget(workspace, ids);
            return Task.FromResult(true);
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            // Chronicle redelivers the fact; do not log a private file path or SQLite details.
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
                    // A storage or transient Chronicle failure skips this workspace until the next tick; it must not stop the host.
                    try { await Maintain(workspace, stoppingToken); }
                    catch (Exception) when (!stoppingToken.IsCancellationRequested) { Warn(); }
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
        if (contents is { IsDeleted: true } or { IsDemo: true })
        {
            store.DeleteWorkspace(workspace);
            return true;
        }

        store.ReconcileRetired(workspace, clock.GetUtcNow());
        if (contents is not null && !await GroupMembersWorkspaces.Prune(
            store, log, scope.ServiceProvider.GetServices<IGroupMemberReferences>(), workspace, clock.GetUtcNow(), token)) Warn();
        return true;
    }, token);

    void Warn() => ReviewedDiagnostic.Log(logger, LogLevel.Warning, "Private group member cleanup could not complete.");
}
