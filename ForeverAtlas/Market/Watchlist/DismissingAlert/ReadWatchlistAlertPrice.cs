using System.Diagnostics.CodeAnalysis;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Market.Prices.Current;

namespace ForeverAtlas.Market.Watchlist.DismissingAlert;

/// <summary>Reads the current price at its market-item source in the caller's protected command unit.</summary>
[Command, ProtocolOnly]
internal sealed record ReadWatchlistAlertPrice(MarketItemId PriceSource)
{
    // The response stays in process so the caller can apply the existing AlertRules to the same model.
    public WatchlistAlertPrice Handle([LookUpBy(nameof(PriceSource))] ItemPrice? price) => new(price);

    internal async Task<ItemPrice?> Read(ICommandPipeline pipeline, CancellationToken cancellationToken)
    {
        var check = await pipeline.Execute<WatchlistAlertPrice>(this, cancellationToken);
        if (!check.IsSuccess)
        {
            throw new WatchlistAlertPriceReadFailed(check);
        }

        var decision = check.Response ?? throw new WatchlistAlertPriceReadFailed(
            CommandResult.Error(check.CorrelationId, "The watchlist alert price read did not return a decision."));
        return decision.Price;
    }
}

internal sealed record WatchlistAlertPrice(ItemPrice? Price);

internal sealed class WatchlistAlertPriceReadFailed(CommandResult result) : Exception("The watchlist alert price read failed.")
{
    public CommandResult Result { get; } = result;
}

internal sealed class WatchlistAlertPriceReadFailureMapper : ICommandExceptionMapper
{
    public bool TryMap(CommandContext context, Exception exception, [NotNullWhen(true)] out CommandResult? result)
    {
        if (exception is not WatchlistAlertPriceReadFailed failure)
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
