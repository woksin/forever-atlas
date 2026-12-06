using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers.Auctionator;

namespace ForeverAtlas.Market.ScanCoach.Checklist;

internal sealed record DatedScan(ProviderId Provider, DateTimeOffset At, PricePoint[] Prices)
{
    internal bool IsScanDay => Provider.Value == AuctionatorScanProvider.Id;

    // An Auctionator scan day is approximate; give it a day of uncertainty rather than claiming an exact time.
    internal bool MayBeWithin(ScanCadence cadence) =>
        cadence.Now - At <= (IsScanDay ? cadence.Interval.Add(TimeSpan.FromDays(1)) : cadence.Interval);

    internal static DatedScan? From(AuctionSourceObservation source, DateTimeOffset now)
    {
        var priced = (source.Window ?? []).Where(point => !point.IsInferred && IsDated(point.ObservedAt, now) &&
            point.MedianCopper is > 0 and <= VendorFloorQuote.MaxSafeCopper).ToArray();
        // An inferred observation time is only an upper bound. Older priced points can still prove dates;
        // undated imports contribute no median to the stored history.
        var at = LatestDatedAt(source, priced, now);
        return at is { } datedAt
            ? new(source.ProviderId, datedAt, [.. priced.Where(point => point.ObservedAt <= datedAt && datedAt - point.ObservedAt <= ItemPrice.Horizon)])
            : null;
    }

    internal (PriceHistoryDepth Depth, long? Unit) Price()
    {
        var depth = PriceHistoryDepth.From(Prices.Select(point => point.ObservedAt));
        // An observation without a price cannot turn an older mark into a price for that scan.
        var unit = depth.IsWarmingUp || !Prices.Any(point => point.ObservedAt == At)
            ? null : RobustStatistics.Median(Prices.Select(point => point.MedianCopper!.Value), PriceHistoryDepth.MinimumScans);
        return (depth, unit);
    }

    static DateTimeOffset? LatestDatedAt(AuctionSourceObservation source, PricePoint[] priced, DateTimeOffset now) =>
        source.FactType is FactTypes.Observed or FactTypes.Fixture && IsDated(source.ObservedAt, now)
            ? source.ObservedAt : priced.MaxBy(point => point.ObservedAt)?.ObservedAt;

    static bool IsDated(DateTimeOffset at, DateTimeOffset now) => at > DateTimeOffset.UnixEpoch && at <= now;
}
