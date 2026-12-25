using System.Globalization;
using System.Text;
using System.Text.Json;

namespace ForeverAtlas.Connector;

/// <summary>The advice exports the Connector may request.</summary>
internal enum AddonExportKind
{
    Goals,
    Targets,
    TooltipPrices,
    FarmPace,
    LevelSplits
}

/// <summary>What the app answered to an export request.</summary>
internal abstract record AddonExport
{
    internal const int MaxBytes = 256 * 1024;
    internal const int MaxRefusalBytes = 64 * 1024;
    internal const int MaxReasons = 8;
    internal const int MaxReasonLength = 200;
    internal const string WithheldReason = "The app refused this character's export.";

    AddonExport() { }

    /// <summary>The exported document, exactly as sent.</summary>
    internal sealed record Document(byte[] Content) : AddonExport;

    /// <summary>The app cannot make this export now. It may give no reasons.</summary>
    internal sealed record Refused(string[] Reasons) : AddonExport;

    internal static string RouteFor(AddonExportKind kind) => kind switch
    {
        AddonExportKind.Goals => "/api/addon/goals/export",
        AddonExportKind.Targets => "/api/addon/targets/export",
        AddonExportKind.TooltipPrices => "/api/addon/tooltip-prices/export",
        AddonExportKind.FarmPace => "/api/addon/farm-pace/export",
        AddonExportKind.LevelSplits => "/api/addon/level-splits/export",
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    internal static string[] ReasonsFrom(JsonElement refusal, string characterKey) => refusal.ValueKind != JsonValueKind.Array ? [] :
        [.. refusal.EnumerateArray().Where(reason => reason.ValueKind == JsonValueKind.String)
            .Select(reason => Printable(reason.GetString()!, characterKey)).Where(reason => reason.Length > 0).Take(MaxReasons)];

    static string Printable(string reason, string characterKey)
    {
        var text = WithoutControls(reason);
        // Compare before shortening, and also without control characters, so no part of the key gets through.
        if (Mentions(reason, characterKey) || Mentions(text, WithoutControls(characterKey))) return WithheldReason;
        if (text.Length <= MaxReasonLength) return text;
        return text[..(char.IsHighSurrogate(text[MaxReasonLength - 1]) ? MaxReasonLength - 1 : MaxReasonLength)];
    }

    static bool Mentions(string text, string key) => key.Length > 0 && text.Contains(key, StringComparison.OrdinalIgnoreCase);

    static string WithoutControls(string text)
    {
        var printable = new StringBuilder(text.Length);
        foreach (var character in text)
            if (char.GetUnicodeCategory(character) is not (UnicodeCategory.Control or UnicodeCategory.Format or
                UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)) printable.Append(character);
        return printable.ToString().Trim();
    }
}
