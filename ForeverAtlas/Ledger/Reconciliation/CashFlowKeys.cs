using System.Text.RegularExpressions;

namespace ForeverAtlas.Ledger.Reconciliation;

/// <summary>
/// The stable keys of ledger lines (<c>entry:</c>, <c>farm:</c> and <c>trade:</c> followed by the source id) and of candidate pairs.
/// A decision about a key that names no line of the workspace has no effect on the ledger.
/// </summary>
public static partial class CashFlowKeys
{
    public const int MaxLength = 100;

    internal static string Trade(Guid positionId, int index) => $"trade:{positionId:N}:{index}";

    internal static string Mail(Guid invoiceId) => $"mail:{invoiceId:N}";

    public static bool IsValid(string? key) =>
        key is { Length: <= MaxLength } && KeyPattern().IsMatch(key);

    /// <summary>The same pair gives the same key whichever line is named first.</summary>
    public static string PairKey(string first, string second) =>
        string.CompareOrdinal(first, second) <= 0 ? $"{first}|{second}" : $"{second}|{first}";

    [GeneratedRegex("^((entry|mail):[0-9a-f]{32}|(farm|trade):[0-9a-f]{32}:[0-9]{1,9})$", RegexOptions.CultureInvariant)]
    private static partial Regex KeyPattern();
}
