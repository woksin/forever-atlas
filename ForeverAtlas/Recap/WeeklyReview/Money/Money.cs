using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Statement.Period;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Recap.WeeklyReview.Money;

public record WeeklyEarner(CharacterId CharacterId, long NetCopper);

[ReadModel]
public record WeeklyGold(long? NetCopper, WeeklyEarner[] Earners, bool Available = true)
{
    public static ISubject<WeeklyGold> RecordedWeeklyGold(WorkspaceId workspaceId, ReviewWeekStart weekStart, string weekEnd, string timeZoneId,
        IReadModels models, TimeProvider clock)
    {
        if (weekStart is not { Value: var startDate } || !Reflection.WeeklyReflection.IsWeekStart(startDate) ||
            !LedgerPeriod.TryRange(startDate, weekEnd, out var start, out var end) ||
            end.DayNumber - start.DayNumber != 6 || string.IsNullOrWhiteSpace(timeZoneId) ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
            return new BehaviorSubject<WeeklyGold>(new(null, [], false));

        return LedgerStatement.ObserveLines(workspaceId, models).Select(lines =>
        {
            var counted = LedgerPeriod.CountedDays(lines, zone, clock.GetUtcNow()).Where(row => row.Day >= start && row.Day <= end)
                .Select(row => row.Line).ToArray();
            var earners = counted.Where(line => line.CharacterId is not null).GroupBy(line => line.CharacterId!)
                .Select(group => new WeeklyEarner(group.Key, group.Sum(line => line.SignedCopper)))
                .Where(row => row.NetCopper > 0).OrderByDescending(row => row.NetCopper).ThenBy(row => row.CharacterId.Value).Take(5);
            return new WeeklyGold(counted.Length == 0 ? null : counted.Sum(line => line.SignedCopper), [.. earners]);
        }).AsLiveQuery();
    }
}
