using ForeverAtlas.Market.Sources.Refreshing;

namespace ForeverAtlas.Market.Providers;

/// <summary>
/// The sources the application knows about, including the ones that are disabled or have no adapter yet.
/// </summary>
public class MarketProviderRegistry(IEnumerable<IMarketProvider> providers)
{
    readonly IReadOnlyList<IMarketProvider> _providers = [.. providers];

    internal MarketProviderRegistry(IEnumerable<IMarketProvider> providers, RefreshAllowance allowance) : this(providers) =>
        Allowance = allowance;

    internal RefreshAllowance? Allowance { get; }

    public IReadOnlyList<SourceDescriptor> Descriptors => [.. _providers.Select(provider => provider.Descriptor)];

    public IMarketProvider? Find(ProviderId id) =>
        _providers.FirstOrDefault(provider => provider.Descriptor.Id == id);
}
