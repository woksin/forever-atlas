using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Content.Timeline.Listing;

namespace ForeverAtlas.Content.Fixture.Loading;

/// <summary>Checks in the caller's command unit whether a fixture fact is already on the timeline.</summary>
[Command, ProtocolOnly]
internal sealed record CheckContentFixtureFact(FactId FactId)
{
    public bool Handle([LookUpBy(nameof(FactId))] ContentTimelineEntry? fact)
    {
        if (CommandDecisionPolicy.ReadProtection != ReadProtectionMode.On)
        {
            throw new ProtectedDecisionReadRequiresProtectedCommand();
        }

        return fact is not null;
    }

    internal async Task<bool> IsLoaded(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var check = await pipeline.Execute<bool?>(this, cancellationToken);
        if (!check.IsSuccess)
        {
            throw new ContentFixtureFactCheckFailed(check);
        }

        return check.Response ?? throw new ContentFixtureFactCheckFailed(
            CommandResult.Error(check.CorrelationId, "The content fixture check did not return a decision."));
    }
}

internal sealed class ContentFixtureFactCheckFailed(CommandResult result) : Exception("The content fixture check failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class ContentFixtureFactCheckFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        if (exception is not ContentFixtureFactCheckFailed failure)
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
