namespace ForeverAtlas.Market.Providers;

/// <summary>
/// A source listed in the policy matrix without an adapter. It can be shown and reviewed but never called.
/// </summary>
public class DescriptorOnlyProvider(SourceDescriptor descriptor) : IMarketProvider
{
    public SourceDescriptor Descriptor => descriptor;
}
