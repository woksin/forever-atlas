using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Prices.SourceObservations;

namespace ForeverAtlas.Market.ScanCoach.Checklist;

internal sealed record ChecklistRows(IReadOnlyDictionary<int, AuctionSourceObservation[]> Scans, ChecklistStock Stock, IReadOnlySet<int> Watched)
{
    internal ScanChecklistItem[] Due(DateTimeOffset now, TimeSpan cadence, bool fixture)
    {
        var stock = Stock.At(now);
        var threshold = new ScanCadence(now, cadence, fixture);
        return [.. Watched.Union(stock.Keys).Select(itemId => Describe(itemId, stock.GetValueOrDefault(itemId), threshold))
            .OfType<ScanChecklistItem>().OrderByDescending(row => row.ValueAtStakeCopper)
            .ThenBy(row => row.LastScanAt is null).ThenBy(row => row.LastScanAt).ThenBy(row => row.ItemId)];
    }

    ScanChecklistItem? Describe(int itemId, ChecklistHolding? holding, ScanCadence cadence)
    {
        var scans = (Scans.GetValueOrDefault(itemId) ?? []).Where(source => source.IsFixture == cadence.Fixture &&
                OwnScanSources.Includes(source.ProviderId, source.IsFixture, cadence.Fixture))
            .Select(source => DatedScan.From(source, cadence.Now)).OfType<DatedScan>().ToArray();
        if (scans.Any(scan => scan.MayBeWithin(cadence))) return null;

        var latest = scans.OrderByDescending(scan => scan.At).ThenBy(scan => scan.Provider.Value, StringComparer.Ordinal).FirstOrDefault();
        var (depth, unit) = latest?.Price() ?? (PriceHistoryDepth.Empty, null);
        return new(itemId, Watched.Contains(itemId), holding is not null, latest?.At, latest?.Provider.Value, latest?.IsScanDay == true,
            depth, holding?.PricedQuantity, holding?.OldestPricedAt, SupportedValue(holding?.PricedQuantity, unit));
    }

    static long? SupportedValue(long? quantity, long? unit) => quantity is > 0 && unit is > 0 &&
        quantity.Value <= VendorFloorQuote.MaxSafeCopper / unit.Value ? quantity * unit : null;
}

internal sealed record ScanCadence(DateTimeOffset Now, TimeSpan Interval, bool Fixture);
