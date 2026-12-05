using ForeverAtlas.Forecasting.Baselines;

namespace ForeverAtlas.Forecasting.Backtests;

/// <summary>
/// Result of a walk-forward run on one series. Every cutoff is accounted for: evaluated, or skipped with its reason.
/// </summary>
/// <param name="Cutoffs">Cutoffs attempted.</param>
/// <param name="Evaluated">Cutoffs with forecasts and a realized price.</param>
/// <param name="InsufficientHistory">Cutoffs skipped because the history before them was too short.</param>
/// <param name="StaleData">Cutoffs skipped because the latest observation before them was too old.</param>
/// <param name="NoObservations">Cutoffs skipped because nothing was observed before them.</param>
/// <param name="MissingRealized">Cutoffs skipped because no price was observed near the end of the horizon. A bucket median of pruned observations is not an observed price.</param>
/// <param name="Scores">One score per model, baseline first.</param>
public record WalkForwardResult(
    int Cutoffs,
    int Evaluated,
    int InsufficientHistory,
    int StaleData,
    int NoObservations,
    int MissingRealized,
    IReadOnlyList<ModelScore> Scores);

/// <summary>
/// Chronological walk-forward evaluation. At each cutoff every model forecasts from <see cref="ForecastEngine.Open"/>,
/// which admits only observations and content changes known at that cutoff; the price realized one horizon later is
/// read afterwards and used for scoring only. An aggregated point may be part of the history a model sees, but it is
/// never the realized price: such a cutoff is counted as missing its realized price. All models are scored on the same cutoffs, so comparisons are paired.
/// </summary>
public static class WalkForward
{
    /// <summary>Upper bound on cutoffs per series; the step grows to stay under it.</summary>
    public const int MaxCutoffs = 300;

    /// <summary>Below this many evaluated cutoffs no verdict against naive is given.</summary>
    public const int MinimumEvaluatedForVerdict = 20;

    public static WalkForwardResult Run(
        PricePoint[] points,
        IReadOnlyList<ForecastMarker> markers,
        ForecastHorizon horizon,
        DateTimeOffset from,
        DateTimeOffset to,
        IReadOnlyList<IForecastModel> models) => Run(points, markers, horizon, from, to, models, null);

    internal static WalkForwardResult Run(
        PricePoint[] points,
        IReadOnlyList<ForecastMarker> markers,
        ForecastHorizon horizon,
        DateTimeOffset from,
        DateTimeOffset to,
        IReadOnlyList<IForecastModel> models,
        Func<ForecastWindow, bool>? includeEvaluableWindow)
    {
        var tallies = models.Select(_ => new Tally()).ToArray();
        var naive = new Tally();
        int cutoffs = 0, evaluated = 0, insufficient = 0, stale = 0, none = 0, missingRealized = 0;
        var lastCutoff = to - horizon.Duration();
        var step = StepFor(horizon, from, lastCutoff);

        foreach (var (cutoff, _) in Windows(from, to, horizon.Duration(), step))
        {
            cutoffs++;
            switch (ForecastEngine.Open(points, markers, cutoff, horizon, out var window))
            {
                case ForecastUnavailableReason.InsufficientHistory: insufficient++; continue;
                case ForecastUnavailableReason.StaleData: stale++; continue;
                case ForecastUnavailableReason.NoObservations: none++; continue;
            }

            if (ForecastEngine.Realized(points, cutoff, horizon) is not { } realized)
            {
                missingRealized++;
                continue;
            }

            if (includeEvaluableWindow is not null && !includeEvaluableWindow(window!)) continue;

            evaluated++;
            naive.Add(ForecastEngine.Range(window!, ForecastModels.Naive.Estimate(window!)), realized.Price);
            for (var index = 0; index < models.Count; index++)
            {
                tallies[index].Add(ForecastEngine.Range(window!, models[index].Estimate(window!)), realized.Price);
            }
        }

        var scores = models.Select((model, index) => tallies[index].Score(model, naive)).ToArray();
        return new(cutoffs, evaluated, insufficient, stale, none, missingRealized, scores);
    }

    internal static IEnumerable<(DateTimeOffset Cutoff, DateTimeOffset HorizonEnd)> Windows(
        DateTimeOffset from, DateTimeOffset to, TimeSpan horizon, TimeSpan step)
    {
        var lastCutoff = to - horizon;
        for (var cutoff = from; cutoff <= lastCutoff; cutoff += step)
            yield return (cutoff, cutoff + horizon);
    }

    static TimeSpan StepFor(ForecastHorizon horizon, DateTimeOffset from, DateTimeOffset lastCutoff)
    {
        var step = horizon.Duration() / 4;
        if (step < TimeSpan.FromHours(1))
        {
            step = TimeSpan.FromHours(1);
        }

        var span = lastCutoff - from;
        return span / step > MaxCutoffs ? TimeSpan.FromHours(Math.Ceiling(span.TotalHours / MaxCutoffs)) : step;
    }

    sealed class Tally
    {
        int _count;
        int _covered;
        double _absolute;
        double _relative;
        double _log;

        public void Add(ForecastQuantiles forecast, double realized)
        {
            _count++;
            _absolute += Math.Abs(forecast.Q50 - realized);
            _relative += Math.Abs(forecast.Q50 - realized) / realized;
            _log += forecast.Q50 > 0 ? Math.Abs(Math.Log(forecast.Q50 / realized)) : 0;
            if (realized >= forecast.Q10 && realized <= forecast.Q90)
            {
                _covered++;
            }
        }

        public ModelScore Score(IForecastModel model, Tally naive)
        {
            if (_count == 0)
            {
                return new(model.Id, model.Version, model.IsBaseline, 0, null, null, null, null, null, null,
                    model.IsBaseline ? NaiveVerdict.Baseline : NaiveVerdict.NotEvaluated);
            }

            var verdict = model.IsBaseline ? NaiveVerdict.Baseline
                : _count < MinimumEvaluatedForVerdict ? NaiveVerdict.NotEvaluated
                : _absolute < naive._absolute ? NaiveVerdict.BeatsNaive
                : NaiveVerdict.NoBetterThanNaive;
            return new(model.Id, model.Version, model.IsBaseline, _count, _absolute / _count, _relative / _count, _log / _count,
                (double)_covered / _count, naive._absolute / _count, naive._relative / _count, verdict);
        }
    }
}
