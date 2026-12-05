using System.Reactive.Linq;
using ForeverAtlas.Market.Prices.SourceObservations;
using ForeverAtlas.Market.Providers;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Sources.Coverage;

[ReadModel]
public record PriceSourceCoverage(
    string Source, string Name, bool IsFixture, int ItemCount, DateTimeOffset? OldestObservedAt, DateTimeOffset? NewestObservedAt)
{
    public static ISubject<IEnumerable<PriceSourceCoverage>> PriceSourceCoverageForScope(
        MarketKey? marketKey, WorkspaceId? workspaceId, IReadModels rm, MarketProviderRegistry registry, TimeProvider clock)
    {
        var rowsInMarket = marketKey is null || marketKey == MarketKey.NotSet
            ? Observable.Return(Enumerable.Empty<ItemSourceObservations>())
            : rm.Observe<ItemSourceObservations>(item => item.MarketKey == marketKey);
        var descriptors = registry.Descriptors.Where(source => source.Capabilities.Any(capability =>
            capability.Name is SourceCapabilities.MarketSnapshots or SourceCapabilities.LocalScanImport or SourceCapabilities.PriceHistory)).ToArray();
        var auction = rowsInMarket.Select(items => AuctionCoverage(items, descriptors).ToArray());
        var personal = Observable.CombineLatest(WorkspacePriceEvidence.Observe(workspaceId, marketKey, null, rm),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)), (evidence, _) => PersonalCoverage(evidence, clock.GetUtcNow()));
        return Observable.CombineLatest(auction, personal, (market, workspace) => market.Concat(workspace)).AsLiveQuery();
    }

    static IEnumerable<PriceSourceCoverage> AuctionCoverage(
        IEnumerable<ItemSourceObservations> items, SourceDescriptor[] descriptors)
    {
        var sources = items.SelectMany(item => item.Sources.Select(source => (item.ItemId, Quote: source)))
            .ToLookup(row => (Id: row.Quote.ProviderId, row.Quote.IsFixture));
        var registered = descriptors.ToDictionary(source => (source.Id, source.IsFixture));
        foreach (var key in registered.Keys.Union(sources.Select(group => group.Key))
            .OrderBy(key => key.IsFixture).ThenBy(key => key.Id.Value, StringComparer.Ordinal))
        {
            var rows = sources[key];
            yield return new(key.Id.Value, registered.GetValueOrDefault(key)?.Name ?? key.Id.Value, key.IsFixture,
                rows.Select(row => row.ItemId).Distinct().Count(), rows.Min(row => (DateTimeOffset?)row.Quote.OldestObservedAt),
                rows.Max(row => (DateTimeOffset?)row.Quote.ObservedAt));
        }
    }

    static IEnumerable<PriceSourceCoverage> PersonalCoverage(WorkspacePriceEvidence personal, DateTimeOffset now)
    {
        var own = personal.PricedListings(now).ToArray();
        yield return new(WorkspacePriceEvidence.OwnListings, "Own auction observations", false,
            own.Select(listing => listing.ItemId).Distinct().Count(), own.Min(listing => listing.ObservedAt), own.Max(listing => listing.ObservedAt));
        yield return new(WorkspacePriceEvidence.VendorCatalog, "Observed vendor floor · workspace", false,
            personal.Floors.Length, personal.Floors.Min(floor => floor.Quote.ObservedAt), personal.Floors.Max(floor => floor.Quote.ObservedAt));
    }
}
