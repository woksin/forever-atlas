namespace ForeverAtlas.Characters.Journal.InGame;

public record QuickNoteZone(string Value) : ConceptAs<string>(Value)
{
    internal const int MaximumLength = 96;

    internal static bool IsValid(QuickNoteZone? zone) => zone is null ||
        (zone.Value is { Length: <= MaximumLength } text && !string.IsNullOrWhiteSpace(text) && !text.Any(char.IsControl));
}

/// <summary>Original game context, not changed when the journal text is edited.</summary>
public record InGameJournalNote(DateTimeOffset NotedAt, QuickNoteZone? Zone, QuickNoteSourceKey SourceKey)
{
    internal bool IsValid() => NotedAt.ToUnixTimeSeconds() > 0 && QuickNoteZone.IsValid(Zone) &&
        SourceKey is { Value: var key } && key != Guid.Empty;
}
