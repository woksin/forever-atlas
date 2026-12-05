namespace ForeverAtlas.Ledger;

/// <summary>
/// Whether a listed cash flow is part of the realized totals.
/// </summary>
public enum LedgerLineStatus
{
    Counted = 0,
    LinkedDuplicate = 1,
    InternalTransfer = 2
}
