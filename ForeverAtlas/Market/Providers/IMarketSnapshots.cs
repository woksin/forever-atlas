namespace ForeverAtlas.Market.Providers;

/// <summary>
/// Retrieves normalized item snapshots for one discovered market.
/// </summary>
public interface IMarketSnapshots : IMarketProvider
{
    Task<ProviderResult<MarketBatch>> FetchSnapshots(DiscoveredMarket market, DateTimeOffset now, CancellationToken cancellationToken);
}
