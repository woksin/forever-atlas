using System.Buffers;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace ForeverAtlas.Progression.EncounterPrep;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record EncounterPrepKey(string Instance, string Boss, string Build)
{
    public const int MaximumNameLength = 96;
    public const int MaximumBuildLength = 40;

    internal bool IsValid() => EncounterPrepNote.IsPlain(Instance, MaximumNameLength) &&
        EncounterPrepNote.IsPlain(Boss, MaximumNameLength) && EncounterPrepNote.IsPlain(Build, MaximumBuildLength) &&
        !string.Equals(Build.Trim(), "Unknown", StringComparison.OrdinalIgnoreCase);

    internal EncounterPrepKey Trimmed() => new(Instance.Trim(), Boss.Trim(), Build.Trim());

    internal EncounterPrepKey Identity() => new(Instance.ToUpperInvariant(), Boss.ToUpperInvariant(), Build.ToUpperInvariant());

    internal string Id()
    {
        var key = Identity();
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{key.Instance}\n{key.Boss}\n{key.Build}")));
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public record EncounterPrepNote(EncounterPrepKey Key, string Text)
{
    public const int MaximumTextLength = 1000;

    internal bool IsValid() => Key is not null && Key.IsValid() && IsPlain(Text, MaximumTextLength, multiline: true);

    internal EncounterPrepNote Trimmed() => new(Key.Trimmed(), Text.ReplaceLineEndings("\n").Trim());

    internal static bool IsPlain(string? value, int maximum, bool multiline = false)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maximum) return false;
        var remaining = value.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out var rune, out var consumed) != OperationStatus.Done) return false;
            remaining = remaining[consumed..];
            if (!IsTextRune(rune, multiline)) return false;
        }
        return true;
    }

    static bool IsTextRune(Rune rune, bool multiline) => (multiline && rune.Value is '\r' or '\n' or '\t') ||
        Rune.GetUnicodeCategory(rune) is not (UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.PrivateUse or
            UnicodeCategory.OtherNotAssigned or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator);
}
