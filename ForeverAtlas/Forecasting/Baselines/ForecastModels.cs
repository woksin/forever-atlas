namespace ForeverAtlas.Forecasting.Baselines;

/// <summary>
/// An explainable forecast model. It sees only the window it is given, so it cannot look past the cutoff.
/// Models are defined in code; a behaviour change needs a new <see cref="Version"/> so earlier results stay attributable.
/// </summary>
public interface IForecastModel
{
    string Id { get; }

    string Version { get; }

    string Name { get; }

    /// <summary>Gets one plain sentence saying how the estimate is made.</summary>
    string Explanation { get; }

    /// <summary>Gets a value indicating whether this is the naive baseline every other model is compared with.</summary>
    bool IsBaseline { get; }

    ModelEstimate Estimate(ForecastWindow window);
}

public static class ForecastModels
{
    public static readonly IForecastModel Naive = new NaiveLastObservation();

    /// <summary>Every model, baseline first. All of them are always evaluated; none is dropped for doing badly.</summary>
    public static readonly IReadOnlyList<IForecastModel> All =
    [
        Naive,
        new RollingMedian(),
        new RobustLogReturn(),
        new ExponentiallyWeightedAverage(),
        new EventAwareMedian()
    ];
}

public class NaiveLastObservation : IForecastModel
{
    public string Id => "naive-last";

    public string Version => "1";

    public string Name => "Naive (last observation)";

    public string Explanation => "The price stays where it was last observed.";

    public bool IsBaseline => true;

    public ModelEstimate Estimate(ForecastWindow window) => new(window.Last.Price);
}

public class RollingMedian : IForecastModel
{
    public string Id => "rolling-median";

    public string Version => "1";

    public string Name => "Rolling median";

    public string Explanation => "The median price over a recent window of two horizons (at least 24 hours, at most 14 days).";

    public bool IsBaseline => false;

    /// <summary>The window the median is taken over.</summary>
    /// <param name="horizon">The horizon.</param>
    /// <returns>Two horizons, clamped to 24 hours and 14 days.</returns>
    public static TimeSpan Lookback(ForecastHorizon horizon)
    {
        var twice = horizon.Duration() * 2;
        return twice < TimeSpan.FromHours(24) ? TimeSpan.FromHours(24) : twice > TimeSpan.FromDays(14) ? TimeSpan.FromDays(14) : twice;
    }

    public static double MedianSince(ForecastWindow window, DateTimeOffset from) =>
        Statistics.Median(window.History.Where(point => point.At >= from).Select(point => point.Price));

    public ModelEstimate Estimate(ForecastWindow window) => new(MedianSince(window, window.Last.At - Lookback(window.Horizon)));
}

public class RobustLogReturn : IForecastModel
{
    public string Id => "robust-log-return";

    public string Version => "1";

    public string Name => "Robust log return";

    public string Explanation => "The last price moved by the median change seen over one horizon in the history.";

    public bool IsBaseline => false;

    public ModelEstimate Estimate(ForecastWindow window) =>
        new(window.Last.Price * Math.Exp(Statistics.QuantileOfSorted(window.HorizonLogReturns, 0.5)));
}

public class ExponentiallyWeightedAverage : IForecastModel
{
    public string Id => "ewma";

    public string Version => "1";

    public string Name => "Exponentially weighted average";

    public string Explanation => "An average that halves the weight of an observation every half horizon (at least 6 hours).";

    public bool IsBaseline => false;

    public ModelEstimate Estimate(ForecastWindow window)
    {
        var halfLifeHours = Math.Max(6, (int)window.Horizon / 2d);
        var weighted = 0d;
        var weights = 0d;
        foreach (var point in window.History)
        {
            var weight = Math.Pow(0.5, (window.Last.At - point.At).TotalHours / halfLifeHours);
            weighted += weight * point.Price;
            weights += weight;
        }

        return new(weighted / weights);
    }
}

/// <summary>
/// Rolling median that respects verified content changes. After a change took effect it uses only observations made
/// since, and when a change is close it widens the range. It never moves the estimate up or down because of a
/// change: the direction of the effect is not something a fact tells us.
/// </summary>
public class EventAwareMedian : IForecastModel
{
    /// <summary>Observations needed after a change before the median of the new period is trusted.</summary>
    public const int MinimumPointsAfterChange = 6;

    /// <summary>How much the range widens when a change is close and its effect is not yet observed.</summary>
    public const double UncertainSpreadFactor = 1.5;

    public string Id => "event-aware-median";

    public string Version => "1";

    public string Name => "Event-aware median";

    public string Explanation => "Rolling median that restarts at a verified content change and widens the range while the change is near.";

    public bool IsBaseline => false;

    public ModelEstimate Estimate(ForecastWindow window)
    {
        var from = window.Last.At - RollingMedian.Lookback(window.Horizon);
        var upcoming = window.Markers.Any(marker => marker.EffectiveAt > window.Cutoff && marker.EffectiveAt <= window.Cutoff + window.Horizon.Duration());
        var applied = window.Markers.Where(marker => marker.EffectiveAt <= window.Cutoff && marker.EffectiveAt > from).MaxBy(marker => marker.EffectiveAt);
        if (applied is null)
        {
            return new(RollingMedian.MedianSince(window, from), upcoming ? UncertainSpreadFactor : 1, upcoming);
        }

        var since = window.History.Where(point => point.At >= applied.EffectiveAt).Select(point => point.Price).ToArray();
        return since.Length >= MinimumPointsAfterChange
            ? new(Statistics.Median(since), upcoming ? UncertainSpreadFactor : 1, true)
            : new(window.Last.Price, UncertainSpreadFactor, true);
    }
}
