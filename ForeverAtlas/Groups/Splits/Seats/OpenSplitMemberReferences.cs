using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Groups.Members;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Groups.Splits.Seats;

internal sealed class OpenSplitMemberReferences(IReadModels models) : IGroupMemberReferences
{
    public async Task<IReadOnlySet<Guid>> InUse(Guid workspace, CancellationToken token)
    {
        var contents = await models.GetInstanceById<WorkspaceContents>(workspace).WaitAsync(token);
        var ids = new HashSet<Guid>();
        foreach (var id in contents?.GroupSplitIds ?? [])
        {
            var split = await models.GetInstanceById<GroupSplit>(id.Value).WaitAsync(token);
            if (split is { ClosedAt: null } && split.WorkspaceId.Value == workspace)
                ids.UnionWith(split.MemberIds.Select(member => member.Value));
        }
        return ids;
    }
}

// Acquire the same lock as label retention, before guarded model reads, through completion of Chronicle's append.
internal sealed class SplitMemberCommandScope : IAsyncCommandExecutionScope, ICommandInvocationExecutionScope, ICommandOperationExecutionScope
{
    const string Key = "ForeverAtlas.GroupSplits.MemberLease";

    internal static bool HoldsLease(ICommandContextAccessor accessor) => accessor.Current?.Values.ContainsKey(Key) is true;

    public void Begin(CommandContext context) { }

    public async Task BeginAsync(CommandContext context)
    {
        if (context.Command is AssignGroupSplitSeat or Closing.ReopenGroupSplit && context.ServiceProvider is { } services)
            context.Values[Key] = await services.GetRequiredService<GroupMembersStore>().Lock(context.CancellationToken);
    }

    public Task Complete(CommandContext context, CommandResult result) => Task.CompletedTask;

    public bool IsCommitParticipant => false;

    public CommandCommitDisposition GetCommitDisposition(CommandContext context) => CommandCommitDisposition.NoCommit;

    public void End(CommandContext context)
    {
        if (context.Values.Remove(Key, out var value) && value is IDisposable lease) lease.Dispose();
    }
}
