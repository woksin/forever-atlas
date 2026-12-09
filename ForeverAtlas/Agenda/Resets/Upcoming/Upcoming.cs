using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Agenda.Resets.Upcoming;

/// <summary>
/// The next occurrence of a regional reset as a UTC instant, with the rule it was computed from. A null
/// instant means the rule's time zone is not available on this machine, so the reset is unknown.
/// </summary>
[ReadModel]
public record RegionalReset(
    GameRegion Region,
    ResetKey Key,
    string Label,
    ResetCadence Cadence,
    string Rule,
    DateTimeOffset? NextAt,
    DateTimeOffset? PreviousAt,
    bool IsVerified,
    string Source,
    string ScheduleVersion)
{
    public static ISubject<IEnumerable<RegionalReset>> PvpWeeklyResetWindows(TimeProvider clock) =>
        Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1))
            .Select(_ => UpcomingResets(clock).Where(row => row.Cadence == ResetCadence.Weekly))
            .AsLiveQuery();

    public static IEnumerable<RegionalReset> UpcomingResets(TimeProvider clock)
    {
        var now = clock.GetUtcNow();
        return [.. ResetScheduleFixture.Rules.Select(rule => new RegionalReset(
            rule.Region,
            new(rule.Key),
            rule.Label,
            rule.Cadence,
            $"{(rule.Cadence == ResetCadence.Weekly ? $"{rule.Day}s" : "Every day")} at {rule.LocalTime:HH\\:mm} {rule.TimeZoneId}",
            ResetOccurrences.Next(rule, now),
            ResetOccurrences.Previous(rule, now),
            false,
            ResetScheduleFixture.Source,
            ResetScheduleFixture.Version))];
    }
}
