namespace ForeverAtlas.Market.Providers;

/// <summary>
/// Discovers the markets a provider covers. Market keys and house identifiers are never hard-coded.
/// </summary>
public interface IMarketDiscovery : IMarketProvider
{
    Task<ProviderResult<IReadOnlyList<DiscoveredMarket>>> DiscoverMarkets(DateTimeOffset now, CancellationToken cancellationToken);
}
