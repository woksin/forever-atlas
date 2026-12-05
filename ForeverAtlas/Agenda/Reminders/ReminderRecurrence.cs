using System.Globalization;

namespace ForeverAtlas.Agenda.Reminders;

/// <summary>A player-entered wall-clock rule. The start date anchors the interval in the named IANA zone.</summary>
public record ReminderRecurrence(string StartDate, string LocalTime, string TimeZoneId, int IntervalDays);

internal sealed record ReminderSchedule(DateOnly Start, TimeOnly Time, TimeZoneInfo Zone, int IntervalDays)
{
    internal const int MaximumIntervalDays = 365;

    internal static ReminderSchedule? Parse(ReminderRecurrence? rule) =>
        rule is { IntervalDays: >= 1 and <= MaximumIntervalDays, TimeZoneId.Length: > 0 and <= 128 }
        && DateOnly.TryParseExact(rule.StartDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var start)
        && TimeOnly.TryParseExact(rule.LocalTime, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time)
        && TimeZoneInfo.TryFindSystemTimeZoneById(rule.TimeZoneId, out var zone)
        && (zone.HasIanaId || rule.TimeZoneId == "UTC")
            ? new(start, time, zone, rule.IntervalDays)
            : null;

    internal DateTimeOffset? FirstAfter(DateTimeOffset after)
    {
        var localDay = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(after, Zone).DateTime).DayNumber;
        // Start one day back to include a nominal date that moved across midnight in a time-zone gap.
        var elapsed = Math.Max(0, localDay - Start.DayNumber - 1);
        var firstDay = Start.DayNumber + elapsed / IntervalDays * IntervalDays;
        for (var day = firstDay; day <= DateOnly.MaxValue.DayNumber; day += IntervalDays)
        {
            if (Resolve(DateOnly.FromDayNumber(day)) is { } occurrence && occurrence > after) return occurrence;
        }
        return null;
    }

    DateTimeOffset? Resolve(DateOnly date)
    {
        var local = date.ToDateTime(Time);
        // Some zones have skipped an entire calendar day. Also cap the search near DateTime.MaxValue.
        var minutes = Math.Min(1440L, (DateTime.MaxValue.Ticks - local.Ticks) / TimeSpan.TicksPerMinute);
        for (var i = 0; i < minutes && Zone.IsInvalidTime(local); i++) local = local.AddMinutes(1);
        if (Zone.IsInvalidTime(local)) return null;

        // For the repeated wall time, the larger UTC offset gives the earlier instant.
        var offset = Zone.IsAmbiguousTime(local) ? Zone.GetAmbiguousTimeOffsets(local).Max() : Zone.GetUtcOffset(local);
        var utcTicks = local.Ticks - offset.Ticks;
        return utcTicks >= DateTime.MinValue.Ticks && utcTicks <= DateTime.MaxValue.Ticks ? new DateTimeOffset(utcTicks, TimeSpan.Zero) : null;
    }
}
