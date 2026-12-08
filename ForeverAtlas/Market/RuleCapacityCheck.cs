using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;

namespace ForeverAtlas.Market;

/// <summary>Runs a selected rule-capacity check inside the setting command's protected unit.</summary>
internal static class RuleCapacityCheck
{
    internal static async Task<bool> Allows(object command, ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        RequireReadProtection();
        var check = await pipeline.Execute<bool?>(command, cancellationToken);
        if (!check.IsSuccess)
        {
            throw new RuleCapacityCheckFailed(check);
        }

        return check.Response ?? throw new RuleCapacityCheckFailed(
            CommandResult.Error(check.CorrelationId, "The market rule capacity check did not return a decision."));
    }

    // The effective mode is resolved separately for the setter and for its nested check.
    internal static void RequireReadProtection()
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }
    }
}

internal sealed class RuleCapacityCheckFailed(CommandResult result) : Exception("The market rule capacity check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class RuleCapacityCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        result = (exception as RuleCapacityCheckFailed)?.Result;
        return result is not null;
    }
}
