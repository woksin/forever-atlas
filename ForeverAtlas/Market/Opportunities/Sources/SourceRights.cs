using ForeverAtlas.Market.Deals;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Market.Providers.Fixture;

namespace ForeverAtlas.Market.Opportunities.Sources;

/// <summary>Rights for opportunity evidence; an adapter, a successful response or legacy terms review is not a grant.</summary>
internal static class SourceRights
{
    internal static bool CanPersist(ProviderId source, string capability) =>
        Permits(source, capability) && Permits(source, SourceCapabilities.HistoricalRetention);

    internal static bool CanExport(ProviderId source, string capability) =>
        CanPersist(source, capability) && Permits(source, SourceCapabilities.Redistribution);

    internal static bool CanShowToAi(ProviderId source, string capability) =>
        CanPersist(source, capability) && Permits(source, SourceCapabilities.DerivedPersistence) && Permits(source, SourceCapabilities.AiDisclosure);

    internal static IEnumerable<SourceCapability> MatrixFor(SourceDescriptor source)
    {
        var declared = source.Capabilities.ToDictionary(capability => capability.Name, StringComparer.Ordinal);
        foreach (var name in SourceCapabilities.Matrix.Concat(declared.Keys).Distinct(StringComparer.Ordinal))
        {
            if (declared.TryGetValue(name, out var capability))
            {
                yield return capability.Status == SourceCapabilityStatuses.Supported && IsUnverifiedAdapter(source)
                    ? capability with { Status = SourceCapabilityStatuses.Unverified }
                    : capability;
                continue;
            }

            var status = MatrixStatus(source, name);
            yield return new SourceCapability(name, status == SourceCapabilityStatuses.Supported, string.Empty) { Status = status };
        }
    }

    static bool IsUnverifiedAdapter(SourceDescriptor source) =>
        !source.IsFixture && !OwnScanSources.Includes(source.Id, false, false) &&
        source.Policy.TermsStatus is TermsStatuses.Unreviewed or TermsStatuses.Unverified;

    static string MatrixStatus(SourceDescriptor source, string name)
    {
        if (Permits(source.Id, name)) return SourceCapabilityStatuses.Supported;
        if (OwnScanSources.Includes(source.Id, false, false))
            return name is SourceCapabilities.Redistribution or SourceCapabilities.AiDisclosure or SourceCapabilities.ModelTraining
                ? SourceCapabilityStatuses.Restricted : SourceCapabilityStatuses.Unavailable;
        return source.IsFixture ? SourceCapabilityStatuses.Unavailable : SourceCapabilityStatuses.Unverified;
    }

    static bool Permits(ProviderId source, string capability)
    {
        // These are explicit grants for local research. No community source has an opportunity grant yet.
        if (OwnScanSources.Includes(source, false, false))
            return capability is SourceCapabilities.ItemSummary or SourceCapabilities.ObservedAt or
                SourceCapabilities.LocalScanImport or SourceCapabilities.HistoricalRetention or SourceCapabilities.DerivedPersistence;

        return (source.Value == FixtureMarketProvider.Id && IsSyntheticGrant(capability)) ||
            (source.Value == "market-reset-fixture" && (IsSyntheticGrant(capability) || capability == SourceCapabilities.ExecutableLots));
    }

    static bool IsSyntheticGrant(string capability) => capability is SourceCapabilities.ItemSummary or
        SourceCapabilities.ObservedAt or SourceCapabilities.MarketSnapshots or SourceCapabilities.PriceHistory or
        SourceCapabilities.AggregateDepth or SourceCapabilities.HistoricalRetention or SourceCapabilities.DerivedPersistence or
        SourceCapabilities.Redistribution or SourceCapabilities.AiDisclosure;
}
