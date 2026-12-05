using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Reconciliation;
using ForeverAtlas.Ledger.Statement;

namespace ForeverAtlas.Ledger.Journalator;

/// <summary>A Journalator row visible in the Ledger but excluded from realized cash.</summary>
public sealed record JournalatorLedgerEvidence(
    Guid Key, CharacterId CharacterId, DateTimeOffset At, string Description, string Source, long? SignedCopper, string Reason);

sealed record JournalatorLedgerRows(IReadOnlyList<LedgerLine> Cash, IReadOnlyList<JournalatorLedgerEvidence> Evidence)
{
    static readonly TimeSpan _clockAllowance = TimeSpan.FromHours(48);

    internal static JournalatorLedgerRows Build(IEnumerable<JournalatorCharacterLog> logs, IEnumerable<AuctionMailOutcome> mail)
    {
        var rows = logs.SelectMany(log => log.Rows.Select(row => new SourceRow(log, row))).ToArray();
        if (rows.Length == 0) return new([], []);

        var ownMail = mail.Where(invoice => !invoice.IsSample).ToLookup(invoice => (invoice.CharacterId, invoice.Kind));
        var candidateCounts = new Dictionary<AuctionMailRecordId, int>();
        var possible = rows.Where(row => row.LogRow.SignedCopper.HasValue).ToDictionary(row => row.LogRow.Key,
            row => RecordCandidates(row.LogRow, ownMail[(row.Log.CharacterId, MailKind(row.LogRow))], candidateCounts));

        var cash = new List<LedgerLine>();
        var evidence = new List<JournalatorLedgerEvidence>();
        foreach (var row in rows)
        {
            var (count, invoice) = possible.GetValueOrDefault(row.LogRow.Key);
            if (row.LogRow.SignedCopper is { } amount && count == 0)
            {
                cash.Add(row.ToCash(amount));
                continue;
            }

            var matched = count == 1 && invoice is { IsPending: false } && candidateCounts[invoice.Id] == 1 && ExactInvoice(row.LogRow, invoice);
            evidence.Add(row.ToEvidence(matched ? "Matches a Forever Atlas auction invoice. The Forever Atlas observation takes precedence."
                : count > 0 ? "Unmatched: possible overlap with Forever Atlas auction mail. Only the Forever Atlas observations can count."
                : "Auction activity only. This row does not establish a cash movement."));
        }
        return new(cash, evidence);
    }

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
        invoice.ObservedAt - row.At <= _clockAllowance &&
        (invoice.MailExpiresAt is not { } expires || row.At - expires <= _clockAllowance) &&
        (row.GrossCopper == invoice.GrossCopper || ItemMatches(row, invoice) || (invoice.ItemName is null && invoice.ItemId is null));

    static bool ExactInvoice(JournalatorLogRow row, AuctionMailOutcome invoice) =>
        row.GrossCopper == invoice.GrossCopper && ItemMatches(row, invoice) &&
        (row.Quantity is null || invoice.Quantity is null || row.Quantity == invoice.Quantity) &&
        (row.Kind == JournalatorRowKind.AuctionPurchase || (row.DepositCopper == invoice.DepositCopper && row.CutCopper == invoice.FeeCopper));

    static bool ItemMatches(JournalatorLogRow row, AuctionMailOutcome invoice) => row.ItemId is { } id && invoice.ItemId is { } ownId
        ? id == ownId
        : row.ItemName is { } name && invoice.ItemName is { } ownName && name.Equals(ownName.Trim(), StringComparison.OrdinalIgnoreCase);

    sealed record SourceRow(JournalatorCharacterLog Log, JournalatorLogRow LogRow)
    {
        internal LedgerLine ToCash(long amount)
        {
            var sale = LogRow.Kind == JournalatorRowKind.AuctionSale;
            return new(CashFlowKeys.Journalator(LogRow.Key), LedgerOrigin.Journalator, LogRow.Key, Log.CharacterId, LogRow.At,
                sale ? CashDirection.Income : CashDirection.Expense, sale ? LedgerCategory.AuctionSale : LedgerCategory.Purchase,
                amount, Description(), Provenance: sale
                    ? "Journalator mail log time. Proceeds include the returned deposit minus the auction house cut."
                    : "Journalator mail log time, not the purchase time.");
        }

        internal JournalatorLedgerEvidence ToEvidence(string reason) =>
            new(LogRow.Key, Log.CharacterId, LogRow.At, Description(), Log.Source, LogRow.SignedCopper, reason);

        string Description()
        {
            var action = LogRow.Kind switch
            {
                JournalatorRowKind.AuctionSale => "Sold",
                JournalatorRowKind.AuctionPurchase => "Bought",
                JournalatorRowKind.AuctionExpired => "Expired:",
                JournalatorRowKind.AuctionCancelled => "Cancelled:",
                _ => "Posted"
            };
            var item = LogRow.ItemName ?? $"Item #{LogRow.ItemId}";
            return LogRow.Quantity is { } count ? $"{action} {count} × {item}" : $"{action} {item}";
        }
    }
}
