using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Json.Serialization;

namespace ForeverAtlas.Progression.Reputation.TurnIns;

/// <summary>A user-authored repeatable hand-in. A name is resolved only against observed items.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
public record TurnInRecipe(int FactionId, int? ItemId, string? ItemName, int ItemsPerHandIn, int ReputationPerHandIn, TurnInObservation? Observation)
{
    public const int MaximumNameLength = 120;
    public const int MaximumAmount = 100_000;

    internal bool IsValid() => ValidInput(FactionId, ItemId, ItemName, ItemsPerHandIn) && ValidAmount(ReputationPerHandIn) &&
        (Observation is null || Observation.IsValid());

    internal TurnInRecipe Trimmed() => this with { ItemName = ItemName?.Trim() };

    internal static bool ValidAmount(int amount) => amount is > 0 and <= MaximumAmount;

    internal static bool ValidInput(int factionId, int? itemId, string? itemName, int count) =>
        factionId > 0 && ValidAmount(count) && (itemId is > 0 && itemName is null || itemId is null && ValidName(itemName));

    static bool ValidName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > MaximumNameLength) return false;
        var remaining = name.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out var rune, out var consumed) != OperationStatus.Done ||
                Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
                return false;
            remaining = remaining[consumed..];
        }
        return true;
    }
}

/// <summary>The two source observations the player confirmed bracketed one hand-in.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record TurnInObservation(DateTimeOffset Before, DateTimeOffset After)
{
    internal bool IsValid() => Before > DateTimeOffset.UnixEpoch && After > Before;
}
