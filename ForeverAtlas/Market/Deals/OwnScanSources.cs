using ForeverAtlas.Market.Providers.Auctionator;
using ForeverAtlas.Market.Providers.Fixture;
using ForeverAtlas.Market.Providers.SavedPrices;

namespace ForeverAtlas.Market.Deals;

/// <summary>
/// The sources a deal may rest on: scan files the player imported from their own client. A provider that fetches
/// prices from a third party is never one of them. A new local scan provider has to be added here to be considered.
/// </summary>
internal static class OwnScanSources
{
    static readonly HashSet<string> _providers = new(StringComparer.Ordinal)
    {
        AuctionatorScanProvider.Id, AuctionHouseDatabaseScanProvider.Id, AuctioneerScanProvider.Id
    };

    /// <summary>Synthetic fixture observations stand in for a scan only in a demo workspace, and are labelled wherever they show.</summary>
    internal static bool Includes(ProviderId provider, bool isFixture, bool demoWorkspace) =>
        isFixture ? demoWorkspace && provider.Value == FixtureMarketProvider.Id : _providers.Contains(provider.Value);
}
