namespace ForeverAtlas.Market.Opportunities.History;

/// <summary>
/// Stored, validated order-book observations for one market (MR-M2 contract, ADR 0233).
/// Implemented by the analytics store ingestion (M2a); read by features (M2b), candidates (M2c) and backtests (M6).
/// Observations are returned oldest first; an empty list means "never observed", never "no supply".
/// </summary>
internal interface IBookHistory
{
    Task<IReadOnlyList<OrderBookObservation>> ForItem(MarketKey market, MarketItemId item, DateTimeOffset since, CancellationToken cancellationToken);

    Task<IReadOnlyList<MarketItemId>> ObservedItems(MarketKey market, DateTimeOffset since, CancellationToken cancellationToken);
}
