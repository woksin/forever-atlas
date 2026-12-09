using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using Cratis.Chronicle.Keys;
using Cratis.Chronicle.Projections;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist.Groups;

[ReadModel]
public record WatchlistGroupsMergeEligibility([Key] WatchlistGroupsId Id)
{
    public IDictionary<string, string?> Names { get; init; } = new Dictionary<string, string?>();
}

public class WatchlistGroupsMergeEligibilityProjection : IProjectionFor<WatchlistGroupsMergeEligibility>
{
    public void Define(IProjectionBuilderFor<WatchlistGroupsMergeEligibility> builder) => builder
        .Passive()
        .NoAutoMap()
        .From<WatchlistGroupChanged>(from => from
            .Set(model => model.Names, changed => changed.GroupId).To(changed => changed.Name))
        .RemovedWith<WorkspaceItemRemoved>()
        .RemovedWith<WatchlistGroupsRemovedWithWorkspace>();
}

internal sealed record WatchlistGroupsMergeSnapshot(bool HasInstance, WatchlistGroup[] Groups);

[Command, ProtocolOnly]
internal sealed record CaptureWatchlistGroupsMergeSnapshot(WatchlistGroupsId GroupsId)
{
    public WatchlistGroupsMergeSnapshot Handle([LookUpBy(nameof(GroupsId))] WatchlistGroupsMergeEligibility? eligibility)
    {
        // A cap change after dispatch can cause binding to load stored state; do not return it as a decision.
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return eligibility is null
            ? new(false, [])
            : new(true, [.. eligibility.Names
                .Where(group => group.Value is not null)
                .Select(group => new WatchlistGroup(Guid.Parse(group.Key), group.Value!))
                .OrderBy(group => group.Id)]);
    }
}

internal static class WatchlistDecisionChecks
{
    public static async Task<T> Execute<T>(ICommandPipeline pipeline, object command, CancellationToken cancellationToken)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        var check = await pipeline.Execute(command, cancellationToken);
        if (!check.IsSuccess)
            throw new WatchlistDecisionCheckFailed(check);
        return check.ResponsePayload is T decision
            ? decision
            : throw new InvalidOperationException("The watchlist check did not return a decision.");
    }
}

internal sealed class WatchlistDecisionCheckFailed(CommandResult result) : Exception("The watchlist check failed.")
{
    public CommandResult Result { get; } = result;
}

// A failed protected read is a command failure, not a missing group or entry.
internal sealed class WatchlistDecisionCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as WatchlistDecisionCheckFailed)?.Result;
        return result is not null;
    }
}
