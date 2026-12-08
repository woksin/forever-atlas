using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market;

/// <summary>
/// One provider retrieval for one item in one market scope. Carries one or more timestamped snapshots:
/// a screener refresh carries one, a history retrieval carries a series.
/// </summary>
[OwnedBy(EventOwnership.SharedMarket)]
[EventType("market-snapshots-observed")]
public record MarketSnapshotsObserved(
    MarketKey MarketKey,
    int ItemId,
    string ItemName,
    string Category,
    ProviderId ProviderId,
    string ProviderMarketKey,
    string SchemaVersion,
    string FactType,
    DateTimeOffset RetrievedAt,
    bool IsFixture,
    IEnumerable<ObservedSnapshot> Snapshots);

/// <summary>
/// What a provider reported for an item at one instant. Null means the provider did not report the value; it never means zero.
/// A snapshot with zero listings has a null ask.
/// </summary>
public record ObservedSnapshot(
    DateTimeOffset ObservedAt,
    long? MinAskCopper,
    long? MedianAskCopper,
    int? Listings,
    long? Quantity,
    IEnumerable<DepthLevel>? Depth)
{
    // The largest individual buyout stack at the reported minimum, where available. Not total quantity or depth.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public long? MinimumAskStackQuantity { get; init; }
}

/// <summary>
/// One price level of the ask side of the book: the units offered at one unit price.
/// </summary>
public record DepthLevel(long UnitPriceCopper, long Quantity, int Listings);

[OwnedBy(EventOwnership.SharedMarket)]
[EventType("market-batch-ingested")]
public record MarketBatchIngested(
    ProviderId ProviderId,
    MarketKey MarketKey,
    string Region,
    string Ruleset,
    string House,
    string ProviderMarketKey,
    string SchemaVersion,
    DateTimeOffset RetrievedAt,
    DateTimeOffset? LatestObservedAt,
    int ItemCount,
    int SnapshotCount,
    int ItemsWithoutAsk,
    int RejectedRows,
    bool IsFixture);

[OwnedBy(EventOwnership.SharedMarket)]
[EventType("market-refresh-failed")]
public record MarketRefreshFailed(
    ProviderId ProviderId,
    MarketKey MarketKey,
    string ProviderMarketKey,
    string FailureClass,
    string Reason,
    DateTimeOffset AttemptedAt);
