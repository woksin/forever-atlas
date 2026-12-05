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

    static readonly HashSet<string> EnglishNumbers = Words("""
        zero one two three four five six seven eight nine ten eleven twelve thirteen fourteen fifteen sixteen seventeen eighteen nineteen
        twenty thirty forty fifty sixty seventy eighty ninety hundred hundreds thousand thousands million millions billion billions trillion trillions
        dozen dozens half halves quarter quarters pair couple first second third fourth fifth sixth seventh eighth ninth tenth eleventh twelfth
        thirteenth fourteenth fifteenth sixteenth seventeenth eighteenth nineteenth twentieth thirtieth fortieth fiftieth sixtieth seventieth eightieth ninetieth
        hundredth thousandth millionth billionth trillionth twice thrice single double triple quadruple percent
        """);
    static readonly HashSet<string> NorwegianNumbers = Words("""
        null en ett én to tre fire fem seks sju syv åtte ni ti elleve tolv tretten fjorten femten seksten sytten atten nitten
        tjue tyve tretti førti femti seksti sytti åtti nitti hundre hundrer tusen tusener million millioner milliard milliarder billion billioner
        halv halve halver halvannen halvannet dusin første andre tredje fjerde femte sjette sjuende syvende åttende niende tiende ellevte tolvte
        tjuende trettiende førtiende femtiende sekstiende syttiende åttiende nittiende hundrede tusende dobbelt tredobbelt prosent
        """);
    static readonly Regex WordsInProse = new(@"[\p{L}\p{M}]+", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    static readonly Regex SingularAmount = new(@"\b(?:a|an)\s+(?:gold|silver|copper|coin|coins|percent)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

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
        // Do not try to match numbers in prose to evidence: a matching number would not validate its unit or context.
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
        return ContainsNumberWords(value.Normalize(NormalizationForm.FormKC));
    }

    static HashSet<string> Words(string words) => new(words.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);

    static bool ContainsNumberWords(string value)
    {
        if (SingularAmount.IsMatch(value)) return true;
        foreach (var word in WordsInProse.EnumerateMatches(value))
        {
            var text = value.Substring(word.Index, word.Length);
            if (EnglishNumbers.Contains(text) || NorwegianNumbers.Contains(text) || IsNorwegianCompoundNumber(text)) return true;
        }
        return false;
    }

    static bool IsNorwegianCompoundNumber(string word)
    {
        // Bokmål permits concatenated number words (e.g. tohundreogfem). Only accept a full segmentation.
        var parts = new bool[word.Length + 1];
        parts[0] = true;
        for (var index = 0; index < word.Length; index++)
        {
            if (!parts[index]) continue;
            foreach (var number in NorwegianNumbers)
            {
                if (!word.AsSpan(index).StartsWith(number, StringComparison.OrdinalIgnoreCase)) continue;
                var end = index + number.Length;
                parts[end] = true;
                if (word.AsSpan(end).StartsWith("og", StringComparison.OrdinalIgnoreCase) && end + 2 < word.Length)
                    parts[end + 2] = true;
            }
            if (parts[^1]) return true;
        }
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
