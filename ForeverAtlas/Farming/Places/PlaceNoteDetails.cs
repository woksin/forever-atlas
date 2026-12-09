using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using FluentValidation;

namespace ForeverAtlas.Farming.Places;

public record PlaceNoteId(Guid Value) : ConceptAs<Guid>(Value)
{
    public static readonly PlaceNoteId NotSet = new(Guid.Empty);
}

public record PlaceZone(string Value) : ConceptAs<string>(Value)
{
    [return: NotNullIfNotNull(nameof(value))]
    public static implicit operator PlaceZone?(string? value) => value is null ? null : new(value);
}

public record MapPercent(decimal Value) : ConceptAs<decimal>(Value);

public record PlaceNoteText(string Value) : ConceptAs<string>(Value);

public record PlaceNoteDetails(PlaceZone Zone, MapPercent? X, MapPercent? Y, PlaceNoteText Note, PlaceAttachment? Attachment)
{
    public const int MaxZoneLength = 80;
    public const int MaxNoteLength = 400;
    public const int MaxAttachmentLength = 100;

    // Keep a whole /way command within the existing TomTom paste budget without cutting a UTF-8 code point.
    const int MaxChatBytes = 240;

    internal PlaceNoteDetails Normalized() => this with
    {
        Zone = new(SingleLine(Zone.Value)),
        Note = new(Note.Value.Trim()),
        Attachment = Attachment is { } attachment ? attachment with { Key = attachment.Key.Trim() } : null
    };

    internal string? WayLine()
    {
        if (X is not { } x || Y is not { } y) return null;
        var prefix = $"/way {Zone.Value} {ChatNumber(x)} {ChatNumber(y)}";
        var label = SingleLine(Note.Value, MaxChatBytes - Encoding.UTF8.GetByteCount(prefix) - 1);
        return label.Length == 0 ? prefix : $"{prefix} {label}";
    }

    static string ChatNumber(MapPercent value) => value.Value.ToString("0.############################", CultureInfo.InvariantCulture);

    static string SingleLine(string text, int budget = int.MaxValue)
    {
        var result = new StringBuilder(text.Length);
        var space = false;
        foreach (var rune in text.EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(rune) || UnsafeInChat(rune))
            {
                space = result.Length > 0;
                continue;
            }

            budget -= rune.Utf8SequenceLength + (space ? 1 : 0);
            if (budget < 0) break;
            if (space) result.Append(' ');
            result.Append(rune.ToString());
            space = false;
        }

        return result.ToString();
    }

    internal static bool UnsafeInChat(Rune rune) => rune.Value is '|' or ';' or '/' ||
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;
}

internal sealed class PlaceNoteDetailsValidator : AbstractValidator<PlaceNoteDetails>
{
    public PlaceNoteDetailsValidator()
    {
        RuleFor(details => details.Zone).Must(ValidZone);
        RuleFor(details => details.Note).Must(note => note?.Value is { Length: <= PlaceNoteDetails.MaxNoteLength } text && !string.IsNullOrWhiteSpace(text));
        RuleFor(details => details.X).Must(InMapRange);
        RuleFor(details => details.Y).Must(InMapRange);
        RuleFor(details => details.Attachment).Must(ValidAttachment);
    }

    static bool ValidZone(PlaceZone? zone)
    {
        if (zone?.Value is not { Length: <= PlaceNoteDetails.MaxZoneLength } text || string.IsNullOrWhiteSpace(text)) return false;
        if (Encoding.UTF8.GetByteCount(text) > 160) return false;
        foreach (var rune in text.EnumerateRunes())
        {
            if (PlaceNoteDetails.UnsafeInChat(rune)) return false;
        }

        // TomTom reads a first word of reset, list, arrow or local, or a leading #, as a subcommand of /way.
        var first = text.TrimStart().Split(' ', 2)[0];
        return !first.StartsWith('#') && !_wayCommands.Contains(first);
    }

    static readonly HashSet<string> _wayCommands = new(["reset", "list", "arrow", "local"], StringComparer.OrdinalIgnoreCase);

    static bool InMapRange(MapPercent? coordinate) => coordinate is null || coordinate.Value is >= 0 and <= 100;

    static bool ValidAttachment(PlaceAttachment? attachment)
    {
        if (attachment is null) return true;
        if (!ValidKeyText(attachment.Key)) return false;
        var key = attachment.Key.Trim();
        return attachment.Kind switch
        {
            PlaceAttachmentKind.Goal => ValidGoalKey(key),
            PlaceAttachmentKind.Item => ValidItemKey(key),
            PlaceAttachmentKind.Rare or PlaceAttachmentKind.Vendor or PlaceAttachmentKind.FarmSpot => true,
            _ => false
        };
    }

    static bool ValidKeyText(string? key) => key is { Length: <= PlaceNoteDetails.MaxAttachmentLength } &&
        !string.IsNullOrWhiteSpace(key) && !key.Any(char.IsControl);

    static bool ValidGoalKey(string key) => Guid.TryParseExact(key, "D", out var goal) && goal != Guid.Empty && key == goal.ToString("D");

    static bool ValidItemKey(string key) => int.TryParse(key, NumberStyles.None, CultureInfo.InvariantCulture, out var item) &&
        item > 0 && key == item.ToString(CultureInfo.InvariantCulture);
}
