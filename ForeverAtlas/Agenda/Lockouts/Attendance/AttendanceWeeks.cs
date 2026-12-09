using ForeverAtlas.Agenda.Resets;
using ForeverAtlas.Characters.Roster.Directory;

namespace ForeverAtlas.Agenda.Lockouts.Attendance;

static class AttendanceWeeks
{
    const int WeeksPerPeriod = 12;

    internal static RaidAttendance For(RaidAttendance attendance, CharacterDirectoryEntry? owner, RaidAttendanceEvidence? evidence)
    {
        if (owner is not { IsDemo: false }) return attendance;

        var rule = ResetScheduleFixture.Rules.SingleOrDefault(rule => rule.Cadence == ResetCadence.Weekly && rule.Region == owner.Region);
        (DateTimeOffset Start, DateTimeOffset End)[] weeks = rule is null ? [] : Period(rule, attendance.AsOf, attendance.Period).ToArray();
        if (weeks.Length == 0) return attendance with { IsAvailable = true };

        var captures = (evidence?.Captures ?? []).Where(capture => capture.At <= attendance.AsOf).ToArray();
        var rows = weeks.Select(week => Week(week.Start, week.End, captures.Where(capture => capture.At >= week.Start && capture.At < week.End))).ToArray();
        return attendance with
        {
            IsAvailable = true,
            ScheduleVersion = ResetScheduleFixture.Version,
            NotObservedWeeks = rows.Count(week => week.CapturedAt is null),
            HasEarlier = attendance.Period < RaidAttendance.MaxPeriod && captures.Any(capture => capture.At < weeks[^1].Start),
            Weeks = rows
        };
    }

    static IEnumerable<(DateTimeOffset Start, DateTimeOffset End)> Period(ResetRule rule, DateTimeOffset asOf, int period)
    {
        if (ResetOccurrences.Next(rule, asOf) is not { } end) yield break;
        var offset = period * WeeksPerPeriod;
        for (var index = 0; index < offset + WeeksPerPeriod; index++)
        {
            // Walk the local wall-clock rule rather than subtracting seven UTC days across daylight saving changes.
            if (ResetOccurrences.Previous(rule, end.AddTicks(-1)) is not { } start) yield break;
            if (index >= offset) yield return (start, end);
            end = start;
        }
    }

    static RaidAttendanceWeek Week(DateTimeOffset start, DateTimeOffset end, IEnumerable<RaidAttendanceCapture> captures)
    {
        var observed = captures.ToArray();
        var raids = observed.Where(capture => capture.Raid is not null).GroupBy(capture => RaidKey(capture.Raid!)).Select(Raid)
            .OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.InstanceId)
            .ThenBy(row => row.DifficultyId).ThenBy(row => row.Difficulty, StringComparer.OrdinalIgnoreCase);
        return new(start, end, observed.Select(capture => (DateTimeOffset?)capture.At).Max(), [.. raids]);
    }

    static CapturedRaid RaidKey(CapturedRaid raid) => new(raid.Name?.ToUpperInvariant(), raid.Name is null ? raid.InstanceId : null,
        raid.DifficultyId, raid.DifficultyId is null ? raid.Difficulty?.ToUpperInvariant() : null);

    static RaidAttendanceRow Raid(IGrouping<CapturedRaid, RaidAttendanceCapture> captures)
    {
        var entry = captures.Where(capture => capture.EntryRecordId is not null).MaxBy(capture => capture.At);
        var lockout = captures.Where(capture => capture.EntryRecordId is null).MaxBy(capture => capture.At);
        var label = (entry?.Raid ?? lockout?.Raid)!;
        return new(label.Name, label.InstanceId, label.DifficultyId, label.Difficulty ?? lockout?.Raid?.Difficulty, entry?.At, lockout?.At);
    }
}
