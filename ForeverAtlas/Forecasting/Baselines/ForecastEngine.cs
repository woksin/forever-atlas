using ForeverAtlas.Economy.Pricing;

namespace ForeverAtlas.Forecasting.Baselines;

/// <summary>A priced point of a series.</summary>
/// <param name="At">When the price was observed. For an aggregated point, the last observation of its bucket.</param>
/// <param name="Price">The price in copper.</param>
/// <param name="Aggregated">True when the price is the median of a bucket of pruned observations, not a price that was observed at <paramref name="At"/>.</param>
public readonly record struct PricePoint(DateTimeOffset At, double Price, bool Aggregated = false);

/// <summary>
/// A verified content change that touches the item. A model may use it only for cutoffs at or after <paramref name="KnownAt"/>.
/// </summary>
/// <param name="KnownAt">When the fact was verified.</param>
/// <param name="EffectiveAt">When the change takes effect.</param>
/// <param name="Reference">Identifier of the fact, for audit.</param>
public record ForecastMarker(DateTimeOffset KnownAt, DateTimeOffset EffectiveAt, string Reference)
{
    public string? Kind { get; init; }

    public string? Label { get; init; }
}

/// <summary>
/// Everything a model may see at a cutoff: observations at or before it and content changes known at or before it.
/// </summary>
/// <param name="Cutoff">The instant the forecast is made.</param>
/// <param name="Horizon">How far ahead it looks.</param>
/// <param name="History">Priced observations at or before the cutoff, oldest first.</param>
/// <param name="Markers">Content changes verified at or before the cutoff.</param>
/// <param name="HorizonLogReturns">Sorted log price changes over one horizon, taken inside the history.</param>
public record ForecastWindow(
    DateTimeOffset Cutoff,
    ForecastHorizon Horizon,
    ArraySegment<PricePoint> History,
    IReadOnlyList<ForecastMarker> Markers,
    double[] HorizonLogReturns)
{
    public PricePoint Last => History[^1];
}

/// <summary>
/// A model's central estimate. The engine turns it into a range.
/// </summary>
/// <param name="Center">Median estimate in copper.</param>
/// <param name="SpreadFactor">Widens the range; 1 leaves it as observed.</param>
/// <param name="EventAdjusted">True when a content change altered the estimate or the range.</param>
public readonly record struct ModelEstimate(double Center, double SpreadFactor = 1, bool EventAdjusted = false);

/// <summary>
/// Shared forecast mechanics: what a model may see at a cutoff, when history is enough, and how a range is built.
/// Pure: no clock and no IO, so a backtest and a live forecast run the same code.
/// </summary>
public static class ForecastEngine
{
    /// <summary>Observations older than this before the cutoff are not used.</summary>
    public static readonly TimeSpan DataWindow = TimeSpan.FromDays(90);

    /// <summary>Fewer horizon-length price changes than this means no forecast.</summary>
    public const int MinimumHorizonReturns = 24;

    /// <summary>The history must span at least this many horizons.</summary>
    public const int MinimumHorizonsOfHistory = 3;

    /// <summary>
    /// Converts observations to priced points. Observations without a price are dropped, not treated as zero.
    /// A point that stands for a bucket keeps that mark, so it is never scored as a realized price.
    /// </summary>
    /// <param name="observations">Observations ordered by time.</param>
    /// <returns>Priced points ordered by time.</returns>
    public static PricePoint[] Points(IEnumerable<PriceObservation> observations) =>
        [.. observations.Where(observation => observation.PriceCopper is > 0).Select(observation => new PricePoint(observation.ObservedAt, observation.PriceCopper!.Value, observation.Aggregate is not null))];

    /// <summary>How far short of a full horizon a realized observation may be and still count.</summary>
    /// <param name="horizon">The horizon.</param>
    /// <returns>The tolerance.</returns>
    public static TimeSpan Tolerance(ForecastHorizon horizon) => Max(TimeSpan.FromHours(1), horizon.Duration() / 12);

    /// <summary>The latest observation may be this old at the cutoff before the forecast is withheld.</summary>
    /// <param name="horizon">The horizon.</param>
    /// <returns>The limit.</returns>
    public static TimeSpan StaleAfter(ForecastHorizon horizon) =>
        Max(TimeSpan.FromHours(6), Min(TimeSpan.FromHours(48), horizon.Duration() / 2));

    static bool EnoughScanDays(ArraySegment<PricePoint> history)
    {
        var days = 0;
        DateTime? previousDay = null;
        foreach (var point in history)
        {
            var day = point.At.UtcDateTime.Date;
            if (day == previousDay) continue;
            if (++days >= PriceHistoryDepth.MinimumScanDays) return true;
            previousDay = day;
        }
        return false;
    }

