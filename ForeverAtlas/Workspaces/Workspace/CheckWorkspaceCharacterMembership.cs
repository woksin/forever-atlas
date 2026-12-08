using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Workspaces.Workspace;

/// <summary>Checks indexed character membership at the workspace source in the caller's command unit.</summary>
[Command, ProtocolOnly]
internal sealed record CheckWorkspaceCharacterMembership(WorkspaceId WorkspaceId, CharacterId CharacterId)
{
    public bool Handle([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return WorkspaceContents.OwnsCharacter(workspace, CharacterId);
    }

    internal async Task<bool> IsMember(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var check = await pipeline.Execute<bool?>(this, cancellationToken);
        if (!check.IsSuccess)
        {
            throw new WorkspaceCharacterMembershipCheckFailed(check);
        }

        return check.Response ?? throw new WorkspaceCharacterMembershipCheckFailed(
            CommandResult.Error(check.CorrelationId, "The workspace membership check did not return a decision."));
    }
}

internal sealed class WorkspaceCharacterMembershipCheckFailed(CommandResult result) : Exception("The workspace membership check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class WorkspaceCharacterMembershipCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        if (exception is not WorkspaceCharacterMembershipCheckFailed failure)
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
