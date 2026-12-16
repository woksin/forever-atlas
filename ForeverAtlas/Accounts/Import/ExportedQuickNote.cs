using ForeverAtlas.Characters.Journal;
using ForeverAtlas.Characters.Journal.InGame;

namespace ForeverAtlas.Accounts.Import;

/// <summary>A verbatim, private note from the player's own addon export.</summary>
public record ExportedQuickNote(JournalNoteText Text, DateTimeOffset NotedAt, QuickNoteZone? Zone)
{
    internal const int MaximumTextLength = 500;
    internal const int MaximumNotes = 25;

    internal bool IsValid() => Text?.Value is { Length: <= MaximumTextLength } text && !string.IsNullOrWhiteSpace(text) &&
        !text.Any(char.IsControl) && NotedAt.ToUnixTimeSeconds() > 0 && NotedAt.Ticks % TimeSpan.TicksPerSecond == 0 && QuickNoteZone.IsValid(Zone);
}
