using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Agenda.Resets;

/// <summary>
/// A recurring reset stated as a wall-clock rule in a named time zone. The rule, not a fixed number of
/// hours, decides each occurrence, so daylight saving changes move the UTC instant correctly.
/// </summary>
public record ResetRule(
    GameRegion Region,
    string Key,
    string Label,
    ResetCadence Cadence,
    DayOfWeek? Day,
    TimeOnly LocalTime,
    string TimeZoneId);

/// <summary>
/// Placeholder reset schedule per region. These rules are not verified against the game: they exist so
/// the agenda works end to end and must be checked in game before anyone plans around them.
/// </summary>
public static class ResetScheduleFixture
{
    public const string Version = "unverified-fixture-1";

    public const string Source = "Placeholder schedule, not verified in game";

    public static readonly IReadOnlyList<ResetRule> Rules =
    [
        new("US", "daily", "Daily reset", ResetCadence.Daily, null, new(8, 0), "America/Los_Angeles"),
        new("US", "weekly", "Weekly reset", ResetCadence.Weekly, DayOfWeek.Tuesday, new(8, 0), "America/Los_Angeles"),
        new("EU", "daily", "Daily reset", ResetCadence.Daily, null, new(5, 0), "Europe/Paris"),
        new("EU", "weekly", "Weekly reset", ResetCadence.Weekly, DayOfWeek.Wednesday, new(5, 0), "Europe/Paris")
    ];
}

/// <summary>
/// Finds the occurrences of a reset rule around a moment.
/// </summary>
public static class ResetOccurrences
{
    // A weekly rule recurs within seven days; one more day covers the day the search starts on.
    const int DaysToSearch = 8;

    public static DateTimeOffset? Next(ResetRule rule, DateTimeOffset now) =>
        Occurrences(rule, now, 1).Where(instant => instant > now).Select(instant => (DateTimeOffset?)instant).FirstOrDefault();

    public static DateTimeOffset? Previous(ResetRule rule, DateTimeOffset now) =>
        Occurrences(rule, now, -1).Where(instant => instant <= now).Select(instant => (DateTimeOffset?)instant).FirstOrDefault();

    static IEnumerable<DateTimeOffset> Occurrences(ResetRule rule, DateTimeOffset now, int step)
    {
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(rule.TimeZoneId, out var zone))
        {
            yield break;
        }

        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        for (var offset = 0; offset <= DaysToSearch; offset++)
        {
            var date = today.AddDays(offset * step);
            if (rule.Cadence == ResetCadence.Weekly && date.DayOfWeek != rule.Day)
            {
                continue;
            }

            var local = date.ToDateTime(rule.LocalTime);

            // A wall-clock time skipped by a daylight saving jump happens at the first valid time after it.
            while (zone.IsInvalidTime(local))
            {
                local = local.AddMinutes(30);
            }

            yield return new DateTimeOffset(local, zone.GetUtcOffset(local)).ToUniversalTime();
        }
    }
}
