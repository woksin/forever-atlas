namespace ForeverAtlas.Characters.Journey;

/// <summary>
/// The kinds of journey moments the app understands. Append new kinds at the end: stored events keep the numbers.
/// </summary>
public enum JourneyMomentKind
{
    LevelReached = 0,
    Died = 1,
    ZoneFirstVisited = 2,
    SubZoneFirstVisited = 3,
    QuestTurnedIn = 4,
    BossKilled = 5
}

/// <summary>
/// One dated moment in a character's journey. Never carries another player's name.
/// </summary>
/// <param name="Key">Stable per-moment key derived from the moment's content, so the same moment is recorded once.</param>
/// <param name="Kind">What happened.</param>
/// <param name="OccurredAt">When it happened in the game, as reported by the source.</param>
/// <param name="Subject">Zone, quest or boss name, or the creature that killed the character. Absent for levels and other deaths.</param>
/// <param name="Number">The level, quest or boss id, or the killer's level.</param>
/// <param name="Detail">Extra cause, such as drowning or falling for a death.</param>
public record JourneyMoment(string Key, JourneyMomentKind Kind, DateTimeOffset OccurredAt, string? Subject, int? Number, string? Detail);

/// <summary>
/// How many moments of a kind a file holds, and how many of them the character does not have yet.
/// </summary>
public record JourneyKindCount(JourneyMomentKind Kind, int Total, int New);

/// <summary>
/// Source events that were left out, with the reason as a label, and how many.
/// </summary>
public record JourneySkippedKind(string Label, int Count);
