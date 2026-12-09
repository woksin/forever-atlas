using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Portfolio.Positions;

/// <summary>
/// A holding built only from manually entered trades, with a weighted-average cost basis.
/// Realized amounts are facts from those entries. Nothing here is a market valuation: an unrealized mark is derived when shown,
/// from a labelled reference price, and is never stored beside the realized figures.
/// </summary>
[ReadModel]
public record Position(
    PositionId Id,
    WorkspaceId WorkspaceId,
    MarketKey MarketKey,
    int ItemId,
    string ItemName,
    long Quantity,
    long CostBasisCopper,
    long RealizedProfitCopper,
    long BoughtQuantity,
    long SoldQuantity,
    long TotalSpentCopper,
    long TotalNetProceedsCopper,
    long TotalFeesCopper,
    int TradeCount,
    DateTimeOffset FirstTradeAt,
    DateTimeOffset LastTradeAt)
{
    public static Position? Reduce(WorkspaceItemRemoved removed, Position? current) => null;
    public static Position? Reduce(PositionRemovedWithWorkspace removed, Position? current) => null;

    public const string CostBasisMethod = "weighted-average";

    public static ISubject<IEnumerable<Position>> PositionsInMarket(WorkspaceId workspaceId, MarketKey marketKey, IReadModels rm) =>
        rm.Observe<Position>(position => position.WorkspaceId == workspaceId && position.MarketKey == marketKey);

    public static Position? Reduce(ManualTradeRecorded trade, Position? current, EventContext context)
    {
        current ??= new(
            new(Guid.Parse(context.EventSourceId.Value)), trade.WorkspaceId, trade.MarketKey, trade.ItemId, trade.ItemName,
            0, 0, 0, 0, 0, 0, 0, 0, 0, trade.TradedAt, trade.TradedAt);

        checked
        {
            var gross = trade.Quantity * trade.UnitPriceCopper;
            var updated = current with
            {
                ItemName = trade.ItemName,
                TotalFeesCopper = current.TotalFeesCopper + trade.FeesCopper,
                TradeCount = current.TradeCount + 1,
                FirstTradeAt = trade.TradedAt < current.FirstTradeAt ? trade.TradedAt : current.FirstTradeAt,
                LastTradeAt = trade.TradedAt > current.LastTradeAt ? trade.TradedAt : current.LastTradeAt
            };

            if (trade.Side == TradeSide.Buy)
            {
                // Fees paid to acquire are part of what the holding cost.
                return updated with
                {
                    Quantity = current.Quantity + trade.Quantity,
                    CostBasisCopper = current.CostBasisCopper + gross + trade.FeesCopper,
                    BoughtQuantity = current.BoughtQuantity + trade.Quantity,
                    TotalSpentCopper = current.TotalSpentCopper + gross + trade.FeesCopper
                };
            }

            // The command refuses a sale above the holding; a replayed event that still exceeds it is clamped rather than going negative.
            var sold = Math.Min(trade.Quantity, current.Quantity);
            var releasedBasis = sold == current.Quantity
                ? current.CostBasisCopper
                : (long)Math.Round((decimal)current.CostBasisCopper * sold / current.Quantity, MidpointRounding.ToEven);
            var netProceeds = gross - trade.FeesCopper;
            return updated with
            {
                Quantity = current.Quantity - sold,
                CostBasisCopper = current.CostBasisCopper - releasedBasis,
                RealizedProfitCopper = current.RealizedProfitCopper + netProceeds - releasedBasis,
                SoldQuantity = current.SoldQuantity + trade.Quantity,
                TotalNetProceedsCopper = current.TotalNetProceedsCopper + netProceeds
            };
        }
    }
}
