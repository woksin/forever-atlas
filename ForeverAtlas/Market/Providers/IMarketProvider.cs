namespace ForeverAtlas.Market.Providers;

/// <summary>
/// A market data source. Capabilities are separate interfaces: a provider implements only what it can honestly do.
/// </summary>
public interface IMarketProvider
{
    SourceDescriptor Descriptor { get; }
}
