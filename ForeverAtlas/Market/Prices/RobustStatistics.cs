using ForeverAtlas.Economy.Pricing;

namespace ForeverAtlas.Market.Prices;

/// <summary>
/// Outlier-resistant statistics over observed asks. Every function returns null when there is too little evidence,
/// so a missing statistic is shown as unknown rather than as zero.
/// </summary>
public static class RobustStatistics
{
    /// <summary>Fewest observations a reference median is computed from.</summary>
    public const int MinimumSamplesForReference = PriceHistoryDepth.MinimumScans;

    /// <summary>Fewest returns a volatility is computed from.</summary>
    public const int MinimumReturnsForVolatility = 8;

    // Scales a median absolute deviation to a standard deviation for normally distributed data.
    const double MadToSigma = 1.4826;

    public static long? Median(IEnumerable<long> values, int minimumSamples = 1)
    {
        var sorted = values.Order().ToArray();
        if (sorted.Length < Math.Max(1, minimumSamples))
        {
            return null;
        }

        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1
            ? sorted[middle]
            : sorted[middle - 1] + ((sorted[middle] - sorted[middle - 1]) / 2);
    }

    /// <summary>
    /// Robust volatility: the scaled median absolute deviation of log returns between consecutive observations, in percent.
    /// </summary>
    public static double? VolatilityPercent(IReadOnlyList<long> prices)
    {
        var returns = new List<double>(prices.Count);
        for (var index = 1; index < prices.Count; index++)
        {
            if (prices[index] > 0 && prices[index - 1] > 0)
            {
                returns.Add(Math.Log((double)prices[index] / prices[index - 1]));
            }
        }

        if (returns.Count < MinimumReturnsForVolatility)
        {
            return null;
        }

        var center = MedianOf(returns);
        var deviation = MedianOf([.. returns.Select(value => Math.Abs(value - center))]);
        return Math.Round(deviation * MadToSigma * 100, 2);
    }

    /// <summary>Percent change from <paramref name="earlier"/> to <paramref name="latest"/>; null when either is unknown.</summary>
    public static double? ChangePercent(long? earlier, long? latest) =>
        earlier is > 0 && latest is > 0 ? Math.Round(((double)latest.Value - earlier.Value) / earlier.Value * 100, 2) : null;

    static double MedianOf(List<double> values)
    {
        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }
}
