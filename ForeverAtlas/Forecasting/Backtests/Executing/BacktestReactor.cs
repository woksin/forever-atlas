using ForeverAtlas.Workspaces.Workspace.Erasure.Barrier;
using Cratis.Chronicle;
using Cratis.Chronicle.EventSequences;
using Cratis.Chronicle.EventSequences.Concurrency;
using Cratis.Chronicle.Reactors;
using ForeverAtlas.Content.Impact;
using ForeverAtlas.Content.Timeline.Listing;
using ForeverAtlas.Forecasting.Baselines;

namespace ForeverAtlas.Forecasting.Backtests.Executing;

/// <summary>Runs the bounded walk-forward evaluation after the request has committed.</summary>
[Reactor("execute-forecast-backtest")]
[OnceOnly]
public class BacktestReactor(IEventStore eventStore, IPriceHistorySource prices, IContentImpactCatalog catalog, IReadModels readModels) : IReactor
{
    public async Task<EventsWithConcurrencyScopes?> Execute(BacktestRequested requested, EventContext context)
    {
        var retired = new RetiredSources(eventStore);
        if (await retired.IsRetired(requested.WorkspaceId) || await retired.IsRetired(context.EventSourceId)) return null;
        // Old requests were appended with their outcome. The same check skips terminal, removed and retried runs.
        if (!await IsStillPending(context)) return null;
        var outcome = await Evaluate(requested, context);
        if (outcome is null || !await IsStillPending(context)) return null;

        // The request must still be the tail at commit, not just at the last check. Cancellation may race this append.
        return new([new(context.EventSourceId, outcome)],
            [new(context.EventSourceId, new ConcurrencyScope(context.SequenceNumber, context.EventSourceId))]);
    }

    async Task<bool> IsStillPending(EventContext context) =>
        await eventStore.EventLog.GetTailSequenceNumber(context.EventSourceId) == context.SequenceNumber;

    async Task<object?> Evaluate(BacktestRequested requested, EventContext context)
    {
        var models = ForecastModels.All;
        if (!requested.Models.SequenceEqual(models.Select(model => $"{model.Id}@{model.Version}")))
            return new BacktestFailed(BacktestFailureReason.ModelVersionsUnavailable);

        if (requested.From > requested.To - requested.Horizon.Duration())
        {
            return new BacktestFailed(BacktestFailureReason.PeriodShorterThanHorizon);
        }

        var market = new ForecastSeriesKey(requested.Market?.Value ?? string.Empty);
        var timeline = (await ForecastMarkers.GetTimeline(market, readModels)).ToArray();
        var results = new List<BacktestItemResult>();
        PriceHistory? anyHistory = null;
        foreach (var item in requested.Items)
        {
            if (!await IsStillPending(context)) return null;
            // History before the period is needed so the first cutoffs have something to forecast from.
            var history = await prices.GetHistory(new(market, item), requested.From - ForecastEngine.DataWindow, requested.To, CancellationToken.None);
            if (!await IsStillPending(context)) return null;
            anyHistory ??= history;
            results.Add(history is null ? MissingItem(item) : EvaluateItem(requested, history, timeline, models));
        }

        return anyHistory is null
            ? new BacktestFailed(BacktestFailureReason.NoPriceHistory)
            : new BacktestCompleted(results, [.. models.Select(model => Summarize(model, results))], anyHistory.IsFixture, anyHistory.SourceLabel);
    }

    static BacktestItemResult MissingItem(PriceItemKey item) =>
        new(item, item.Value, false, null, null, 0, 0, 0, 0, 0, 0, 0, 0, []);

    BacktestItemResult EvaluateItem(BacktestRequested requested, PriceHistory history, ContentTimelineEntry[] timeline, IReadOnlyList<IForecastModel> models)
    {
        var item = history.Key.Item;
        var observations = history.Observations;
        var points = ForecastEngine.Points(observations);
        var run = WalkForward.Run(points, ForecastMarkers.For(item, timeline, catalog), requested.Horizon, requested.From, requested.To, models);
        return new(item, history.ItemName, true,
            observations.Count > 0 ? observations[0].ObservedAt : null,
            observations.Count > 0 ? observations[^1].ObservedAt : null,
            observations.Count, observations.Count - points.Length, run.Cutoffs, run.Evaluated,
            run.InsufficientHistory, run.StaleData, run.NoObservations, run.MissingRealized, run.Scores,
            observations.Count(observation => observation.Aggregate is not null));
    }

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
