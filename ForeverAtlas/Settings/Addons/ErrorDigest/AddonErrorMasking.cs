using System.Text.RegularExpressions;
using ForeverAtlas.Diagnostics.Redaction;

namespace ForeverAtlas.Settings.Addons.ErrorDigest;

/// <summary>Shared privacy rules for Connector samples and untrusted digests received by the app.</summary>
internal sealed partial class AddonErrorMasking(IEnumerable<string> privateNames)
{
    const RegexOptions Linear = RegexOptions.CultureInvariant | RegexOptions.NonBacktracking;
    readonly string[] _names = privateNames.Where(name => !string.IsNullOrWhiteSpace(name))
        .Select(name => name.Trim().Normalize()).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    internal string Apply(string original, int length)
    {
        // Mask the full retained window before taking the much shorter outgoing sample.
        var window = Head(original, 2048);
        var decoded = window.Contains('%') ? Uri.UnescapeDataString(window) : window;
        if (EncodedByte().IsMatch(decoded) || MentionsPrivateName(decoded)) return DiagnosticsRedaction.Redacted;

        // Drop the rest of path-bearing lines to cover unquoted directories containing spaces.
        var text = LocalPath().Replace(decoded, DiagnosticsRedaction.Redacted);
        text = PlayerIdentifier().Replace(text, DiagnosticsRedaction.Redacted);
        text = CharacterRealm().Replace(text, DiagnosticsRedaction.Redacted);
        return Head(DiagnosticsRedaction.RedactText(text, _names), length);
    }

    internal string? Version(string? value) => value is { Length: > 0 and <= AddonErrorReport.MaximumVersion } &&
        VersionShape().IsMatch(value) && Apply(value, AddonErrorReport.MaximumVersion) == value ? value : null;

    internal bool IsAddonFolder(string value) => AddonErrorReport.FolderName().IsMatch(value) &&
        !PlayerIdentifier().IsMatch(value) && !MentionsPrivateName(value);

    bool MentionsPrivateName(string text)
    {
        var normalized = text.Normalize();
        return _names.Any(name => normalized.Contains(name, StringComparison.OrdinalIgnoreCase));
    }

    static string Head(string text, int length) => text.Length <= length ? text : text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];

    [GeneratedRegex(@"(?:[a-z]:[/\\]|\\\\|\\Users\\|/(?:Users|home|Volumes)/|(?:\A|[\s'""(@\[=:,<|{])/)[^\r\n]*", Linear | RegexOptions.IgnoreCase)]
    private static partial Regex LocalPath();

    [GeneratedRegex(@"\b\p{L}[\p{L}\p{M}]{0,23}-\p{L}[\p{L}\p{M}'’]{0,31}\b", Linear)]
    internal static partial Regex CharacterRealm();

    [GeneratedRegex(@"\b(?:Player-[0-9]+-[0-9a-f]+|[\p{L}\p{M}\p{N}_]{1,24}#[0-9]{4,10})\b", Linear | RegexOptions.IgnoreCase)]
    private static partial Regex PlayerIdentifier();

    [GeneratedRegex(@"\A[vr]?[0-9]+(?:\.[0-9]+)*(?:[-+][a-z0-9]+(?:[.+-][a-z0-9]+)*)?\z", Linear | RegexOptions.IgnoreCase)]
    private static partial Regex VersionShape();

    [GeneratedRegex(@"%[0-9a-fA-F]{2}", Linear)]
    private static partial Regex EncodedByte();
}
