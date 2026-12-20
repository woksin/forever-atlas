using System.Globalization;

namespace ForeverAtlas.Recap.Chapter;

/// <summary>An inclusive range of player-local calendar days, not a fixed number of UTC hours.</summary>
internal sealed record ChapterSpan(DateOnly Start, DateOnly End, TimeZoneInfo Zone)
{
    internal int Days => End.DayNumber - Start.DayNumber + 1;

    internal DateOnly DayOf(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, Zone).DateTime);

    internal bool Includes(DateTimeOffset at) => IncludesDay(DayOf(at));

    internal ChapterCoverage Coverage(IEnumerable<DateTimeOffset> dates) =>
        new(dates.Select(DayOf).Where(IncludesDay).Distinct().Count(), Days);

    bool IncludesDay(DateOnly day) => day >= Start && day <= End;

    internal static ChapterSpan? Parse(string startDate, string endDate, string timeZoneId, DateTimeOffset now)
    {
        if (!TryDay(startDate, out var start) || !TryDay(endDate, out var end) || start > end) return null;
        if (PlayerZone(timeZoneId) is not { } zone) return null;

        var span = new ChapterSpan(start, end, zone);
        return end <= span.DayOf(now) ? span : null;
    }

    static bool TryDay(string text, out DateOnly day) =>
        DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out day);

    internal static TimeZoneInfo? PlayerZone(string timeZoneId)
    {
        if (timeZoneId is not { Length: > 0 and <= 128 }) return null;
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone)) return null;
        return zone.HasIanaId || timeZoneId == "UTC" ? zone : null;
    }
}
