using System.Globalization;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Inventory.Holdings;
using AttendanceRead = ForeverAtlas.Agenda.Lockouts.Attendance.RaidAttendance;

namespace ForeverAtlas.Advisor.Tools.WorkspaceReads;

internal sealed partial class WorkspaceReads
{
    public async Task<RaidAttendanceObservations?> RaidAttendance(WorkspaceToolScope scope, RaidAttendanceSelection selection, CancellationToken token)
    {
        var attendance = await First(AttendanceRead.RaidAttendanceForCharacter(scope.WorkspaceId, selection.CharacterId, selection.Period, _models, _clock), token);
        if (!attendance.IsAvailable) return null;

        var provenance = new Provenance("Forever Atlas addon raid observations", attendance.AsOf);
        var weeks = attendance.Weeks.Select(week => AttendanceWeek(selection.CharacterId, week, attendance.AsOf));
        var raids = attendance.Weeks.SelectMany(week => week.Raids.Select(raid => AttendedRaid(scope, attendance, week, raid)));
        return new(attendance.Period, attendance.ScheduleVersion, attendance.NotObservedWeeks, attendance.HasEarlier,
            Observations(weeks, selection.Page, provenance), Observations(raids, selection.Page, provenance));
    }

    static ScreenObservation AttendanceWeek(Guid id, RaidAttendanceWeek week, DateTimeOffset asOf) => new(
        string.Create(CultureInfo.InvariantCulture, $"raid-week:{id:D}:{week.StartsAt.UtcTicks}"), "resetWeek", week.CapturedAt is null ? Knowledge.Unknown : Knowledge.Known,
        new { CharacterId = id, week.StartsAt, week.EndsAt, week.CapturedAt },
        [SourceAge("Latest dated addon capture", asOf, week.CapturedAt)]);

    static ScreenObservation AttendedRaid(WorkspaceToolScope scope, AttendanceRead attendance, RaidAttendanceWeek week, RaidAttendanceRow raid)
    {
        var id = attendance.CharacterId.Value;
        var key = ObservationIdentifier.For("raid-attendance", scope.WorkspaceId, id.ToString("D"),
            week.StartsAt.UtcTicks.ToString(CultureInfo.InvariantCulture), raid.Name?.ToUpperInvariant() ?? "",
            raid.Name is null ? raid.InstanceId?.ToString(CultureInfo.InvariantCulture) ?? "" : "",
            raid.DifficultyId?.ToString(CultureInfo.InvariantCulture) ?? "",
            raid.DifficultyId is null ? raid.Difficulty?.ToUpperInvariant() ?? "" : "");
        return new($"raid-attendance:{key}", "raidObservation", Knowledge.Known,
            new { CharacterId = id, WeekStartsAt = week.StartsAt, Name = ClipText(raid.Name), raid.InstanceId, raid.DifficultyId,
                Difficulty = ClipText(raid.Difficulty), raid.EnteredAt, raid.LockoutSeenAt },
            [SourceAge("Addon raid entry", attendance.AsOf, raid.EnteredAt), SourceAge("Addon raid lockout", attendance.AsOf, raid.LockoutSeenAt)]);
    }
}

internal sealed record RaidAttendanceSelection(Guid CharacterId, int Period, int Page);

internal sealed record RaidAttendanceObservations(int Period, string? UnverifiedScheduleVersion, int? NotObservedWeeks, bool HasEarlier,
    ObservationPage<ScreenObservation> Weeks, ObservationPage<ScreenObservation> Raids);
