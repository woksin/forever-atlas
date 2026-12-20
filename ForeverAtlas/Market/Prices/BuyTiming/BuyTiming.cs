using ForeverAtlas.Market.Analytics;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Progression.Catalog;
using Microsoft.Data.Sqlite;

namespace ForeverAtlas.Market.Prices.BuyTiming;

/// <summary>A local weekday (Monday = 0) and hour. The index is null when there were too few priced scans.</summary>
public record BuyTimingCell(int Day, int Hour, decimal? PriceIndex);

/// <summary>Minimum asks relative to this item's median over the past eight weeks. No cells means no hourly history.</summary>
[ReadModel]
public record BuyTiming(string TimeZoneId, BuyTimingCell[] Cells)
{
    const int WindowDays = 56;
    const int DaysPerWeek = 7;
    const int HoursPerDay = 24;
    const int MinimumPricedScans = 3;
    const int MinimumWeeks = 2;
    static readonly TimeSpan _hour = TimeSpan.FromHours(1);

    public static async Task<BuyTiming> BuyTimingForItem(
        MarketKey marketKey, ItemKey itemId, bool isFixture, string timeZoneId, MarketAnalyticsStore analytics, TimeProvider clock,
        CancellationToken cancellationToken)
    {
        var zone = ResolveZone(timeZoneId);
        if (marketKey?.Value is not { Length: > 0 } || itemId is not { Value: > 0 }) return new(zone.Id, []);
        if (!analytics.IsAvailable) return new(zone.Id, []);

        try
        {
            var until = clock.GetUtcNow();
            // The store returns raw scans for retained days (90 by default) and buckets that replace pruned scans.
            var series = await analytics.Read(marketKey, itemId.Value, null, isFixture, until.AddDays(-WindowDays), until, cancellationToken);
            return new(zone.Id, CellsFrom(series, zone));
        }
        catch (SqliteException)
        {
            return new(zone.Id, []);
        }
    }

    internal static BuyTimingCell[] Grid(IEnumerable<AnalyticalPoint> points, IEnumerable<AnalyticalBucket> buckets, TimeZoneInfo timeZone)
    {
        var raw = points.Where(point => point.MinAskCopper is > 0)
            .Select(point => new Sample(TimeZoneInfo.ConvertTime(point.ObservedAt, timeZone).DateTime, point.MinAskCopper!.Value, 1));
        // An hourly median represents its priced scans; a daily median cannot describe an hour.
        var hourly = buckets.Where(bucket => bucket.Resolution == _hour && bucket.MedianCopper is > 0 && bucket.Priced > 0)
            .Select(bucket => new Sample(TimeZoneInfo.ConvertTime(bucket.Start, timeZone).DateTime, bucket.MedianCopper!.Value, bucket.Priced));
        var samples = raw.Concat(hourly).ToArray();
        decimal? median = samples.Length == 0 ? null : Median(samples);
        var byHour = samples.ToLookup(sample => ((DaysPerWeek + (int)sample.LocalTime.DayOfWeek - 1) % DaysPerWeek, sample.LocalTime.Hour));
        return [.. from day in Enumerable.Range(0, DaysPerWeek)
                   from hour in Enumerable.Range(0, HoursPerDay)
                   let cell = byHour[(day, hour)]
                   select new BuyTimingCell(day, hour, HasEvidence(cell) ? Median(cell) / median : null)];
    }

    static TimeZoneInfo ResolveZone(string timeZoneId) =>
        timeZoneId is { Length: > 0 and <= 128 } && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var found)
            ? found : TimeZoneInfo.Utc;

    static BuyTimingCell[] CellsFrom(AnalyticalSeries series, TimeZoneInfo zone)
    {
        var points = series.Raw.Where(point => CanUse(point.ProviderId)).ToArray();
        var buckets = series.Buckets.Where(bucket => bucket.Resolution == _hour && CanUse(bucket.ProviderId)).ToArray();
        return points.Length == 0 && buckets.Length == 0 ? [] : Grid(points, buckets, zone);
    }

    // Within a single weekday/hour, separate local dates necessarily belong to separate weeks.
    static bool HasEvidence(IEnumerable<Sample> cell) => cell.Sum(sample => (long)sample.Count) >= MinimumPricedScans &&
        cell.Select(sample => sample.LocalTime.Date).Distinct().Take(MinimumWeeks).Count() == MinimumWeeks;

    static decimal Median(IEnumerable<Sample> samples)
    {
        var sorted = samples.OrderBy(sample => sample.Copper).ToArray();
        var count = sorted.Sum(sample => (long)sample.Count);
        var lower = CopperAt(sorted, (count - 1) / 2);
        var upper = CopperAt(sorted, count / 2);
        return ((decimal)lower + upper) / 2;
    }

    static long CopperAt(Sample[] sorted, long index)
    {
        foreach (var sample in sorted)
        {
            if (index < sample.Count) return sample.Copper;
            index -= sample.Count;
        }
        throw new ArgumentOutOfRangeException(nameof(index));
    }

    static bool CanUse(ProviderId provider) => SourceRights.CanPersist(provider, SourceCapabilities.DerivedPersistence);

    sealed record Sample(DateTime LocalTime, long Copper, int Count);
}
