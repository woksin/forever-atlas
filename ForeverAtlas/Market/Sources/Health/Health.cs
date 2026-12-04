namespace ForeverAtlas.Market.Sources.Health;

/// <summary>
/// Health and freshness of one provider's feed for one market scope: when it last worked, what it last delivered and why it last failed.
/// A failure before any market was known is recorded against an empty market key.
/// </summary>
[ReadModel]
public record SourceHealth(
    MarketSourceId Id,
    ProviderId ProviderId,
    MarketKey MarketKey,
    string? Region,
    string? Ruleset,
    string? House,
    string ProviderMarketKey,
    string? SchemaVersion,
    bool IsFixture,
    DateTimeOffset LastAttemptAt,
    DateTimeOffset? LastSuccessAt,
    DateTimeOffset? LastDataAt,
    int? ItemCount,
    int? SnapshotCount,
    int? ItemsWithoutAsk,
    int? RejectedRows,
    DateTimeOffset? LastFailureAt,
    string? LastFailureClass,
    string? LastFailureReason,
    int ConsecutiveFailures)
{
    public static ISubject<IEnumerable<SourceHealth>> AllSourceHealth(IReadModels rm) =>
        rm.Observe<SourceHealth>(health => true);

    public static SourceHealth Reduce(MarketBatchIngested ingested, SourceHealth? current, EventContext context) => new(
        new(Guid.Parse(context.EventSourceId.Value)),
        ingested.ProviderId,
        ingested.MarketKey,
        ingested.Region,
        ingested.Ruleset,
        ingested.House,
        ingested.ProviderMarketKey,
        ingested.SchemaVersion,
        ingested.IsFixture,
        ingested.RetrievedAt,
        ingested.RetrievedAt,
        ingested.LatestObservedAt ?? current?.LastDataAt,
        ingested.ItemCount,
        ingested.SnapshotCount,
        ingested.ItemsWithoutAsk,
        ingested.RejectedRows,
        current?.LastFailureAt,
        current?.LastFailureClass,
        current?.LastFailureReason,
        0);

    public static SourceHealth Reduce(MarketRefreshFailed failed, SourceHealth? current, EventContext context) => current is null
        ? new(
            new(Guid.Parse(context.EventSourceId.Value)), failed.ProviderId, failed.MarketKey, null, null, null, failed.ProviderMarketKey, null, false,
            failed.AttemptedAt, null, null, null, null, null, null, failed.AttemptedAt, failed.FailureClass, failed.Reason, 1)
        : current with
        {
            LastAttemptAt = failed.AttemptedAt,
            LastFailureAt = failed.AttemptedAt,
            LastFailureClass = failed.FailureClass,
            LastFailureReason = failed.Reason,
            ConsecutiveFailures = current.ConsecutiveFailures + 1
        };
}
