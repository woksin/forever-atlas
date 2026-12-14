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
        text = MaskCharacterRealms(text);
        return Head(DiagnosticsRedaction.RedactText(text, _names), length);
    }

    internal string? Version(string? value) => value is { Length: > 0 and <= AddonErrorReport.MaximumVersion } &&
        VersionShape().IsMatch(value) && Apply(value, AddonErrorReport.MaximumVersion) == value ? value : null;

    internal string? AddonFolder(string? value) => value is not null && AddonErrorReport.FolderName().IsMatch(value) &&
        !PlayerIdentifier().IsMatch(value) && !MentionsPrivateName(value) ? value : null;

    static string MaskCharacterRealms(string text)
    {
        var frame = AddonFrame().Match(text);
        return CharacterRealm().Replace(text, candidate =>
        {
            while (frame.Success && frame.Index + frame.Length <= candidate.Index) frame = frame.NextMatch();
            var folder = frame.Groups[1];
            // Only the folder segment is exempt from the heuristic; known names were already checked in the whole sample.
            var inAddonFolder = folder.Success && candidate.Index >= folder.Index && candidate.Index + candidate.Length <= folder.Index + folder.Length;
            return inAddonFolder ? candidate.Value : DiagnosticsRedaction.Redacted;
        });
    }

    bool MentionsPrivateName(string text)
    {
        var normalized = text.Normalize();
        return _names.Any(name => normalized.Contains(name, StringComparison.OrdinalIgnoreCase));
    }

    static string Head(string text, int length) => text.Length <= length ? text : text[..(char.IsHighSurrogate(text[length - 1]) ? length - 1 : length)];

    [GeneratedRegex(@"(?:[a-z]:[/\\]|\\\\|\\Users\\|/(?:Users|home|Volumes)/|(?:\A|[\s'""(@\[=:,<|{])/)[^\r\n]*", Linear | RegexOptions.IgnoreCase)]
    private static partial Regex LocalPath();

    [GeneratedRegex(@"(?:\A|[^\p{L}\p{N}_])Interface[/\\]AddOns[/\\]([^/\\\r\n]+)[/\\]", Linear | RegexOptions.IgnoreCase)]
    internal static partial Regex AddonFrame();

    [GeneratedRegex(@"\b[\p{Lu}\p{Lo}][\p{L}\p{M}]{0,23}-\p{L}[\p{L}\p{M}'’]{0,31}\b", Linear)]
    private static partial Regex CharacterRealm();

    [GeneratedRegex(@"\b(?:Player-[0-9]+-[0-9a-f]+|[\p{L}\p{M}\p{N}_]{1,24}#[0-9]{4,10})\b", Linear | RegexOptions.IgnoreCase)]
    private static partial Regex PlayerIdentifier();

    [GeneratedRegex(@"\A[vr]?[0-9]+(?:\.[0-9]+)*(?:[-+][a-z0-9]+(?:[.+-][a-z0-9]+)*)?\z", Linear | RegexOptions.IgnoreCase)]
    private static partial Regex VersionShape();

    [GeneratedRegex(@"%[0-9a-fA-F]{2}", Linear)]
    private static partial Regex EncodedByte();
}
