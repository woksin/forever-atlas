using System.Globalization;
using ForeverAtlas.Ledger.Statement.Period;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Statement.Review;

public record LedgerReviewSample(long NetCopper, int Count);

public record LedgerReviewWeek(string Start, string End, LedgerReviewSample Sample);

/// <summary>
/// Current ledger block, previous equal-length range and highest recorded completed ISO week.
/// All three use the same untruncated stream of counted cash flows.
/// </summary>
[ReadModel]
public record LedgerReview(LedgerPeriod Current, LedgerReviewSample? Previous = null, LedgerReviewWeek? Best = null)
{
    public static ISubject<LedgerReview> RealizedLedgerReview(
        WorkspaceId workspaceId, string startDate, string endDate, string timeZoneId, IReadModels rm, TimeProvider clock)
    {
        if (!LedgerPeriod.TryRange(startDate, endDate, out var start, out var end))
        {
            return new BehaviorSubject<LedgerReview>(new(new LedgerPeriod(null, [], LedgerPeriod.InvalidRange)));
        }

        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            return new BehaviorSubject<LedgerReview>(new(new LedgerPeriod(null, [], LedgerPeriod.InvalidZone)));
        }

        return LedgerStatement.ObserveWorkspace(workspaceId, rm, (entries, sessions, trades, reconciliation, auctionMail, journalator) =>
            Summarize(LedgerMath.Lines(entries, sessions, trades, reconciliation, auctionMail, journalator), start, end, zone, clock.GetUtcNow()));
    }

    static LedgerReview Summarize(IEnumerable<LedgerLine> lines, DateOnly start, DateOnly end, TimeZoneInfo zone, DateTimeOffset now)
    {
        var days = LedgerPeriod.CountedDays(lines, zone, now).ToArray();
        var current = LedgerPeriod.Summarize(days.Where(item => item.Day >= start && item.Day <= end).Select(item => item.Line));
        var previousStart = start.DayNumber - (end.DayNumber - start.DayNumber + 1);
        var previous = previousStart < 0 ? null
            : Sample(days.Where(item => item.Day.DayNumber >= previousStart && item.Day < start).Select(item => item.Line));
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        return new(current, previous, BestWeek(days, MondayOf(today)));
    }

    static LedgerReviewWeek? BestWeek(IEnumerable<(DateOnly Day, LedgerLine Line)> days, DateOnly before)
    {
        var best = days.Where(item => item.Day < before)
            .GroupBy(item => MondayOf(item.Day))
            .Select(week => (Start: week.Key, Sample: new LedgerReviewSample(week.Sum(item => item.Line.SignedCopper), week.Count())))
            .OrderByDescending(week => week.Sample.NetCopper)
            .ThenByDescending(week => week.Start)
            .FirstOrDefault();
        return best.Sample is null ? null : new(DateLabel(best.Start), DateLabel(best.Start.AddDays(6)), best.Sample);
    }

    static LedgerReviewSample? Sample(IEnumerable<LedgerLine> lines)
    {
        var items = lines.ToArray();
        return items.Length == 0 ? null : new(items.Sum(line => line.SignedCopper), items.Length);
    }

    static DateOnly MondayOf(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    static string DateLabel(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
