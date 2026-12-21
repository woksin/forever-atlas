using Cratis.Arc.Commands;
using ForeverAtlas.Groups.Members.Adding;
using ForeverAtlas.Groups.Members.Forgetting;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Members;

// Share the cleanup lock. It is taken before Arc reads the injected workspace, so a workspace deletion cannot run
// between the active check and the write. Arc owns the command append, so release only after completion or failure.
internal sealed class GroupMembersCommandScope : IAsyncCommandExecutionScope, ICommandInvocationExecutionScope, ICommandOperationExecutionScope
{
    const string LeaseKey = "ForeverAtlas.GroupMembers.StoreLease";

    public void Begin(CommandContext context)
    {
        if (context.Command is AddGroupMember or ForgetGroupMember) context.Values[LeaseKey] = new StoreLease();
    }

    public async Task BeginAsync(CommandContext context)
    {
        if (context.Values.TryGetValue(LeaseKey, out var value) && value is StoreLease lease && context.ServiceProvider is { } services)
            lease.Lock = await services.GetRequiredService<GroupMembersStore>().Lock(context.CancellationToken);
    }

    public Task Complete(CommandContext context, CommandResult result) => Task.CompletedTask;

    public bool IsCommitParticipant => false;

    public CommandCommitDisposition GetCommitDisposition(CommandContext context) => CommandCommitDisposition.NoCommit;

    public void End(CommandContext context)
    {
        if (context.Values.Remove(LeaseKey, out var value) && value is StoreLease lease) lease.Lock?.Dispose();
    }

    // A refusal travels in the task, as it always has, so Arc hands it to the failure mapper unwrapped.
    internal static Task<IEnumerable<object>> Change(CommandContext context, WorkspaceContents? workspace, Func<object?> change)
    {
        try { return Task.FromResult(Decide(context, workspace, change)); }
        catch (Exception error) { return Task.FromException<IEnumerable<object>>(error); }
    }

    static IEnumerable<object> Decide(CommandContext context, WorkspaceContents? workspace, Func<object?> change)
    {
        if (!context.Values.TryGetValue(LeaseKey, out var value) || value is not StoreLease { Lock: not null })
            throw new InvalidOperationException("The private group member command scope is unavailable.");

        try
        {
            if (workspace is not { IsDeleted: false, IsDemo: false })
                throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
            var fact = change();
            return fact is null ? [] : [fact];
        }
        catch (Exception error) when (GroupMembersWorkspaces.StorageFailure(error))
        {
            // Do not expose the filesystem path or SQLite details through Arc.
            throw new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable);
        }
    }

    sealed class StoreLease
    {
        public IDisposable? Lock { get; set; }
    }
}
