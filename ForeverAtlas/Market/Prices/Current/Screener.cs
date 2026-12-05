using System.Reactive.Linq;
using ForeverAtlas.Economy.Pricing;
using ForeverAtlas.Workspaces;
using Workspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Market.Prices.Current;

/// <summary>Scalar market evidence for list screens. Individual price windows are not part of this view.</summary>
[ReadModel]
public record ScreenerPrice(
    MarketKey MarketKey, int ItemId, string ItemName, string Category, long? AskCopper, long? ReferenceCopper,
    long? DepthNearAskQuantity, int? Listings, long? SpreadCopper, double? Change24hPercent, double? Change7dPercent,
    double? VolatilityPercent, string Confidence, DateTimeOffset ObservedAt, ProviderId ProviderId, string FactType,
    bool IsFixture, PriceHistoryDepth ReferenceHistoryDepth, PriceHistoryDepth AskHistoryDepth,
    ScreenerAsk? LowAsk, ScreenerAsk? HighAsk, ScreenerAsk? LatestAsk)
{
    public static ISubject<IEnumerable<ScreenerPrice>> ScreenerPricesInWorkspace(
        WorkspaceId workspaceId, MarketKey marketKey, IReadModels models, ScreenerPriceView view) =>
        models.Observe<Workspace>(workspace => workspace.Id == workspaceId)
            .Select(rows => rows.SingleOrDefault()?.IsDemo).DistinctUntilChanged()
            .Select(demo => demo is null ? Observable.Return(Enumerable.Empty<ScreenerPrice>()) : view.Observe(marketKey, models)
                .Select(prices => demo.Value ? prices : prices.Where(price => !price.IsFixture)))
            .Switch().AsLiveQuery();

    internal static ScreenerPrice From(ItemPrice price)
    {
        var reference = price.HistoryDepth();
        PricePoint? low = null, high = null, latest = null;
        var asks = new List<DateTimeOffset>();
        foreach (var point in price.Window ?? [])
        {
            if (point.AskCopper is not > 0) continue;
            if (latest is null || point.ObservedAt > latest.ObservedAt) latest = point;
            if (point.IsInferred) continue;
            asks.Add(point.ObservedAt);
            if (low is null || point.AskCopper < low.AskCopper || point.AskCopper == low.AskCopper && point.ObservedAt > low.ObservedAt) low = point;
            if (high is null || point.AskCopper > high.AskCopper || point.AskCopper == high.AskCopper && point.ObservedAt > high.ObservedAt) high = point;
        }
        var askDepth = price.FactType == FactTypes.Inferred ? PriceHistoryDepth.Empty : PriceHistoryDepth.From(asks);
        return new(price.MarketKey, price.ItemId, price.ItemName, price.Category, price.AskCopper,
            reference.IsWarmingUp ? null : price.ReferenceCopper, price.DepthNearAskQuantity, price.Listings, price.SpreadCopper,
            price.Change24hPercent, price.Change7dPercent, price.VolatilityPercent, price.Confidence, price.ObservedAt,
            price.ProviderId, price.FactType, price.IsFixture, reference, askDepth, Ask(low), Ask(high), Ask(latest));
    }

    static ScreenerAsk? Ask(PricePoint? point) => point?.AskCopper is { } copper ? new(copper, point.ObservedAt) : null;
}

public record ScreenerAsk(long Copper, DateTimeOffset ObservedAt);
