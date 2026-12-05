using ForeverAtlas.Market.Providers;

namespace ForeverAtlas.Market.Sources.Refreshing;

/// <summary>
/// Turns one validated provider batch into facts: one observation event per item and one batch event for the source.
/// </summary>
public static class MarketBatchTranslation
{
    /// <param name="source">The registered source the batch came from.</param>
    /// <param name="validated">The batch after untrusted rows were dropped.</param>
    /// <param name="factTypeOf">Evidence type per item, for a source whose items differ in it. Defaults to the source's own.</param>
    public static IEnumerable<EventForEventSourceId> Translate(SourceDescriptor source, ValidatedBatch validated, Func<ItemSnapshots, string>? factTypeOf = null)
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
                    factTypeOf?.Invoke(item) ?? source.FactType,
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