    /// <summary>
    /// Builds the window a model may see at the cutoff. Nothing observed or verified after the cutoff gets in.
    /// </summary>
    /// <param name="points">All priced points of the series, oldest first.</param>
    /// <param name="markers">All content changes touching the item.</param>
    /// <param name="cutoff">The instant the forecast is made.</param>
    /// <param name="horizon">How far ahead it looks.</param>
    /// <param name="window">The window, or null when no forecast can be made.</param>
    /// <returns>The reason no forecast can be made, or <see cref="ForecastUnavailableReason.None"/>.</returns>
    public static ForecastUnavailableReason Open(
        PricePoint[] points,
        IReadOnlyList<ForecastMarker> markers,
        DateTimeOffset cutoff,
        ForecastHorizon horizon,
        out ForecastWindow? window)
    {
        window = null;
        var end = UpperBound(points, cutoff);
        var start = UpperBound(points, cutoff - DataWindow - TimeSpan.FromTicks(1));
        if (end - start <= 0)
        {
            return ForecastUnavailableReason.NoObservations;
        }

        var history = new ArraySegment<PricePoint>(points, start, end - start);
        if (cutoff - history[^1].At > StaleAfter(horizon))
        {
            return ForecastUnavailableReason.StaleData;
        }

        // The window is sorted; stop as soon as it covers enough different UTC scan days.
        if (!EnoughScanDays(history))
        {
            return ForecastUnavailableReason.InsufficientHistory;
        }

        var returns = HorizonLogReturns(history, horizon);
        if (returns.Length < MinimumHorizonReturns || history[^1].At - history[0].At < horizon.Duration() * MinimumHorizonsOfHistory)
        {
            return ForecastUnavailableReason.InsufficientHistory;
        }

        window = new(cutoff, horizon, history, [.. markers.Where(marker => marker.KnownAt <= cutoff)], returns);
        return ForecastUnavailableReason.None;
    }

    /// <summary>
    /// Turns a central estimate into a range using the spread of past horizon-length changes around their median.
    /// </summary>
    /// <param name="window">The window the estimate was made in.</param>
    /// <param name="estimate">The model's estimate.</param>
    /// <returns>The range in copper.</returns>
    public static ForecastQuantiles Range(ForecastWindow window, ModelEstimate estimate)
    {
        var median = Statistics.QuantileOfSorted(window.HorizonLogReturns, 0.5);
        var low = (Statistics.QuantileOfSorted(window.HorizonLogReturns, 0.1) - median) * estimate.SpreadFactor;
        var high = (Statistics.QuantileOfSorted(window.HorizonLogReturns, 0.9) - median) * estimate.SpreadFactor;
        return new(
            (long)Math.Round(estimate.Center * Math.Exp(low)),
            (long)Math.Round(estimate.Center),
            (long)Math.Round(estimate.Center * Math.Exp(high)));
    }

    /// <summary>
    /// Finds the price realized one horizon after a cutoff: the latest observation after the cutoff that is no later
    /// than the target and no more than the tolerance before it. An aggregated point is not a realized price: a bucket
    /// median was never observed at that instant, so a target that falls on one counts as missing.
    /// </summary>
    /// <param name="points">All priced points, oldest first.</param>
    /// <param name="cutoff">The cutoff the forecast was made at.</param>
    /// <param name="horizon">The horizon.</param>
    /// <returns>The realized point, or null when nothing was observed close enough to the target or only an aggregate was.</returns>
    public static PricePoint? Realized(PricePoint[] points, DateTimeOffset cutoff, ForecastHorizon horizon)
    {
        var target = cutoff + horizon.Duration();
        var index = UpperBound(points, target) - 1;
        return index >= 0 && !points[index].Aggregated && points[index].At > cutoff && points[index].At >= target - Tolerance(horizon) ? points[index] : null;
    }

    /// <summary>Number of points at or before the instant.</summary>
    /// <param name="points">Points ordered by time.</param>
    /// <param name="instant">The instant.</param>
    /// <returns>The count, which is also the index of the first later point.</returns>
    public static int UpperBound(PricePoint[] points, DateTimeOffset instant)
    {
        var low = 0;
        var high = points.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (points[middle].At <= instant)
            {
                low = middle + 1;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    static double[] HorizonLogReturns(ArraySegment<PricePoint> history, ForecastHorizon horizon)
    {
        var duration = horizon.Duration();
        var tolerance = Tolerance(horizon);
        var lastAt = history[^1].At;
        var returns = new List<double>();
        var later = 0;
        for (var earlier = 0; earlier < history.Count; earlier++)
        {
            var target = history[earlier].At + duration;
            if (target - tolerance > lastAt)
            {
                break;
            }

            while (later + 1 < history.Count && history[later + 1].At <= target)
            {
                later++;
            }

            if (later > earlier && history[later].At >= target - tolerance)
            {
                returns.Add(Math.Log(history[later].Price / history[earlier].Price));
            }
        }

        returns.Sort();
        return [.. returns];
    }

    static TimeSpan Max(TimeSpan left, TimeSpan right) => left > right ? left : right;

    static TimeSpan Min(TimeSpan left, TimeSpan right) => left < right ? left : right;
}
