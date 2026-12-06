using System.Text.Json.Nodes;
using ForeverAtlas.Settings.SetupVault;
using System.Text.RegularExpressions;

namespace ForeverAtlas.Diagnostics.Redaction;

/// <summary>
/// The redaction ruleset shared by diagnostics sinks. Change a rule only together with <see cref="RulesetVersion"/>.
/// </summary>
public static partial class DiagnosticsRedaction
{
    public const string RulesetVersion = "6";
    public const string Redacted = "[redacted]";

    const int MaxTextLength = 2048;
    const RegexOptions Linear = RegexOptions.NonBacktracking | RegexOptions.CultureInvariant;
    static readonly string _home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile).TrimEnd('/', '\\');
    static readonly StringComparison _pathComparison = OperatingSystem.IsLinux() ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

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

    /// <summary>Discards a value whose source allows arbitrary private data, regardless of its format.</summary>
    public static string WithholdUntrustedText() => Redacted;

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
        if (key.Length > MaxTextLength || AddonSetupDetails.IsPrivateField(key)) return true;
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
            var result = text.Contains('%') ? Uri.UnescapeDataString(text) : text;
            result = HeaderTail().Replace(result, "$1" + Redacted);
            result = Assignment().Replace(result, "$1" + Redacted);
            result = ConnectionTail().Replace(result, "$1" + Redacted);
            result = HomePath().Replace(result, "~");
            result = ReplaceCurrentHome(result);
            result = QueryTail().Replace(result, "?" + Redacted);
            result = Url().Replace(result, match => StripUrl(match.Value));
            result = PrivateGamePath().Replace(result, "$1" + Redacted);
            result = AuthScheme().Replace(result, "$1 " + Redacted);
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

    static string ReplaceCurrentHome(string text)
    {
        if (_home.Length == 0) return text;
        for (var start = 0; (start = text.IndexOf(_home, start, _pathComparison)) >= 0; start += _home.Length)
        {
            if (start > 0 && char.IsLetterOrDigit(text[start - 1])) continue;
            var end = start + _home.Length;
            if (end == text.Length || IsPathBoundary(text[end])) return text[..start] + "~";
        }
        return text;
    }

    static bool IsPathBoundary(char value) => value is '/' or '\\' or '\'' or '"' or ')' or ']' || char.IsWhiteSpace(value);

    [GeneratedRegex(@"(?i)^(name|alias|account|player|realm|text|(character|player|account|display|realm)[_-]?(name|alias)|(?:proxy[_-]?)?authorization|(?:set[_-]?)?cookies?|x[-_].+)$|notes?$|comments?$|token|secret|password|passwd|credential|api[ _-]?key|client[ _-]?id|authorization[ _-]?(?:code|url)|code[ _-]?(?:verifier|challenge)|blizzard[ _-]?flow|oauth[ _-]?state|pairing[ _-]?code|private[ _-]?key", Linear, 250)]
    private static partial Regex SensitiveKey();

    [GeneratedRegex(@"\b[a-z][a-z0-9+.\-]*://[^\s""'<>]+", Linear | RegexOptions.IgnoreCase, 250)]
    private static partial Regex Url();

    [GeneratedRegex(@"^([^:]+://)[^/?#\s]+@", Linear, 250)]
    private static partial Regex UserInfo();

    [GeneratedRegex(@"\?[\s\S]*", Linear, 250)]
    private static partial Regex QueryTail();

    // Withhold the tail too: account/realm/character names may appear in subdirectories or filenames.
    [GeneratedRegex(@"(?i)(?:(?:file:///)?(?:[a-z]:[\\/]+|\\\\[^\\/\s]+[\\/]+)(?:Users|home|Documents and Settings)[\\/]+|(?:file://)?/(?:Users|home|Documents and Settings)[\\/]+|(?:file://)?/root\b)[\s\S]*", Linear, 250)]
    private static partial Regex HomePath();

    [GeneratedRegex(@"(?i)(\bWTF[\\/]+Account[\\/]+)[\s\S]*", Linear, 250)]
    private static partial Regex PrivateGamePath();

    [GeneratedRegex(@"(?i)(?:(\b(?:connection[ _-]?strings?|data source|server|host|database|initial catalog|dsn|driver|provider|user id|user ?name|uid)\s*[:=]\s*)|\b[a-z][a-z0-9 _-]*=[^;\r\n]*;[ \t]*[a-z][a-z0-9 _-]*=)[\s\S]*", Linear, 250)]
    private static partial Regex ConnectionTail();

    [GeneratedRegex(@"(?i)\b(bearer|basic)\s+[^\s""',;&]+", Linear, 250)]
    private static partial Regex AuthScheme();

    [GeneratedRegex(@"(?i)\b((?:(?:proxy-)?authorization|(?:set-)?cookie|x-[a-z0-9-]+)\b[""']?\s*[:=]\s*)[\s\S]*", Linear, 250)]
    private static partial Regex HeaderTail();

    [GeneratedRegex(@"(?i)\b([\w-]*(?:(?:api|access|private)[ _-]?key|token|secret|password|passwd|pwd|credentials?|authorization|cookies?|client[ _-]?id|authorization[ _-]?(?:code|url)|code[ _-]?(?:verifier|challenge)|blizzard[ _-]?flow|oauth[ _-]?state|pairing[ _-]?code|foreveratlas\.(?:device|lanSession|localSession)\.\d+|(?:character|realm|player|account)(?:[ _-]?(?:name|alias))?|notes?|comments?)[\w-]*[""']?\s*[:=]\s*)[\s\S]*", Linear, 250)]
    private static partial Regex Assignment();

    [GeneratedRegex(@"\b(?:sk|pk|rk)-[A-Za-z0-9_\-]{16,}|\bgh[pousr]_[A-Za-z0-9]{16,}|\bxox[abprs]-[A-Za-z0-9\-]{10,}|\bAIza[A-Za-z0-9_\-]{20,}", Linear, 250)]
    private static partial Regex KnownKeyPrefix();

    [GeneratedRegex(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b", Linear, 250)]
    private static partial Regex GuidValue();

    [GeneratedRegex(@"[A-Za-z0-9+/_\-]{32,}={0,2}", Linear, 250)]
    private static partial Regex LongToken();
}
