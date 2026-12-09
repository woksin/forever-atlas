using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Portfolio;

/// <summary>
/// A purchase or sale the user entered by hand. Amounts are what the user states was paid or received:
/// <paramref name="FeesCopper"/> is the user's own figure for cuts and lost deposits; no fee rate is assumed.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("manual-trade-recorded")]
public record ManualTradeRecorded(
    WorkspaceId WorkspaceId,
    MarketKey MarketKey,
    int ItemId,
    string ItemName,
    TradeSide Side,
    long Quantity,
    long UnitPriceCopper,
    long FeesCopper,
    DateTimeOffset TradedAt,
    string? Note);
