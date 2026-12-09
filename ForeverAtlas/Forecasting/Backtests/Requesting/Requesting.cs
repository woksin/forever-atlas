using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Forecasting.Baselines;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Forecasting.Backtests.Requesting;

/// <summary>Records a request for a bounded walk-forward backtest. The Chronicle reactor evaluates it after commit.</summary>
[Command]
public record RequestBacktest(
    WorkspaceId WorkspaceId,
    ForecastSeriesKey Market,
    IEnumerable<PriceItemKey> Items,
    ForecastHorizon Horizon,
    DateTimeOffset From,
    DateTimeOffset To)
{
    public Result<BacktestRequested, ValidationResult> Provide(TimeProvider clock)
    {
        if (To > clock.GetUtcNow())
        {
            return ValidationResult.Error("The period cannot end in the future.", [nameof(To)], state: "future-period");
        }

        var models = ForecastModels.All.Select(model => $"{model.Id}@{model.Version}").ToArray();
        return new BacktestRequested(WorkspaceId, new(Market?.Value ?? string.Empty), Items.Distinct().ToArray(), Horizon, From, To, models);
    }

    public (BacktestId, IEnumerable<EventForEventSourceId>) Handle(BacktestRequested requested, [GeneratedValue] BacktestId id) =>
        (id, [new(id, requested)]);
}

public class RequestBacktestValidator : CommandValidator<RequestBacktest>
{
    public const int MaxItems = 10;

    public RequestBacktestValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<ForecastSeriesKey>(command => command.Market).NotNull().Must(market => !string.IsNullOrWhiteSpace(market?.Value));
        RuleFor(command => command.Horizon).IsInEnum();
        RuleFor(command => command.Items)
            .Must(items => items is not null && items.Take(MaxItems + 1).Count() is >= 1 and <= MaxItems)
            .WithMessage($"A backtest covers 1 to {MaxItems} series.");
        RuleFor(command => command.To).GreaterThan(command => command.From);
        RuleFor(command => command)
            .Must(command => command.To - command.From <= ForecastEngine.DataWindow)
            .WithMessage($"A backtest period is at most {ForecastEngine.DataWindow.TotalDays:0} days.");
    }
}
