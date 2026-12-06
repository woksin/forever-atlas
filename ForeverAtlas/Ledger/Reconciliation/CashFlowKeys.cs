using System.Globalization;
using System.Text.RegularExpressions;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger.AuctionMail;
using ForeverAtlas.Ledger.Entries;
using ForeverAtlas.Ledger.Journalator;
using ForeverAtlas.Ledger.Trades;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Reconciliation;

/// <summary>
/// The stable keys of ledger lines (a source prefix followed by the source id and, where needed, a line index) and of candidate pairs.
/// New reconciliation decisions only accept keys from the selected workspace.
/// </summary>
public static partial class CashFlowKeys
{
    public const int MaxLength = 100;

    internal static string Farm(Guid sessionId, int index) => $"farm:{sessionId:N}:{index}";

    internal static string Gdkp(Guid entryId) => $"gdkp:{entryId:N}";

    internal static string Trade(Guid positionId, int index) => $"trade:{positionId:N}:{index}";

    internal static string Mail(Guid invoiceId) => $"mail:{invoiceId:N}";

    internal static string Journalator(Guid rowId) => $"journalator:{rowId:N}";

    public static bool IsValid(string? key) =>
        key is { Length: <= MaxLength } && KeyPattern().IsMatch(key);

    /// <summary>The same pair gives the same key whichever line is named first.</summary>
    public static string PairKey(string first, string second) =>
        string.CompareOrdinal(first, second) <= 0 ? $"{first}|{second}" : $"{second}|{first}";

    internal static async Task<bool> BelongTo(WorkspaceId workspace, IDecisionReads reads, params string[] keys)
    {
        foreach (var key in keys)
        {
            if (!IsValid(key) || !await BelongsTo(workspace, reads, key.Split(':')))
                return false;
        }
        return true;
    }

    static async Task<bool> BelongsTo(WorkspaceId workspace, IDecisionReads reads, string[] parts)
    {
        var id = Guid.ParseExact(parts[1], "N");
        return parts[0] switch
        {
            "entry" => IsManualEntryIn(workspace, (await reads.Get<LedgerEntry>(id)).Instance),
            "mail" => (await reads.Get<AuctionMailOutcome>(id)).Instance?.WorkspaceId == workspace,
            "journalator" => (await reads.Get<JournalatorLogBook>(workspace.Value)).Instance?.Logs.Any(log => log.Rows.Any(row => row.Key == id && row.SignedCopper.HasValue)) == true,
            "farm" => (await reads.Get<FarmSession>(id)).Instance is { } session && session.WorkspaceId == workspace && HasLine(parts, FarmSessionMath.ToView(session).Cash),
            "trade" => (await reads.Get<PositionCashFlows>(id)).Instance is { } flows && flows.WorkspaceId == workspace && HasLine(parts, flows.Lines),
            _ => false
        };
    }

    static bool IsManualEntryIn(WorkspaceId workspace, LedgerEntry? entry) =>
        entry is { IsVoided: false } && entry.WorkspaceId == workspace && entry.Category != LedgerCategory.Gdkp;

    static bool HasLine<T>(string[] parts, IEnumerable<T> lines) =>
        int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out var index) &&
        parts[2] == index.ToString(CultureInfo.InvariantCulture) && index < lines.Count();

    [GeneratedRegex("^((entry|mail|journalator):[0-9a-f]{32}|(farm|trade):[0-9a-f]{32}:[0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();
}
