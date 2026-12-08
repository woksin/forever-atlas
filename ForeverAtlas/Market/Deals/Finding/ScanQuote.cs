using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Prices;
using ForeverAtlas.Market.Prices.Current;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Sources.Preferences;

namespace ForeverAtlas.Market.Deals.Finding;

/// <summary>
/// What one of the player's own scan sources last observed for an item, with the typical price of the same source
/// before that observation. The typical price is the median of the earlier snapshot prices in the source's retained
/// seven-day window, so the observation being judged never dilutes its own baseline.
/// </summary>
internal record ScanQuote(
    int ItemId, long AskCopper, long? UnitsListed, DateTimeOffset ObservedAt, string Source, string FactType, bool IsFixture,
    bool IsStale, long? TypicalCopper, int SampleCount, string Confidence)
{
    internal PriceHistoryDepth? HistoryDepth { get; init; }

    internal static ScanQuote? From(int itemId, AuctionSourceObservation[]? sources, PriceSourceRule[]? order, bool demoWorkspace, DateTimeOffset now, TimeSpan maxAge)
    {
        var chosen = ChooseSource(sources ?? [], order, demoWorkspace, now, maxAge);
        if (chosen is null)
        {
            return null;
        }

        var earlier = EarlierPrices(chosen);
        var depth = PriceHistoryDepth.From(earlier.Select(point => point.ObservedAt));
        return new(
            itemId, chosen.MinAskCopper!.Value, chosen.Quantity, chosen.ObservedAt, chosen.ProviderId.Value, chosen.FactType,
            chosen.IsFixture, IsStaleAt(chosen, now, maxAge), TypicalPrice(earlier, depth), depth.Scans,
            ItemPrice.ConfidenceOf(chosen.MinAskCopper, depth.Scans, chosen.Quantity)) { HistoryDepth = depth };
    }

    static AuctionSourceObservation? ChooseSource(
        AuctionSourceObservation[] sources, PriceSourceRule[]? order, bool demoWorkspace, DateTimeOffset now, TimeSpan maxAge)
    {
        var own = sources.Where(source => OwnScanSources.Includes(source.ProviderId, source.IsFixture, demoWorkspace)
            && source.MinAskCopper is > 0 and <= VendorFloorQuote.MaxSafeCopper && source.Quantity is null or > 0
            && source.ObservedAt > DateTimeOffset.UnixEpoch && source.ObservedAt <= now).ToArray();
        // Rank eligible fresh scans first. The stale fallback is counted even when the workspace hides it.
        var ranked = order is null
            ? own.OrderBy(source => source.IsFixture).ThenByDescending(source => source.ObservedAt)
            : order.SelectMany(rule => own.Where(source => source.ProviderId == rule.ProviderId
                && now - source.ObservedAt <= TimeSpan.FromHours(rule.MaxAgeHours)));
        return ranked.OrderBy(source => IsStaleAt(source, now, maxAge)).FirstOrDefault();
    }

    internal static long? TypicalPrice(AuctionSourceObservation source)
    {
        var earlier = EarlierPrices(source);
        return TypicalPrice(earlier, PriceHistoryDepth.From(earlier.Select(point => point.ObservedAt)));
    }

    static long? TypicalPrice(PricePoint[] earlier, PriceHistoryDepth depth) => depth.IsWarmingUp ? null : RobustStatistics.Median(
        earlier.Select(point => point.MedianCopper!.Value).ToArray(), RobustStatistics.MinimumSamplesForReference);

    static PricePoint[] EarlierPrices(AuctionSourceObservation chosen) =>
        (chosen.Window ?? []).Where(point => point.ObservedAt < chosen.ObservedAt
                && chosen.ObservedAt - point.ObservedAt <= ItemPrice.Horizon
                && point.MedianCopper is > 0 and <= VendorFloorQuote.MaxSafeCopper)
            .ToArray();

    // An inferred time is the latest the scan can have happened, so it is never treated as fresh.
    static bool IsStaleAt(AuctionSourceObservation source, DateTimeOffset now, TimeSpan maxAge) =>
        source.FactType == FactTypes.Inferred || now - source.ObservedAt > maxAge;

    internal DealEvidence Evidence() => new(Source, FactType, ObservedAt, IsStale, IsFixture, SampleCount, Confidence, UnitsListed) { HistoryDepth = HistoryDepth };
}
