namespace ForeverAtlas.Ledger;

/// <summary>
/// Where a realized cash flow was recorded.
/// </summary>
public enum LedgerOrigin
{
    ManualEntry = 0,
    FarmSession = 1,
    MarketTrade = 2,
    AuctionMail = 3,
    Journalator = 4,
    Gdkp = 5,
    OwnMailTransfer = 6,
    GroupSplit = 7
}
