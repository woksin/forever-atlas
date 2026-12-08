using System.Globalization;
using System.Text.RegularExpressions;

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

    internal static bool HasLine<T>(string indexText, IEnumerable<T> lines) =>
        int.TryParse(indexText, NumberStyles.None, CultureInfo.InvariantCulture, out var index) &&
        indexText == index.ToString(CultureInfo.InvariantCulture) && index < lines.Count();

    [GeneratedRegex("^((entry|mail|journalator):[0-9a-f]{32}|(farm|trade):[0-9a-f]{32}:[0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();
}
