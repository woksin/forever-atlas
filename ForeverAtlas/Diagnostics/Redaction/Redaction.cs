using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ForeverAtlas.Diagnostics.Redaction;

/// <summary>
/// The redaction ruleset applied to every support bundle. Change a rule only together with <see cref="RulesetVersion"/>.
/// </summary>
public static partial class DiagnosticsRedaction
{
    public const string RulesetVersion = "2";
    public const string Redacted = "[redacted]";

    const int MaxTextLength = 2048;
    const int MaxSerializedLength = 2_000_000;
    const RegexOptions Linear = RegexOptions.NonBacktracking | RegexOptions.CultureInvariant;

    /// <summary>Redacts every string in the document and every value whose property name is sensitive.</summary>
    /// <param name="node">The document; it is not modified.</param>
    /// <param name="knownTerms">Character names, account names and aliases known to the caller; matched case-insensitively.</param>
    /// <returns>A redacted copy.</returns>
    public static JsonNode? Redact(JsonNode? node, IEnumerable<string> knownTerms) => Walk(node, Terms(knownTerms));

    /// <summary>Redacts one free-text value.</summary>
    /// <param name="text">The text.</param>
    /// <param name="knownTerms">Names and aliases known to the caller.</param>
    /// <returns>The text without URLs' query strings, user path segments, tokens, GUIDs or known names.</returns>
    public static string RedactText(string text, IEnumerable<string> knownTerms) => Apply(text, Terms(knownTerms));

    internal static string RedactSerialized(string payload, IEnumerable<string> knownTerms, JsonSerializerOptions options)
    {
        if (payload.Length > MaxSerializedLength)
            return new JsonObject { ["redactionRulesetVersion"] = RulesetVersion, ["status"] = Redacted }.ToJsonString(options);

        // Scan the serialized payload's decoded strings, including strings from outer bundle metadata.
        // Treat JSON syntax and its fixed schema keys as structure, not as free text.
        var bundle = (JsonObject)Redact(JsonNode.Parse(payload), knownTerms)!;
        bundle["redactionRulesetVersion"] = RulesetVersion;
        return bundle.ToJsonString(options);
    }

    static string[] Terms(IEnumerable<string> knownTerms) => knownTerms
        .Where(term => term is { Length: > 0 and <= MaxTextLength }).Select(term => term.Trim()).Where(term => term.Length > 0)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    static JsonNode? Walk(JsonNode? node, string[] terms) => node switch
    {
        JsonObject source => new JsonObject(source.Select(property => KeyValuePair.Create(
            property.Key, property.Value is not null && ShouldMask(property.Key) ? JsonValue.Create(Redacted) : Walk(property.Value, terms)))),
        JsonArray source => new JsonArray(source.Select(item => Walk(item, terms)).ToArray()),
        JsonValue value when value.TryGetValue<string>(out var text) => JsonValue.Create(Apply(text, terms)),
        null => null,
        _ => node.DeepClone()
    };

    static bool ShouldMask(string key)
    {
        if (key.Length > MaxTextLength) return true;
        try { return SensitiveKey().IsMatch(key); }
        catch (RegexMatchTimeoutException) { return true; }
    }

    static string Apply(string text, string[] terms)
    {
        if (text.Length > MaxTextLength) return Redacted;
        if (text == Redacted) return text;
        if (ContainsKnownTerm(text, terms)) return Redacted;

        try
        {
            var result = ConnectionTail().Replace(text, "$1" + Redacted);
            result = PathTail().Replace(result, "$1" + Redacted);
            result = QueryTail().Replace(result, "?" + Redacted);
            result = Url().Replace(result, match => StripUrl(match.Value));
            result = AuthScheme().Replace(result, "$1 " + Redacted);
            result = Assignment().Replace(result, "$1$2" + Redacted);
            result = KnownKeyPrefix().Replace(result, Redacted);
            result = GuidValue().Replace(result, "[guid]");
            return LongToken().Replace(result, Redacted);
        }
        catch (RegexMatchTimeoutException)
        {
            return Redacted;
        }
    }

    static bool ContainsKnownTerm(string text, string[] terms)
    {
        if (terms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase))) return true;
        if (!text.Contains('%')) return false;
        var unescaped = Uri.UnescapeDataString(text);
        return terms.Any(term => unescaped.Contains(term, StringComparison.OrdinalIgnoreCase));
    }

    static string StripUrl(string url)
    {
        var fragment = url.IndexOf('#');
        return UserInfo().Replace(fragment < 0 ? url : url[..fragment], "$1");
    }

    [GeneratedRegex(@"(?i)^(name|alias|account|realm|text|(character|player|account|display|realm)[_-]?(name|alias))$|notes?$|comments?$|token|secret|password|passwd|credential|api[_-]?key|authorization|private[_-]?key", Linear, 250)]
    private static partial Regex SensitiveKey();

    [GeneratedRegex(@"\b[a-z][a-z0-9+.\-]*://[^\s""'<>]+", Linear | RegexOptions.IgnoreCase, 250)]
    private static partial Regex Url();

    [GeneratedRegex(@"^([^:]+://)[^/?#\s]+@", Linear, 250)]
    private static partial Regex UserInfo();

    [GeneratedRegex(@"\?[\s\S]*", Linear, 250)]
    private static partial Regex QueryTail();

    [GeneratedRegex(@"(?i)((?:/Users/|/home/|[a-z]:[\\/]+Users[\\/]+|[a-z]:[\\/]+Documents and Settings[\\/]+|\bWTF[\\/]+Account[\\/]+))[\s\S]*", Linear, 250)]
    private static partial Regex PathTail();

    [GeneratedRegex(@"(?i)(?:(\b(?:connection[ _-]?strings?|data source|server|host|database|initial catalog|dsn|driver|provider|user id|user ?name|uid)\s*[:=]\s*)|\b[a-z][a-z0-9 _-]*=[^;\r\n]*;[ \t]*[a-z][a-z0-9 _-]*=)[\s\S]*", Linear, 250)]
    private static partial Regex ConnectionTail();

    [GeneratedRegex(@"(?i)\b(bearer|basic)\s+[A-Za-z0-9._~+/=\-]{8,}", Linear, 250)]
    private static partial Regex AuthScheme();

    [GeneratedRegex(@"(?i)\b((?:api[_-]?key|access[_-]?key|private[_-]?key|token|secret|password|passwd|pwd|authorization|credentials?)\b)(\s*[:=]\s*""?)[^\s"",;&]+", Linear, 250)]
    private static partial Regex Assignment();

    [GeneratedRegex(@"\b(?:sk|pk|rk)-[A-Za-z0-9_\-]{16,}|\bgh[pousr]_[A-Za-z0-9]{16,}|\bxox[abprs]-[A-Za-z0-9\-]{10,}|\bAIza[A-Za-z0-9_\-]{20,}", Linear, 250)]
    private static partial Regex KnownKeyPrefix();

    [GeneratedRegex(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b", Linear, 250)]
    private static partial Regex GuidValue();

    [GeneratedRegex(@"[A-Za-z0-9+/_\-]{32,}={0,2}", Linear, 250)]
    private static partial Regex LongToken();
}
