using ForeverAtlas.Market.Opportunities.History;
using ForeverAtlas.Workspaces;
using Microsoft.Extensions.Options;

namespace ForeverAtlas.Market.Opportunities.Features;

internal sealed class MarketFeatures(IBookHistory history, FeatureStore store, TimeProvider clock, IOptions<FeatureParameters> options)
    : IMarketFeatures
{
    public async Task<MarketFeatureSnapshot?> Latest(WorkspaceId workspace, MarketKey market, MarketItemId item, CancellationToken cancellationToken)
    {
        if (workspace == WorkspaceId.NotSet || market == MarketKey.NotSet || item == MarketItemId.NotSet) return null;
        var asOf = clock.GetUtcNow();
        var computed = await Compute(workspace, market, item, asOf, cancellationToken);
        if (computed is null) return null;
        var published = await store.Record([computed], cancellationToken);
        return published.SingleOrDefault();
    }

    public async Task<IReadOnlyList<MarketFeatureSnapshot>> LatestForMarket(WorkspaceId workspace, MarketKey market, CancellationToken cancellationToken)
    {
        if (workspace == WorkspaceId.NotSet || market == MarketKey.NotSet) return [];
        var asOf = clock.GetUtcNow();
        var items = await history.ObservedItems(workspace, market, asOf.AddDays(-options.Value.BaselineDays), cancellationToken);
        var features = new List<CalculatedFeature>(items.Count);
        foreach (var item in items.Distinct())
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (await Compute(workspace, market, item, asOf, cancellationToken) is { } computed)
                features.Add(computed);
        }
        return await store.Record(features, cancellationToken);
    }

    async Task<CalculatedFeature?> Compute(WorkspaceId workspace, MarketKey market, MarketItemId item, DateTimeOffset asOf,
        CancellationToken cancellationToken)
    {
        var parameters = options.Value;
        // One window to replay episodes and one preceding window to build the pre-episode reference.
        var books = await history.ForItem(workspace, market, item, asOf.AddDays(-2 * parameters.BaselineDays), cancellationToken);
        if (books.Count == 0) return null;
        cancellationToken.ThrowIfCancellationRequested();
        return FeatureComputation.Calculate(workspace, market, item, books, asOf, parameters);
    }
}
