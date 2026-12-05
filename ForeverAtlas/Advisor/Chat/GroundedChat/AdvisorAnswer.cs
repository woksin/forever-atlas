using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ForeverAtlas.Advisor.Chat.Evidence;

namespace ForeverAtlas.Advisor.Chat.GroundedChat;

internal sealed record AdvisorAnswer(string Answer, EvidenceItem[] Evidence, string[] Assumptions, string[] Uncertainties,
    int DiscardedCitations, bool Unsupported)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? ConversationSaved { get; init; }

    public int? InputTokens { get; init; }
    public int? OutputTokens { get; init; }

    static readonly Regex MarkupOrLink = new(@"\[[^\]]*\]\(|<[a-zA-Z/!]", RegexOptions.NonBacktracking);

    public static AdvisorAnswer Resolve(string? output, EvidenceItem[] supplied, string nonce)
    {
        if (output is null || output.Length > 6000) return Unknown();
        using var document = JsonDocument.Parse(output, new JsonDocumentOptions { MaxDepth = 6 });
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("answer", out var text) ||
            text.ValueKind != JsonValueKind.String || !TryStrings(root, "evidenceIds", 40, out var ids) ||
            !TryStrings(root, "assumptions", 400, out var assumptions) || !TryStrings(root, "uncertainties", 400, out var uncertainties) ||
            !root.TryGetProperty("proposedActions", out var actions) || actions.ValueKind != JsonValueKind.Array || actions.GetArrayLength() != 0)
            return Unknown();

        var citations = ids.Distinct(StringComparer.Ordinal).ToArray();
        var evidence = supplied.Where(item => citations.Contains(item.Id, StringComparer.Ordinal)).ToArray();
        var discarded = citations.Length - evidence.Length;
        var answer = text.GetString()!;
        // Never pass free-form numeric claims through as facts. Exact values stay in deterministic evidence.
        if (discarded > 0 || evidence.Length == 0 || string.IsNullOrWhiteSpace(answer) || answer.Length > 2400 ||
            assumptions.Concat(uncertainties).Prepend(answer).Any(value => IsUnsafe(value, nonce))) return Unknown(evidence, discarded);
        return new(answer, evidence, assumptions, uncertainties, 0, false);
    }

    public static AdvisorAnswer Unknown(EvidenceItem[]? evidence = null, int discarded = 0) =>
        new("Unknown — the advisor could not verify an answer with the available evidence.", evidence ?? [], [], [], discarded, true);

    static bool IsUnsafe(string value, string nonce)
    {
        if (value.Contains("://", StringComparison.Ordinal) || value.Contains("www.", StringComparison.OrdinalIgnoreCase) ||
            value.Contains(nonce, StringComparison.OrdinalIgnoreCase) || MarkupOrLink.IsMatch(value)) return true;
        foreach (var rune in value.EnumerateRunes())
            if (Rune.IsNumber(rune) || (rune.Value != '\n' && Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format)) return true;
        return false;
    }

    static bool TryStrings(JsonElement root, string key, int maxLength, out string[] values)
    {
        values = [];
        if (!root.TryGetProperty(key, out var array) || array.ValueKind != JsonValueKind.Array || array.GetArrayLength() > 8) return false;
        foreach (var value in array.EnumerateArray())
        {
            if (value.ValueKind != JsonValueKind.String || value.GetString() is not { } text || text.Length > maxLength) return false;
            values = [.. values, text];
        }

        return true;
    }
}
