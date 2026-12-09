using System.Globalization;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Ledger.Statement.Period;

/// <summary>
/// Realized ledger totals for a local date range, independent of the statement's recent-line display limit.
/// A period with no counted lines has no net, rather than a net of zero.
/// </summary>
[ReadModel]
public record LedgerPeriod(long? NetCopper, IEnumerable<LedgerCategoryTotal> ByCategory, string? InputError = null)
{
    internal const string InvalidRange = "Choose a range of up to seven calendar dates.";
    internal const string InvalidZone = "Enter a recognized time zone.";

    public static ISubject<LedgerPeriod> RealizedLedgerInPeriod(
        WorkspaceId workspaceId, LedgerCalendarDate startDate, string endDate, string timeZoneId, IReadModels rm, TimeProvider clock)
    {
        if (!TryRange(startDate?.Value ?? string.Empty, endDate, out var start, out var end))
        {
            return new BehaviorSubject<LedgerPeriod>(new(null, [], InvalidRange));
        }

        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            return new BehaviorSubject<LedgerPeriod>(new(null, [], InvalidZone));
        }

        return LedgerStatement.ObserveWorkspace(workspaceId, rm, (entries, sessions, trades, reconciliation, auctionMail, journalator) =>
            Summarize(CountedDays(LedgerMath.Lines(entries, sessions, trades, reconciliation, auctionMail, journalator), zone, clock.GetUtcNow())
                .Where(item => item.Day >= start && item.Day <= end).Select(item => item.Line)));
    }

    internal static bool TryRange(string startDate, string endDate, out DateOnly start, out DateOnly end)
    {
        var validStart = TryDate(startDate, out start);
        return TryDate(endDate, out end) && validStart && end.DayNumber - start.DayNumber is >= 0 and <= 6;
    }

    internal static IEnumerable<(DateOnly Day, LedgerLine Line)> CountedDays(IEnumerable<LedgerLine> lines, TimeZoneInfo zone, DateTimeOffset now)
    {
        var today = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        foreach (var line in lines.Where(LedgerMath.IsCounted))
        {
            if (line.Origin == LedgerOrigin.Gdkp)
            {
                var raidDate = DateOnly.FromDateTime(line.At.UtcDateTime);
                if (raidDate <= today) yield return (raidDate, line);
            }
            else if (line.At <= now)
            {
                yield return (DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(line.At, zone).DateTime), line);
            }
        }
    }

    internal static LedgerPeriod Summarize(IEnumerable<LedgerLine> lines)
    {
        var counted = lines.ToArray();
        return new(counted.Length == 0 ? null : counted.Sum(line => line.SignedCopper), [.. LedgerMath.ByCategory(counted)]);
    }

    static bool TryDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
}
