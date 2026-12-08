using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Characters.Talents.Observing;

/// <summary>Reads allocation evidence from one linked character source in the caller's command unit.</summary>
[Command, ProtocolOnly]
internal sealed record ReadTalentPlanningSnapshot(CharacterId AliasSource)
{
    public TalentPlanningSnapshot Handle([LookUpBy(nameof(AliasSource))] CharacterTalents? talents)
    {
        RequireReadProtection();
        return TalentPlanningSnapshot.From(talents);
    }

    internal async Task<TalentPlanningSnapshot> Read(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        // Refuse at the former explicit read boundary, before the child can bind stored state under a lowered cap.
        RequireReadProtection();
        var check = await pipeline.Execute<TalentPlanningSnapshot>(this, cancellationToken);
        if (!check.IsSuccess)
        {
            throw new TalentPlanningSnapshotReadFailed(check);
        }

        return check.Response ?? throw new TalentPlanningSnapshotReadFailed(
            CommandResult.Error(check.CorrelationId, "The talent snapshot check did not return a decision."));
    }

    static void RequireReadProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }
}

internal sealed record TalentPlanningSnapshot(DateTimeOffset? ObservedAt, ObservedTalentTab[] Tabs)
{
    internal static TalentPlanningSnapshot From(CharacterTalents? talents) =>
        talents is null ? new(null, []) : new(talents.ObservedAt, talents.Tabs);
}

internal sealed class TalentPlanningSnapshotReadFailed(CommandResult result) : Exception("The talent snapshot check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class TalentPlanningSnapshotReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        if (exception is not TalentPlanningSnapshotReadFailed failure)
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
