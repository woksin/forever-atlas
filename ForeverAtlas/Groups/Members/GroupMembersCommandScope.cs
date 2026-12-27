using Cratis.Arc.Commands;
using ForeverAtlas.Groups.Members.Adding;
using ForeverAtlas.Groups.Members.Forgetting;
using ForeverAtlas.Groups.NightPicker.Answering;
using ForeverAtlas.Groups.SupplyDrives.HandIns.Recording;
using ForeverAtlas.Groups.SupplyDrives.Promises.Recording;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Members;

// Share the cleanup lock. It is taken before Arc reads the injected workspace, so a workspace deletion cannot run
// between the active check and the write. Arc owns the command append, so release only after completion or failure.
internal sealed class GroupMembersCommandScope : IAsyncCommandExecutionScope, ICommandInvocationExecutionScope, ICommandOperationExecutionScope
{
    const string LeaseKey = "ForeverAtlas.GroupMembers.StoreLease";

    public void Begin(CommandContext context)
    {
        if (context.Command is AddGroupMember or ForgetGroupMember or PromiseSupply or HandInSupply or AnswerRaidNight) context.Values[LeaseKey] = new StoreLease();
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

    internal static Task<IEnumerable<object>> Change(CommandContext context, WorkspaceContents? workspace, Func<object?> change) =>
        Decide<IEnumerable<object>>(context, workspace, () => change() is { } fact ? [fact] : []);

    // A refusal travels in the task, as it always has, so Arc hands it to the failure mapper unwrapped.
    internal static Task<T> Decide<T>(CommandContext context, WorkspaceContents? workspace, Func<T> decide)
    {
        if (!context.Values.TryGetValue(LeaseKey, out var value) || value is not StoreLease { Lock: not null })
            return Task.FromException<T>(new InvalidOperationException("The private group member command scope is unavailable."));

        try
        {
            if (workspace is not { IsDeleted: false, IsDemo: false })
                throw new GroupMembersRequestFailure(GroupMembersRequestFailure.InactiveWorkspace);
            return Task.FromResult(decide());
        }
        catch (Exception error)
        {
            // Do not expose the filesystem path or SQLite details through Arc.
            return Task.FromException<T>(GroupMembersWorkspaces.StorageFailure(error)
                ? new GroupMembersRequestFailure(GroupMembersRequestFailure.StorageUnavailable) : error);
        }
    }

    sealed class StoreLease
    {
        public IDisposable? Lock { get; set; }
    }
}
