namespace ForeverAtlas.Market.Providers;

/// <summary>
/// A market a provider reports, mapped to the canonical scope. The provider's own key is kept for provenance only.
/// </summary>
public record DiscoveredMarket(string ProviderMarketKey, MarketScope Scope, string DisplayName);

/// <summary>
/// One normalized retrieval of a market: every item with the snapshots the provider returned.
/// </summary>
public record MarketBatch(
    DiscoveredMarket Market,
    DateTimeOffset RetrievedAt,
    string SchemaVersion,
    IReadOnlyList<ItemSnapshots> Items)
{
    internal int RejectedProviderRows { get; init; }
}

public record ItemSnapshots(int ItemId, string Name, string Category, IReadOnlyList<ObservedSnapshot> Snapshots);
