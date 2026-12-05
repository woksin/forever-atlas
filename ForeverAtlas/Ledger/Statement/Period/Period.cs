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
    public static ISubject<LedgerPeriod> RealizedLedgerInPeriod(
        WorkspaceId workspaceId, string startDate, string endDate, string timeZoneId, IReadModels rm, TimeProvider clock)
    {
        if (!TryDate(startDate, out var start) || !TryDate(endDate, out var end) || end.DayNumber - start.DayNumber is < 0 or > 6)
        {
            return new BehaviorSubject<LedgerPeriod>(new(null, [], "Choose a range of up to seven calendar dates."));
        }

        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
        {
            return new BehaviorSubject<LedgerPeriod>(new(null, [], "Enter a recognized time zone."));
        }

        return LedgerStatement.ObserveWorkspace(workspaceId, rm, (entries, sessions, trades, reconciliation, auctionMail, journalator) =>
            Summarize(LedgerMath.Lines(entries, sessions, trades, reconciliation, auctionMail, journalator), start, end, zone, clock.GetUtcNow()));
    }

    static bool TryDate(string value, out DateOnly date) =>
        DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date);

    static LedgerPeriod Summarize(IEnumerable<LedgerLine> lines, DateOnly start, DateOnly end, TimeZoneInfo zone, DateTimeOffset now)
    {
        var counted = lines.Where(line => LedgerMath.IsCounted(line) && line.At <= now)
            .Where(line =>
            {
                var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(line.At, zone).DateTime);
                return day >= start && day <= end;
            })
            .ToArray();
        return new(counted.Length == 0 ? null : counted.Sum(line => line.SignedCopper), [.. LedgerMath.ByCategory(counted)]);
    }
}
