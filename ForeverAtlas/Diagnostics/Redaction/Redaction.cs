using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace ForeverAtlas.Diagnostics.Redaction;

/// <summary>
/// The redaction ruleset applied to every support bundle. Change a rule only together with <see cref="RulesetVersion"/>.
/// </summary>
public static partial class DiagnosticsRedaction
{
    public const string RulesetVersion = "1";
    public const string Redacted = "[redacted]";

    static readonly TimeSpan _timeout = TimeSpan.FromMilliseconds(250);

    /// <summary>Redacts every string in the document and every value whose property name is sensitive.</summary>
    /// <param name="node">The document; it is not modified.</param>
    /// <param name="knownTerms">Character names, account names and aliases known to the caller; matched case-insensitively.</param>
    /// <returns>A redacted copy.</returns>
    public static JsonNode? Redact(JsonNode? node, IEnumerable<string> knownTerms)
    {
        var terms = Terms(knownTerms);
        return Walk(node, terms);
    }

    /// <summary>Redacts one free-text value.</summary>
    /// <param name="text">The text.</param>
    /// <param name="knownTerms">Names and aliases known to the caller.</param>
    /// <returns>The text without URLs' query strings, user path segments, tokens, GUIDs or known names.</returns>
    public static string RedactText(string text, IEnumerable<string> knownTerms) => Apply(text, Terms(knownTerms));

    static Regex[] Terms(IEnumerable<string> knownTerms) => knownTerms
        .Where(term => term.Trim().Length >= 2).Select(term => term.Trim()).Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderByDescending(term => term.Length)
        .Select(term => new Regex(Regex.Escape(term), RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, _timeout)).ToArray();

    static JsonNode? Walk(JsonNode? node, Regex[] terms) => node switch
    {
        JsonObject source => new JsonObject(source.Select(property => KeyValuePair.Create(
            property.Key, SensitiveKey().IsMatch(property.Key) && property.Value is not null ? JsonValue.Create(Redacted) : Walk(property.Value, terms)))),
        JsonArray source => new JsonArray(source.Select(item => Walk(item, terms)).ToArray()),
        JsonValue value when value.TryGetValue<string>(out var text) => JsonValue.Create(Apply(text, terms)),
        null => null,
        _ => node.DeepClone()
    };

    static string Apply(string text, Regex[] terms)
    {
        var result = Url().Replace(text, match => StripUrl(match.Value));
        result = UserPath().Replace(result, "$1<user>");
        result = AuthScheme().Replace(result, "$1 " + Redacted);
        result = Assignment().Replace(result, "$1$2" + Redacted);
        result = KnownKeyPrefix().Replace(result, Redacted);
        result = GuidValue().Replace(result, "[guid]");
        result = LongToken().Replace(result, Redacted);
        return terms.Aggregate(result, (current, term) => term.Replace(current, "[name]"));
    }

    static string StripUrl(string url)
    {
        var end = url.IndexOfAny(['?', '#']);
        var trimmed = end < 0 ? url : url[..end] + (url[end] == '?' ? "?" + Redacted : string.Empty);
        return UserInfo().Replace(trimmed, "//");
    }

    [GeneratedRegex(@"(?i)^(name|alias|account|realm|text|(character|player|account|display|realm)[_-]?(name|alias))$|notes?$|comments?$|token|secret|password|passwd|credential|api[_-]?key|authorization|private[_-]?key", RegexOptions.None, 250)]
    private static partial Regex SensitiveKey();

    [GeneratedRegex(@"\b[a-z][a-z0-9+.\-]*://[^\s""'<>]+", RegexOptions.IgnoreCase, 250)]
    private static partial Regex Url();

    [GeneratedRegex(@"//[^/@\s]+@", RegexOptions.None, 250)]
    private static partial Regex UserInfo();

    [GeneratedRegex(@"(?i)((?:/Users/|/home/|[a-z]:[\\/]+Users[\\/]+|[a-z]:[\\/]+Documents and Settings[\\/]+))[^/\\\s""'<>:]+", RegexOptions.None, 250)]
    private static partial Regex UserPath();

    [GeneratedRegex(@"(?i)\b(bearer|basic)\s+[A-Za-z0-9._~+/=\-]{8,}", RegexOptions.None, 250)]
    private static partial Regex AuthScheme();

    [GeneratedRegex(@"(?i)\b((?:api[_-]?key|access[_-]?key|private[_-]?key|token|secret|password|passwd|pwd|authorization|credentials?|connection[_-]?string)\b)(\s*[:=]\s*""?)[^\s"",;&]+", RegexOptions.None, 250)]
    private static partial Regex Assignment();

    [GeneratedRegex(@"\b(?:sk|pk|rk)-[A-Za-z0-9_\-]{16,}|\bgh[pousr]_[A-Za-z0-9]{16,}|\bxox[abprs]-[A-Za-z0-9\-]{10,}|\bAIza[A-Za-z0-9_\-]{20,}", RegexOptions.None, 250)]
    private static partial Regex KnownKeyPrefix();

    [GeneratedRegex(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b", RegexOptions.None, 250)]
    private static partial Regex GuidValue();

    [GeneratedRegex(@"(?<![A-Za-z0-9+/_\-])[A-Za-z0-9+/_\-]{32,}={0,2}(?![A-Za-z0-9+/_\-])", RegexOptions.None, 250)]
    private static partial Regex LongToken();
}
