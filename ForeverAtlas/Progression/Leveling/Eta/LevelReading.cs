using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;

namespace ForeverAtlas.Progression.Leveling.Eta;

/// <summary>A level at an actual observation time. An unavailable or conflicting level is a gap.</summary>
public record LevelReading(DateTimeOffset At, int? Value)
{
    internal static LevelReading[] From(IEnumerable<ObservedProgressSnapshot> snapshots, IEnumerable<JourneyMoment> journey) =>
        [.. snapshots.Select(snapshot => new LevelReading(snapshot.At, snapshot.Level is > 0 ? snapshot.Level : null))
            .Concat(journey.Where(moment => moment is { Kind: JourneyMomentKind.LevelReached, Number: > 0 })
                .Select(moment => new LevelReading(moment.OccurredAt, moment.Number)))
            .GroupBy(reading => reading.At)
            .Select(group => new LevelReading(group.Key, SingleObservedLevel(group)))
            .OrderBy(reading => reading.At).TakeLast(200)];

    static int? SingleObservedLevel(IEnumerable<LevelReading> readings)
    {
        var levels = readings.Select(reading => reading.Value).OfType<int>().Distinct().Take(2).ToArray();
        return levels.Length == 1 ? levels[0] : null;
    }
}
