using Cratis.Arc.Commands;
using ForeverAtlas.Workspaces.PlayersMet.Disabling;
using ForeverAtlas.Workspaces.PlayersMet.Enabling;
using ForeverAtlas.Workspaces.PlayersMet.Forgetting;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Workspaces.PlayersMet;

// Share the import/cleanup lock. It is taken before Arc reads the injected workspace, and Arc owns the command
// append, so release only after completion or failure.
internal sealed class PlayersMetCommandScope : IAsyncCommandExecutionScope, ICommandInvocationExecutionScope, ICommandOperationExecutionScope
{
    const string LeaseKey = "ForeverAtlas.PlayersMet.StoreLease";

    public void Begin(CommandContext context)
    {
        if (context.Command is EnablePlayersMet or DisablePlayersMet or ForgetPlayersMet)
            context.Values[LeaseKey] = new StoreLease();
    }

    public async Task BeginAsync(CommandContext context)
    {
        if (context.Values.TryGetValue(LeaseKey, out var value) && value is StoreLease lease && context.ServiceProvider is { } services)
            lease.Lock = await services.GetRequiredService<PlayersMetStore>().Lock(context.CancellationToken);
    }

    public Task Complete(CommandContext context, CommandResult result) => Task.CompletedTask;

    public bool IsCommitParticipant => false;

    public CommandCommitDisposition GetCommitDisposition(CommandContext context) => CommandCommitDisposition.NoCommit;

    public void End(CommandContext context)
    {
        if (context.Values.Remove(LeaseKey, out var value) && value is StoreLease lease) lease.Lock?.Dispose();
    }

    // A refusal travels in the task, as it always has, so Arc hands it to the failure mapper unwrapped.
    internal static Task<IEnumerable<object>> Change(
        CommandContext context, WorkspaceContents? workspace, bool requireEnabled, Func<WorkspaceContents, object?> change)
    {
        try { return Task.FromResult(Decide(context, workspace, requireEnabled, change)); }
        catch (Exception error) { return Task.FromException<IEnumerable<object>>(error); }
    }

    static IEnumerable<object> Decide(
        CommandContext context, WorkspaceContents? workspace, bool requireEnabled, Func<WorkspaceContents, object?> change)
    {
        if (!context.Values.TryGetValue(LeaseKey, out var value) || value is not StoreLease { Lock: not null })
            throw new InvalidOperationException("The private group history command scope is unavailable.");

        try
        {
            if (workspace is not { IsDeleted: false, IsDemo: false } ||
                (requireEnabled && workspace.PlayersMet is not { Enabled: true }))
                throw new PlayersMetRequestFailure(PlayersMetRequestFailure.InactiveWorkspace);

            return change(workspace) is { } fact ? [fact] : [];
        }
        catch (Exception error) when (PlayersMetWorkspaces.StorageFailure(error))
        {
            // Do not expose the filesystem path or SQLite details through Arc.
            throw new PlayersMetRequestFailure(PlayersMetRequestFailure.StorageUnavailable);
        }
    }

    sealed class StoreLease
    {
        public IDisposable? Lock { get; set; }
    }
}
