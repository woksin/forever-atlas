using ForeverAtlas.Market;
using ForeverAtlas.Market.Portfolio;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Ledger.Trades;

/// <summary>
/// The cash of one manual trade. The signed amount is negative for a purchase (fees included) and the net proceeds for a sale.
/// </summary>
public record TradeCashLine(TradeSide Side, int ItemId, string ItemName, long Quantity, long SignedCopper, DateTimeOffset At);

/// <summary>
/// The cash movements of the manual trades of one position, in the order they were entered.
/// These are the market trades the ledger reads as a cash source; the position itself is not changed.
/// </summary>
[ReadModel]
public record PositionCashFlows(PositionId Id, WorkspaceId WorkspaceId, IEnumerable<TradeCashLine> Lines)
{
    public static PositionCashFlows? Reduce(WorkspaceItemRemoved removed, PositionCashFlows? current) => null;
    public static PositionCashFlows? Reduce(PositionRemovedWithWorkspace removed, PositionCashFlows? current) => null;

    public static PositionCashFlows Reduce(ManualTradeRecorded trade, PositionCashFlows? current, EventContext context)
    {
        var gross = checked(trade.Quantity * trade.UnitPriceCopper);
        var signed = trade.Side == TradeSide.Buy ? -checked(gross + trade.FeesCopper) : gross - trade.FeesCopper;
        var line = new TradeCashLine(trade.Side, trade.ItemId, trade.ItemName, trade.Quantity, signed, trade.TradedAt);
        return current is null
            ? new(new PositionId(Guid.Parse(context.EventSourceId.Value)), trade.WorkspaceId, [line])
            : current with { Lines = [.. current.Lines, line] };
    }
}
