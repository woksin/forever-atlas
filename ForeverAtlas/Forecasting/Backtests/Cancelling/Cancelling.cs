using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Forecasting.Backtests.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Forecasting.Backtests.Cancelling;

/// <summary>Stops an unfinished backtest; a terminal run keeps its recorded outcome.</summary>
[Command]
public record CancelBacktest(BacktestId BacktestId, WorkspaceId WorkspaceId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => BacktestId is null ? EventSourceId.Unspecified : BacktestId;

    public Result<IEnumerable<BacktestCancelled>, ValidationResult> Handle(BacktestRun? run)
    {
        if (run is null || run.WorkspaceId != WorkspaceId)
        {
            return ValidationResult.Error("The backtest does not exist in this workspace.", [nameof(BacktestId)]);
        }

        return Result<IEnumerable<BacktestCancelled>, ValidationResult>.Success(
            run.Status == BacktestStatus.Requested ? [new()] : []);
    }
}

public class CancelBacktestValidator : CommandValidator<CancelBacktest>
{
    public CancelBacktestValidator()
    {
        RuleFor(command => command.BacktestId).NotNull().NotEqual(global::ForeverAtlas.Forecasting.Backtests.BacktestId.NotSet);
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("backtest-cancelled")]
public record BacktestCancelled;
