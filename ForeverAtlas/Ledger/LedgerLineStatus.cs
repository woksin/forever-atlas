namespace ForeverAtlas.Ledger;

/// <summary>
/// Whether a listed cash flow is part of the realized totals.
/// </summary>
public enum LedgerLineStatus
{
    Counted = 0,
    LinkedDuplicate = 1,
    InternalTransfer = 2,

    /// <summary>A sale notice from the mailbox whose money had not arrived when it was read.</summary>
    Pending = 3
}
