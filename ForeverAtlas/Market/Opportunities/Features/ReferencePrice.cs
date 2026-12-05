using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Prices;

namespace ForeverAtlas.Market.Opportunities.Features;

internal sealed record ReferenceBaseline(long? UnitCopper, int Observations, int DistinctDays, bool WarmingUp,
    int OccupiedHours, string Confidence, double? VolatilityPercent);

internal static class ReferencePrice
{
    internal static ReferenceBaseline Calculate(IEnumerable<FeatureBook> history, FeatureBook anchor, FeatureParameters parameters)
    {
        var before = UtcHour(anchor.At);
        var eligible = history.Where(book => book.SameSeries(anchor) &&
                book.At >= anchor.At.AddDays(-parameters.BaselineDays) && book.At < before)
            .Select(book => (book.At, Copper: Sample(book, anchor, parameters.LowerBookUnits)))
            .Where(sample => sample.Copper > 0).ToArray();
        var days = eligible.Select(sample => sample.At.UtcDateTime.Date).Distinct().Count();
        var depth = PriceHistoryDepth.From(eligible.Select(sample => sample.At));
        var hourly = eligible.GroupBy(sample => UtcHour(sample.At)).OrderBy(hour => hour.Key)
            .Select(hour => (hour.Key, Copper: RobustStatistics.Median(hour.Select(sample => sample.Copper!.Value))!.Value)).ToArray();
        var prices = hourly.Select(hour => hour.Copper).ToArray();
        var reference = depth.IsWarmingUp ? null : RobustStatistics.Median(prices);
        var confidence = reference is null ? ConfidenceClasses.None : (prices.Length, days) switch
        {
            (>= 48, >= 7) => ConfidenceClasses.High,
            (>= 24, >= 3) => ConfidenceClasses.Medium,
            _ => ConfidenceClasses.Low
        };
        // Only adjacent occupied hours contribute hourly returns; an unobserved interval is not a flat price.
        var returns = hourly.SelectMany((hour, index) => index > 0 && hour.Key - hourly[index - 1].Key > TimeSpan.FromHours(1)
            ? new long[] { 0, hour.Copper } : new[] { hour.Copper }).ToArray();
        return new(reference, depth.Scans, days, depth.IsWarmingUp, prices.Length, confidence,
            depth.IsWarmingUp ? null : RobustStatistics.VolatilityPercent(returns));
    }

    static long? Sample(FeatureBook book, FeatureBook anchor, int units)
    {
        if (anchor.IsSummary)
            return anchor.Summary.Median.HasValue ? book.Summary.Median : book.Summary.Lowest;
        return book.IsComplete ? LowerBook(book, units) : null;
    }

    static long? LowerBook(FeatureBook book, int units)
    {
        if (book.TotalDepth < units) return null;

        // Select the middle positions in the cheapest configured units without expanding levels or splitting a buyout.
        var lower = AtPosition(book, (units + 1L) / 2);
        var upper = AtPosition(book, (units / 2L) + 1);
        return (long)decimal.Floor(lower + ((upper - lower) / 2));
    }

    static decimal AtPosition(FeatureBook book, long position)
    {
        foreach (var row in book.Rows)
        {
            if (position <= row.Units) return row.UnitCopper;
            position -= row.Units;
        }
        throw new InvalidOperationException("Position outside observed depth.");
    }

    static DateTimeOffset UtcHour(DateTimeOffset at) => new(at.UtcDateTime.Date.AddHours(at.UtcDateTime.Hour));
}
