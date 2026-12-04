using ForeverAtlas.Market.Providers;

namespace ForeverAtlas.Market.Sources.Refreshing;

/// <summary>
/// Turns one validated provider batch into facts: one observation event per item and one batch event for the source.
/// </summary>
public static class MarketBatchTranslation
{
    public static IEnumerable<EventForEventSourceId> Translate(SourceDescriptor source, ValidatedBatch validated)
    {
        var batch = validated.Batch;
        var scope = batch.Market.Scope;
        var marketKey = scope.Key;

        foreach (var item in batch.Items)
        {
            yield return new(
                MarketItemId.For(marketKey, item.ItemId),
                new MarketSnapshotsObserved(
                    marketKey,
                    item.ItemId,
                    item.Name,
                    ItemCategories.Normalize(item.Category),
                    source.Id,
                    batch.Market.ProviderMarketKey,
                    batch.SchemaVersion,
                    source.FactType,
                    batch.RetrievedAt,
                    source.IsFixture,
                    item.Snapshots));
        }

        var latest = batch.Items.Select(item => item.Snapshots.MaxBy(snapshot => snapshot.ObservedAt)!).ToArray();
        yield return new(
            MarketSourceId.For(source.Id, marketKey),
            new MarketBatchIngested(
                source.Id,
                marketKey,
                scope.Region,
                scope.Ruleset,
                scope.House,
                batch.Market.ProviderMarketKey,
                batch.SchemaVersion,
                batch.RetrievedAt,
                latest.Length == 0 ? null : latest.Max(snapshot => snapshot.ObservedAt),
                batch.Items.Count,
                batch.Items.Sum(item => item.Snapshots.Count),
                latest.Count(snapshot => snapshot.MinAskCopper is null),
                validated.RejectedRows,
                source.IsFixture));
    }
}
