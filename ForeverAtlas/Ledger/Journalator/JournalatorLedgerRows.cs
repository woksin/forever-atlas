using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Reconciliation.Candidates;
using ForeverAtlas.Ledger.Statement;

namespace ForeverAtlas.Ledger.Journalator;

/// <summary>A Journalator row visible in the Ledger but excluded from realized cash.</summary>
public sealed record JournalatorLedgerEvidence(
    Guid Key, CharacterId CharacterId, DateTimeOffset At, string Description, string Source, long? SignedCopper, string Reason, long? ReportedDepositCopper = null, bool IsVendorOverlap = false)
{
    public bool IsUnmatchedVendorOverlap { get; init; }
}

sealed record JournalatorLedgerRows(IReadOnlyList<LedgerLine> Cash, IReadOnlyList<JournalatorLedgerEvidence> Evidence)
{
    internal static JournalatorLedgerRows Build(IEnumerable<JournalatorCharacterLog> logs, IEnumerable<AuctionMailOutcome> mail, IEnumerable<FarmSessionView> sessions)
    {
        var rows = logs.SelectMany(log => log.Rows.Select(row => new SourceRow(log, row))).ToArray();
        if (rows.Length == 0) return new([], []);

        var ownMail = mail.Where(invoice => !invoice.IsSample).ToLookup(invoice => (invoice.CharacterId, invoice.Kind));
        var candidateCounts = new Dictionary<AuctionMailRecordId, int>();
        var possible = rows.Where(row => row.LogRow.SignedCopper.HasValue &&
            row.LogRow.Kind is JournalatorRowKind.AuctionSale or JournalatorRowKind.AuctionPurchase).ToDictionary(row => row.LogRow.Key,
            row => RecordCandidates(row.LogRow, ownMail[(row.Log.CharacterId, MailKind(row.LogRow))], candidateCounts));

        var ownVendor = sessions.Where(session => !session.IsSample && session.CharacterId is not null)
            .SelectMany(session => session.Cash.Where(cash => cash is { Kind: FarmCashKind.Sale, Channel: FarmSaleChannel.Vendor, ItemId: not null })
                .Select(cash => (Character: session.CharacterId, Cash: cash)))
            .ToLookup(line => (line.Character, line.Cash.ItemId), line => line.Cash);

        var cash = new List<LedgerLine>();
        var evidence = new List<JournalatorLedgerEvidence>();
        foreach (var row in rows)
        {
            var (count, invoice) = possible.GetValueOrDefault(row.LogRow.Key);
            if (row.LogRow.SignedCopper is { } amount && count == 0)
            {
                if (row.LogRow.Kind == JournalatorRowKind.VendorSale &&
                    VendorOverlap(row, ownVendor[(row.Log.CharacterId, row.LogRow.ItemId)]) is { } overlap)
                {
                    evidence.Add(overlap);
                    continue;
                }

                cash.Add(row.ToCash(amount));
                continue;
            }

            var matched = count == 1 && invoice is { IsPending: false } && candidateCounts[invoice.Id] == 1 && ExactInvoice(row.LogRow, invoice);
            evidence.Add(row.ToEvidence(matched ? "Matches a Forever Atlas auction invoice. The Forever Atlas observation takes precedence."
                : count > 0 ? "Unmatched: possible overlap with Forever Atlas auction mail. Only the Forever Atlas observations can count."
                : row.LogRow.Kind is JournalatorRowKind.VendorSale or JournalatorRowKind.VendorPurchase
                    ? "Vendor activity only. This row does not establish a cash movement."
                    : "Auction activity only. This row does not establish a cash movement."));
        }
        return new(cash, evidence);
    }

    static JournalatorLedgerEvidence? VendorOverlap(SourceRow row, IEnumerable<FarmCashLine> sales)
    {
        var possible = false;
        foreach (var sale in sales.Where(sale => (sale.At - row.LogRow.At).Duration() <= ReconciliationMath.Window))
        {
            if (ExactVendorSale(row.LogRow, sale))
            {
                return row.ToEvidence("Possible overlap with a Forever Atlas farm vendor sale. The Forever Atlas observation takes precedence.")
                    with { IsVendorOverlap = true };
            }
            possible = true;
        }
        return possible
            ? row.ToEvidence("Unmatched: possible overlap with a Forever Atlas farm vendor sale. Only the Forever Atlas observations can count.")
                with { IsVendorOverlap = true, IsUnmatchedVendorOverlap = true }
            : null;
    }

