namespace ForeverAtlas.Forecasting.Baselines;

public static class Statistics
{
    /// <summary>
    /// Linear-interpolated quantile of values that are already sorted ascending.
    /// </summary>
    /// <param name="sorted">Sorted values; must not be empty.</param>
    /// <param name="quantile">Quantile in [0, 1].</param>
    /// <returns>The quantile value.</returns>
    public static double QuantileOfSorted(IReadOnlyList<double> sorted, double quantile)
    {
        var position = quantile * (sorted.Count - 1);
        var below = (int)Math.Floor(position);
        var above = Math.Min(below + 1, sorted.Count - 1);
        return sorted[below] + ((sorted[above] - sorted[below]) * (position - below));
    }

    public static double Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToArray();
        return QuantileOfSorted(sorted, 0.5);
    }
}
