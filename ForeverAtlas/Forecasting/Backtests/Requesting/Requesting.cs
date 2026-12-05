using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Forecasting.Baselines;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Forecasting.Backtests.Requesting;

/// <summary>
/// The outcome computed before anything is appended: either the metrics or the reason the run failed.
/// </summary>
public record BacktestOutcome(BacktestRequested Requested, BacktestCompleted? Completed, BacktestFailureReason? Failure);

/// <summary>
/// Runs a walk-forward backtest of every model over the chosen series and period. The run is bounded
/// (<see cref="RequestBacktestValidator.MaxItems"/> series, <see cref="WalkForward.MaxCutoffs"/> cutoffs each)
/// and completes within the request; the request and its result are recorded together.
/// </summary>
[Command]
public record RequestBacktest(
    WorkspaceId WorkspaceId,
    MarketKey Market,
    IEnumerable<PriceItemKey> Items,
    ForecastHorizon Horizon,
    DateTimeOffset From,
    DateTimeOffset To)
{
    public async Task<Result<BacktestOutcome, ValidationResult>> Provide(
        IPriceHistorySource prices,
        IContentImpactCatalog catalog,
        IReadModels readModels,
        TimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (To > clock.GetUtcNow())
        {
            return ValidationResult.Error("The period cannot end in the future.", [nameof(To)], state: "future-period");
        }

        var items = Items.Distinct().ToArray();
        var models = ForecastModels.All;
        var requested = new BacktestRequested(WorkspaceId, Market, items, Horizon, From, To, [.. models.Select(model => $"{model.Id}@{model.Version}")]);
        if (From > To - Horizon.Duration())
        {
            return new BacktestOutcome(requested, null, BacktestFailureReason.PeriodShorterThanHorizon);
        }

        var timeline = (await readModels.GetInstances<ContentTimelineEntry>()).ToArray();
        var results = new List<BacktestItemResult>();
        PriceHistory? anyHistory = null;
        foreach (var item in items)
        {
            // History before the period is needed so the first cutoffs have something to forecast from.
            var history = await prices.GetHistory(new(Market, item), From - ForecastEngine.DataWindow, To, cancellationToken);
            if (history is null)
            {
                results.Add(new(item, item.Value, false, null, null, 0, 0, 0, 0, 0, 0, 0, 0, []));
                continue;
            }

            anyHistory ??= history;
            var points = ForecastEngine.Points(history.Observations);
            var run = WalkForward.Run(points, ForecastMarkers.For(item, timeline, catalog), Horizon, From, To, models);
            results.Add(new(
                item,
                history.ItemName,
                true,
                history.Observations.Count > 0 ? history.Observations[0].ObservedAt : (DateTimeOffset?)null,
                history.Observations.Count > 0 ? history.Observations[^1].ObservedAt : (DateTimeOffset?)null,
                history.Observations.Count,
                history.Observations.Count - points.Length,
                run.Cutoffs,
                run.Evaluated,
                run.InsufficientHistory,
                run.StaleData,
                run.NoObservations,
                run.MissingRealized,
                run.Scores));
        }

        return anyHistory is null
            ? new BacktestOutcome(requested, null, BacktestFailureReason.NoPriceHistory)
            : new BacktestOutcome(requested, new(results, [.. models.Select(model => Summarize(model, results))], anyHistory.IsFixture, anyHistory.SourceLabel), null);
    }

    public (BacktestId, IEnumerable<EventForEventSourceId>) Handle(BacktestOutcome outcome, [GeneratedValue] BacktestId id) =>
        (id,
        [
            new(id, outcome.Requested),
            new(id, (object?)outcome.Completed ?? new BacktestFailed(outcome.Failure ?? BacktestFailureReason.NoPriceHistory))
        ]);

    static BacktestModelSummary Summarize(IForecastModel model, IEnumerable<BacktestItemResult> results)
    {
        var scores = results.SelectMany(result => result.Scores).Where(score => score.ModelId == model.Id && score.Evaluated > 0).ToArray();
        var evaluated = scores.Sum(score => score.Evaluated);
        double? Weighted(Func<ModelScore, double?> metric) =>
            evaluated == 0 ? null : scores.Sum(score => (metric(score) ?? 0) * score.Evaluated) / evaluated;

        return new(
            model.Id,
            model.Version,
            model.Name,
            model.IsBaseline,
            scores.Count(score => score.Verdict is NaiveVerdict.BeatsNaive or NaiveVerdict.NoBetterThanNaive),
            scores.Count(score => score.Verdict == NaiveVerdict.BeatsNaive),
            evaluated,
            Weighted(score => score.MeanRelativeError),
            Weighted(score => score.NaiveMeanRelativeError),
            Weighted(score => score.IntervalCoverage));
    }
}

public class RequestBacktestValidator : CommandValidator<RequestBacktest>
{
    public const int MaxItems = 10;

    public RequestBacktestValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<MarketKey>(command => command.Market).NotNull().Must(market => !string.IsNullOrWhiteSpace(market?.Value));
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