    static bool ExactVendorSale(JournalatorLogRow row, FarmCashLine sale) =>
        sale.Amount.Value == row.SignedCopper && (sale.Quantity is null || sale.Quantity == row.Quantity);

    static (int Count, AuctionMailOutcome? Last) RecordCandidates(
        JournalatorLogRow row, IEnumerable<AuctionMailOutcome> invoices, Dictionary<AuctionMailRecordId, int> candidateCounts)
    {
        AuctionMailOutcome? last = null;
        var count = 0;
        foreach (var invoice in invoices.Where(invoice => CouldOverlap(row, invoice)))
        {
            candidateCounts[invoice.Id] = candidateCounts.GetValueOrDefault(invoice.Id) + 1;
            last = invoice;
            count++;
        }
        return (count, last);
    }

    static AuctionMailKind MailKind(JournalatorLogRow row) => row.Kind == JournalatorRowKind.AuctionSale ? AuctionMailKind.Sale : AuctionMailKind.Purchase;

    static bool CouldOverlap(JournalatorLogRow row, AuctionMailOutcome invoice) =>
        invoice.ObservedAt - row.At <= ReconciliationMath.Window &&
        (invoice.MailExpiresAt is not { } expires || row.At - expires <= ReconciliationMath.Window) &&
        (row.GrossCopper == invoice.GrossCopper || ItemMatches(row, invoice) || (invoice.ItemName is null && invoice.ItemId is null));

    static bool ExactInvoice(JournalatorLogRow row, AuctionMailOutcome invoice) =>
        row.GrossCopper == invoice.GrossCopper && ItemMatches(row, invoice) &&
        (row.Quantity is null || invoice.Quantity is null || row.Quantity == invoice.Quantity) &&
        (row.Kind == JournalatorRowKind.AuctionPurchase || (row.DepositCopper == invoice.DepositCopper && row.CutCopper == invoice.FeeCopper));

    static bool ItemMatches(JournalatorLogRow row, AuctionMailOutcome invoice) => row.ItemId is { } id && invoice.ItemId?.Value is { } ownId
        ? id == ownId
        : row.ItemName is { } name && invoice.ItemName is { } ownName && name.Equals(ownName.Trim(), StringComparison.OrdinalIgnoreCase);

    sealed record SourceRow(JournalatorCharacterLog Log, JournalatorLogRow LogRow)
    {
        internal LedgerLine ToCash(long amount)
        {
            var category = LogRow.Kind switch
            {
                JournalatorRowKind.AuctionSale => LedgerCategory.AuctionSale,
                JournalatorRowKind.VendorSale => LedgerCategory.VendorSale,
                _ => LedgerCategory.Purchase
            };
            return new(CashFlowKeys.Journalator(LogRow.Key), LedgerOrigin.Journalator, LogRow.Key, Log.CharacterId, LogRow.At,
                amount > 0 ? CashDirection.Income : CashDirection.Expense, category,
                amount, Description(), Provenance: LogRow.Kind switch
                {
                    JournalatorRowKind.AuctionSale => "Journalator mail log time. Proceeds include the returned deposit minus the auction house cut.",
                    JournalatorRowKind.AuctionPurchase => "Journalator mail log time, not the purchase time.",
                    _ => Log.Source
                })
            {
                ItemId = LogRow.ItemId,
                ItemQuantity = LogRow.Quantity,
                ReturnedDepositCopper = LogRow.Kind == JournalatorRowKind.AuctionSale ? LogRow.DepositCopper ?? 0 : 0
            };
        }

        internal JournalatorLedgerEvidence ToEvidence(string reason) =>
            new(LogRow.Key, Log.CharacterId, LogRow.At, Description(), Log.Source, LogRow.SignedCopper, reason,
                LogRow.Kind == JournalatorRowKind.AuctionPosted ? LogRow.DepositCopper : null);

        string Description()
        {
            var action = LogRow.Kind switch
            {
                JournalatorRowKind.AuctionSale or JournalatorRowKind.VendorSale => "Sold",
                JournalatorRowKind.AuctionPurchase or JournalatorRowKind.VendorPurchase => "Bought",
                JournalatorRowKind.AuctionExpired => "Expired:",
                JournalatorRowKind.AuctionCancelled => "Cancelled:",
                _ => "Posted"
            };
            var item = LogRow.ItemName ?? $"Item #{LogRow.ItemId}";
            return LogRow.Quantity is { } count ? $"{action} {count} × {item}" : $"{action} {item}";
        }
    }
}
