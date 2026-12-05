using System.Globalization;
using Cratis.Chronicle.Events;
using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Opportunities.Sources;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Sources.WorkspaceScans;

namespace ForeverAtlas.Market.Opportunities.Ingest;

/// <summary>Converts dated, workspace-owned unit asks to MR-M1 research books, without inventing depth or variant evidence.</summary>
internal static class OwnScanBooks
{
    const long MaxUnitCopper = 100_000_000_000;
    static readonly TimeSpan _researchLifetime = TimeSpan.FromHours(24);

    internal static IEnumerable<OrderBookObservation> From(AuctionScanImportedIntoWorkspace imported, EventContext context)
    {
        var scan = imported.Observation;
        if (imported.WorkspaceId is null || imported.WorkspaceId.Value == Guid.Empty ||
            !IsCanonicalMarket(scan.MarketKey) || scan.ItemId <= 0 || scan.ProviderId is null || scan.Snapshots is null ||
            !Guid.TryParse(context.EventSourceId.Value, out var stream) ||
            stream != WorkspaceScanItemId.For(imported.WorkspaceId, scan.MarketKey, scan.ItemId).Value ||
            scan.IsFixture || !OwnScanSources.Includes(scan.ProviderId, false, false) ||
            !SourceRights.CanPersist(scan.ProviderId, SourceCapabilities.ItemSummary) ||
            scan.FactType != FactTypes.Observed || scan.RetrievedAt > context.Occurred.AddMinutes(10) ||
            string.IsNullOrWhiteSpace(scan.SchemaVersion) || string.IsNullOrWhiteSpace(scan.ProviderMarketKey))
            yield break;

        var item = MarketItemId.For(scan.MarketKey, scan.ItemId);
        foreach (var snapshot in scan.Snapshots)
        {
            if (snapshot is null || !IsDatedAsk(scan.RetrievedAt, snapshot)) continue;

            var id = MarketIdentifier.For("opportunity-scan", scan.ProviderId.Value, scan.MarketKey.Value, item.Value.ToString("D"),
                scan.ProviderMarketKey, scan.SchemaVersion, snapshot.ObservedAt.UtcTicks.ToString(CultureInfo.InvariantCulture),
                NumberOrUnknown(snapshot.MinAskCopper), NumberOrUnknown(snapshot.MedianAskCopper), NumberOrUnknown(snapshot.Quantity));
            var evidence = new BookEvidence(scan.ProviderId, id.ToString("D"), "unknown", snapshot.ObservedAt, scan.RetrievedAt,
                snapshot.ObservedAt + _researchLifetime);
            yield return new RawOrderBook(scan.MarketKey, item, evidence, BookCoverage.SummaryOnly, LotExecutionMode.Unknown,
                IdentityAndTradabilityVerified: false, Levels: null, Lots: null, SummaryLowestUnitCopper: snapshot.MinAskCopper,
                SummaryMedianUnitCopper: snapshot.MedianAskCopper, SummaryQuantity: snapshot.Quantity).Normalize();
        }
    }

    static bool IsDatedAsk(DateTimeOffset retrievedAt, ObservedSnapshot snapshot) =>
        snapshot.ObservedAt > DateTimeOffset.UnixEpoch && snapshot.ObservedAt <= retrievedAt &&
        snapshot.ObservedAt <= DateTimeOffset.MaxValue - _researchLifetime &&
        snapshot.Depth is null && snapshot.MinAskCopper is > 0 and <= MaxUnitCopper &&
        (snapshot.MedianAskCopper is null or (> 0 and <= MaxUnitCopper)) && !(snapshot.MedianAskCopper < snapshot.MinAskCopper) &&
        snapshot.Quantity is not <= 0 && snapshot.Listings is not <= 0 && !(snapshot.Quantity < snapshot.Listings);

    static bool IsCanonicalMarket(MarketKey market)
    {
        if (market?.Value is not { Length: > 0 } key) return false;
        var parts = key.Split('/');
        return parts.Length == 3 && parts[1] != "demo" && parts.All(part => !string.IsNullOrWhiteSpace(part) && !part.Any(char.IsControl)) &&
            market == MarketKey.For(parts[0], parts[1], parts[2]);
    }

    static string NumberOrUnknown(long? value) => value?.ToString(CultureInfo.InvariantCulture) ?? "";
}
