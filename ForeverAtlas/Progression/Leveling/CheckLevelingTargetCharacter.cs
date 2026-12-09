using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Leveling;

[Command, ProtocolOnly]
internal sealed record CheckLevelingTargetCharacter(WorkspaceId WorkspaceId, CharacterId CharacterId)
{
    public bool Handle([LookUpBy(nameof(CharacterId))] LevelingCharacterEligibility? character)
    {
        RequireProtection();
        return character?.IsActiveIn(WorkspaceId) == true;
    }

    internal async Task<bool> IsActive(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        // Refuse at the former explicit read boundary, before even binding the child under a lowered cap.
        RequireProtection();
        var check = await pipeline.Execute(this, cancellationToken);
        if (!check.IsSuccess)
            throw new LevelingTargetCharacterCheckFailed(check);

        if (check.ResponsePayload is not bool active)
            throw new LevelingTargetCharacterCheckFailed(
                CommandResult.Error(check.CorrelationId, "The leveling target character check did not return a decision."));
        return active;
    }

    static void RequireProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
            throw new ProtectedDecisionReadRequiresProtectedCommand();
    }
}

internal sealed class LevelingTargetCharacterCheckFailed(CommandResult result) : Exception("The leveling target character check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class LevelingTargetCharacterCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as LevelingTargetCharacterCheckFailed)?.Result;
        return result is not null;
    }
}
