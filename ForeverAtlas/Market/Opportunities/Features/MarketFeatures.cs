using ForeverAtlas.Market.Opportunities.Demand;
using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Market.Opportunities.Features;

internal sealed class MarketFeatures(IBookHistory history, FeatureStore store, TimeProvider clock, IOptions<FeatureParameters> options,
    DemandFeatures demand)
    : IMarketFeatures
{
    public async Task<MarketFeatureSnapshot?> Latest(WorkspaceId workspace, MarketKey market, MarketItemId item, CancellationToken cancellationToken)
    {
        if (workspace == WorkspaceId.NotSet || market == MarketKey.NotSet || item == MarketItemId.NotSet) return null;
        var asOf = clock.GetUtcNow();
        var books = await Books(workspace, market, item, asOf, cancellationToken);
        if (books.Count == 0) return null;
        var windows = await demand.InMarket(workspace, market, asOf, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var computed = FeatureComputation.Calculate(workspace, market, item, books, asOf, options.Value, windows[item]);
        if (computed is null) return null;
        var published = await store.Record([computed], cancellationToken);
        return published.SingleOrDefault();
    }

    public async Task<IReadOnlyList<MarketFeatureSnapshot>> LatestForMarket(WorkspaceId workspace, MarketKey market, CancellationToken cancellationToken)
    {
        if (workspace == WorkspaceId.NotSet || market == MarketKey.NotSet) return [];
        var asOf = clock.GetUtcNow();
        var items = await history.ObservedItems(workspace, market, asOf.AddDays(-options.Value.BaselineDays), cancellationToken);
        if (items.Count == 0) return [];
        var windows = await demand.InMarket(workspace, market, asOf, cancellationToken);
        var features = new List<CalculatedFeature>(items.Count);
        foreach (var item in items.Distinct())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var books = await Books(workspace, market, item, asOf, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            if (FeatureComputation.Calculate(workspace, market, item, books, asOf, options.Value, windows[item]) is { } computed)
                features.Add(computed);
        }
        return await store.Record(features, cancellationToken);
    }

    // One window to replay episodes and one preceding window to build the pre-episode reference.
    Task<IReadOnlyList<OrderBookObservation>> Books(WorkspaceId workspace, MarketKey market, MarketItemId item, DateTimeOffset asOf,
        CancellationToken cancellationToken) => history.ForItem(workspace, market, item,
        asOf.AddDays(-2 * options.Value.BaselineDays), cancellationToken);
}
