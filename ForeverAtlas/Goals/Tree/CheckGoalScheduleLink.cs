using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Tree;

[Command, ProtocolOnly]
internal sealed record CheckGoalScheduleLink(WorkspaceId WorkspaceId, AccountGoalId GoalId)
{
    // The ordered workspace fold keeps relinks and ancestor archives and restores visible to this decision.
    public bool Handle([LookUpBy(nameof(WorkspaceId))] GoalTree? tree)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return tree?.Find(GoalId) is not null;
    }

    internal async Task<bool> IsAllowed(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var check = await pipeline.Execute<bool?>(this, cancellationToken);
        if (!check.IsSuccess)
        {
            throw new GoalScheduleLinkCheckFailed(check);
        }

        return check.Response ?? throw new GoalScheduleLinkCheckFailed(
            CommandResult.Error(check.CorrelationId, "The goal schedule link check did not return a decision."));
    }
}

internal sealed class GoalScheduleLinkCheckFailed(CommandResult result) : Exception("The goal schedule link check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class GoalScheduleLinkCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        if (exception is not GoalScheduleLinkCheckFailed failure)
        {
            result = null;
            return false;
        }

        result = failure.Result switch
        {
            { IsRetryable: true } => CommandResult.Retryable(context.CorrelationId, exception.Message),
            { HasExceptions: true } => CommandResult.Error(context.CorrelationId, exception.Message),
            _ => failure.Result
        };
        return true;
    }
}
