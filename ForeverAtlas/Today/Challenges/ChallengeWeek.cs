using System.Globalization;
using ForeverAtlas.Recap.WeeklyReview;

namespace ForeverAtlas.Today.Challenges;

/// <summary>As in Recap, a week starts on Monday in the viewing time zone.</summary>
internal readonly record struct ChallengeWeek(DateOnly Monday, TimeZoneInfo Zone)
{
    internal ReviewWeekStart Key => new(Monday.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
    internal DateTimeOffset Start => Midnight(Monday);
    internal DateTimeOffset End => Midnight(Monday.AddDays(7));

    internal static ChallengeWeek Current(DateTimeOffset now, TimeZoneInfo zone)
    {
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        return new(day.AddDays(-(((int)day.DayOfWeek + 6) % 7)), zone);
    }

    internal static bool TryParse(ReviewWeekStart? key, out DateOnly monday) =>
        DateOnly.TryParseExact(key?.Value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out monday) &&
        monday.DayOfWeek == DayOfWeek.Monday && monday > DateOnly.MinValue && monday < DateOnly.MaxValue.AddDays(-7);

    internal static TimeZoneInfo? FindZone(string? id) => id is { Length: > 0 and <= 128 } &&
        TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone) ? zone : null;

    internal ChallengeWeek Earlier(int weeks) => new(Monday.AddDays(-7 * weeks), Zone);

    internal DateOnly LocalDay(DateTimeOffset at) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, Zone).DateTime);

    internal bool Includes(DateTimeOffset at, DateTimeOffset now) => at <= now && LocalDay(at) >= Monday && LocalDay(at) < Monday.AddDays(7);

    DateTimeOffset Midnight(DateOnly day)
    {
        var midnight = day.ToDateTime(TimeOnly.MinValue);
        return new(midnight, Zone.GetUtcOffset(midnight));
    }
}
