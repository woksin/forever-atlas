using ForeverAtlas.Forecasting.Backtests;

namespace ForeverAtlas.Forecasting.Baselines;

/// <summary>Paired evidence for publishing a calendar adjustment rather than showing it as a what-if.</summary>
internal static class EventAdjustments
{
    internal static (ModelScore Candidate, ModelScore Control, int Events, bool Enabled) Compare(
        PricePoint[] points, IReadOnlyList<ForecastMarker> markers, ForecastWindow current, EventAwareMedian candidate)
    {
        var currentEvents = Effects(current);
        var events = new HashSet<DateTimeOffset>();
        var kinds = currentEvents.Markers.Select(marker => marker.Kind).ToHashSet();
        var historical = markers.Where(marker => !currentEvents.Markers.Any(active =>
            active.EffectiveAt == marker.EffectiveAt || active.Reference == marker.Reference)).ToArray();
        var firstCurrentEvent = currentEvents.Markers.Min(marker => marker.EffectiveAt);
        var validationEnd = firstCurrentEvent <= current.Cutoff ? firstCurrentEvent.AddTicks(-1) : current.Cutoff;
        var scores = WalkForward.Run(points, historical, current.Horizon, points[0].At, validationEnd,
            [candidate, new RollingMedian()], IncludeComparableWindow).Scores;
        var adjusted = scores[0];
        var plain = scores[1];
        return (adjusted, plain, events.Count, events.Count >= 2 && Improves(adjusted, plain));

        bool IncludeComparableWindow(ForecastWindow window)
        {
            var effects = Effects(window);
            if (effects.Upcoming != currentEvents.Upcoming || effects.Recent != currentEvents.Recent ||
                !kinds.SetEquals(effects.Markers.Select(marker => marker.Kind))) return false;
            foreach (var marker in effects.Markers) events.Add(marker.EffectiveAt);
            return true;
        }
    }

    internal static ForecastMarker[] ActiveMarkers(ForecastWindow window) => Effects(window).Markers;

    static (bool Upcoming, bool Recent, ForecastMarker[] Markers) Effects(ForecastWindow window)
    {
        var upcoming = window.Markers.Where(marker => marker.EffectiveAt > window.Cutoff &&
            marker.EffectiveAt <= window.Cutoff + window.Horizon.Duration()).ToArray();
        var recent = window.Markers.Where(marker => marker.EffectiveAt <= window.Cutoff &&
            marker.EffectiveAt > window.Last.At - RollingMedian.Lookback(window.Horizon)).MaxBy(marker => marker.EffectiveAt);
        return (upcoming.Length > 0, recent is not null, recent is null ? upcoming : [recent, .. upcoming]);
    }

    static bool Improves(ModelScore adjusted, ModelScore plain)
    {
        if (adjusted.Evaluated < WalkForward.MinimumEvaluatedForVerdict || adjusted.MeanRelativeError is not { } error ||
            plain.MeanRelativeError is not { } baseline || adjusted.IntervalCoverage is not { } coverage || plain.IntervalCoverage is not { } baselineCoverage)
            return false;

        const double TargetCoverage = 0.8;
        var calibration = Math.Abs(coverage - TargetCoverage);
        var baselineCalibration = Math.Abs(baselineCoverage - TargetCoverage);
        return error <= baseline && calibration <= baselineCalibration && (error < baseline || calibration < baselineCalibration);
    }
}
