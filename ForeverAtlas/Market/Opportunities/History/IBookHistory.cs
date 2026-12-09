using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Opportunities.History;

/// <summary>
/// Stored, validated order-book observations for one market, scoped to the workspace whose evidence they are
/// (MR-M2 contract, ADR 0233). Implemented by the analytics store ingestion (M2a); read by features (M2b),
/// candidates (M2c) and backtests (M6). Observations are returned oldest first; an empty list means "never observed",
/// never "no supply". Only evidence whose source rights permit persistence is ever stored, so every returned
/// observation carries its <see cref="BookEvidence"/> (source + snapshot id) as lineage.
/// </summary>
internal interface IBookHistory
{
    Task<IReadOnlyList<OrderBookObservation>> ForItem(WorkspaceId workspace, MarketKey market, MarketItemId item, DateTimeOffset since, CancellationToken cancellationToken);

    Task<IReadOnlyList<MarketItemId>> ObservedItems(WorkspaceId workspace, MarketKey market, DateTimeOffset since, CancellationToken cancellationToken);
}
