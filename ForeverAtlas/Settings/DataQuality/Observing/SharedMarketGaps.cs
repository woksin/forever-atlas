using System.Reactive.Linq;
using ForeverAtlas.Market;
using ForeverAtlas.Market.Sources.Health;

namespace ForeverAtlas.Settings.DataQuality.Observing;

/// <summary>Shared market import diagnostics for the Settings inbox only. Not a workspace-owned read.</summary>
[ReadModel]
public record SharedMarketGap(SharedMarketGapId Id, ProviderId Provider, ProviderMarketKey Market, int Count, string Path)
{
    public static ISubject<IEnumerable<SharedMarketGap>> SharedMarketGaps(IReadModels models) => SourceHealth.AllSourceHealth(models)
        .Select(rows => rows.Where(row => !row.IsFixture && row.RejectedRows is > 0)
            .Select(row => new SharedMarketGap(new(row.Id.Value.ToString()), row.ProviderId, new(row.ProviderMarketKey),
                row.RejectedRows!.Value, ImportPath(row))))
        .AsLiveQuery();

    static string ImportPath(SourceHealth source) => source.ProviderId.Value switch
    {
        "ahdb-scan" => "/settings#import-ahdb",
        "auctioneer-classic-era-scan" => "/settings#import-auctioneer",
        _ => $"/market?tab=sources&market={Uri.EscapeDataString(source.MarketKey.Value)}"
    };
}
