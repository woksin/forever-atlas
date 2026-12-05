namespace ForeverAtlas.Economy.Pricing;

/// <summary>Depth of dated, priced market evidence. Days is the inclusive UTC span, not the number of days with scans.</summary>
public record PriceHistoryDepth(int Scans, int Days, bool IsWarmingUp)
{
    // A burst of scans on one day does not warm up a new market.
    public const int MinimumScans = 3;
    public const int MinimumScanDays = 3;

    internal static readonly PriceHistoryDepth Empty = new(0, 0, true);

    internal static PriceHistoryDepth From(IEnumerable<DateTimeOffset> instants) =>
        From(instants.Distinct().Select(at => new PriceScanDay(at, 1)));

    internal static PriceHistoryDepth From(IEnumerable<PriceScanDay> evidence)
    {
        var days = evidence.Where(scan => scan.Count > 0).GroupBy(scan => scan.At.UtcDateTime.Date)
            .ToDictionary(day => day.Key, day => day.Sum(scan => scan.Count));
        if (days.Count == 0) return Empty;

        var scans = days.Values.Sum();
        return new(scans, (days.Keys.Max() - days.Keys.Min()).Days + 1, scans < MinimumScans || days.Count < MinimumScanDays);
    }
}

/// <summary>One scan, or the priced scan count of an already-aggregated UTC bucket.</summary>
internal readonly record struct PriceScanDay(DateTimeOffset At, int Count);
