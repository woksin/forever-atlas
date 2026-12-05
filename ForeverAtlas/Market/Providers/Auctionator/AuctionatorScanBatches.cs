namespace ForeverAtlas.Market.Providers.Auctionator;

/// <summary>
/// Builds the provider batch for one realm and faction key the player mapped to a market scope.
/// </summary>
public static class AuctionatorScanBatches
{
    public static AuctionatorMarketBatch For(
        AuctionatorMarketTable table,
        MarketScope scope,
        string schemaVersion,
        bool scanDaysDeterminable,
        DateTimeOffset fileTime,
        DateTimeOffset retrievedAt)
    {
        var datedByFileTime = new HashSet<int>();
        var items = new List<ItemSnapshots>(table.Rows.Count);
        foreach (var row in table.Rows)
        {
            var time = AuctionatorScanTime.Resolve(row.ScanDay, scanDaysDeterminable, fileTime);
            if (!time.FromScanDay)
            {
                datedByFileTime.Add(row.ItemId);
            }

            // The addon stores no item name or category here, and neither a median, a listing count nor a quantity is taken from it.
            items.Add(new(row.ItemId, string.Empty, string.Empty, [new(time.ObservedAt, row.MinBuyoutCopper, null, null, null, null)]));
        }

        var market = new DiscoveredMarket(table.ProviderMarketKey, scope, $"{scope.Region} · {scope.Ruleset} · {scope.House}");
        return new(new(market, retrievedAt, schemaVersion, items), datedByFileTime);
    }

    /// <summary>
    /// The evidence type of one imported item: observed when its scan day dated it, inferred when only the file time is known.
    /// </summary>
    public static string FactTypeOf(AuctionatorMarketBatch batch, ItemSnapshots item) =>
        batch.ItemsDatedByFileTime.Contains(item.ItemId) ? FactTypes.Inferred : FactTypes.Observed;
}

/// <summary>
/// A batch and the items in it whose observation time is the file time rather than a scan day.
/// </summary>
public record AuctionatorMarketBatch(MarketBatch Batch, IReadOnlySet<int> ItemsDatedByFileTime);
