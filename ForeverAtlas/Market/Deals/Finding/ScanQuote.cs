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
    internal static ScanQuote? From(ItemSourceObservations row, PriceSourceRule[]? order, bool demoWorkspace, DateTimeOffset now, TimeSpan maxAge)
    {
        var own = row.Sources.Where(source => OwnScanSources.Includes(source.ProviderId, source.IsFixture, demoWorkspace)
            && source.MinAskCopper is > 0 && source.Quantity is null or > 0 && source.ObservedAt <= now).ToArray();
        // A custom source order (ADR 0118) ranks the scans; without one the newest scan speaks for the item.
        var chosen = order is null
            ? own.MaxBy(source => source.ObservedAt)
            : order.Select(rule => own.FirstOrDefault(source =>
                source.ProviderId == rule.ProviderId && now - source.ObservedAt <= TimeSpan.FromHours(rule.MaxAgeHours)))
                .FirstOrDefault(source => source is not null);
        if (chosen is null)
        {
            return null;
        }

        var earlier = chosen.Window.Where(point => point.ObservedAt < chosen.ObservedAt && point.MedianCopper is > 0)
            .Select(point => point.MedianCopper!.Value).ToArray();
        // An inferred time is the latest the scan can have happened, so it is never treated as fresh.
        var stale = chosen.FactType == FactTypes.Inferred || now - chosen.ObservedAt > maxAge;
        return new(
            row.ItemId, chosen.MinAskCopper!.Value, chosen.Quantity, chosen.ObservedAt, chosen.ProviderId.Value, chosen.FactType,
            chosen.IsFixture, stale, RobustStatistics.Median(earlier, RobustStatistics.MinimumSamplesForReference), earlier.Length,
            ItemPrice.ConfidenceOf(chosen.MinAskCopper, earlier.Length, chosen.Quantity));
    }

    internal DealEvidence Evidence() => new(Source, FactType, ObservedAt, IsStale, IsFixture, SampleCount, Confidence, UnitsListed);
}
