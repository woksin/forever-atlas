using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Farming;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Statement.Period;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Recap.WeeklyReview;
using ForeverAtlas.Workspaces;
using ListedWorkspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Recap.Bests;

public record FarmRateBest(FarmSessionId SessionId, string? RouteName, DateTimeOffset At, long CopperPerHour);

public record SaleBest(string LedgerKey, Guid OriginId, string? Description, DateTimeOffset At, long Copper);

public record LevelBest(CharacterId CharacterId, int Level, DateTimeOffset At, long PlayedSeconds);

public record WeekGoldBest(ReviewWeekStart WeekStart, DateTimeOffset At, long NetCopper);

/// <summary>Records supported by the workspace's retained evidence, without estimates or sample cash.</summary>
[ReadModel]
public record PersonalBests(FarmRateBest[] FarmRates, SaleBest[] Sales, LevelBest[] Levels, WeekGoldBest[] Weeks, bool IsDemo)
{
    static readonly PersonalBests _empty = new([], [], [], [], false);

    public static ISubject<PersonalBests> PersonalBestsInWorkspace(WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
            return new BehaviorSubject<PersonalBests>(_empty);
        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
            return new BehaviorSubject<PersonalBests>(_empty);

        var played = LinkedObservations.ObserveInWorkspace(workspaceId, models,
            models.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspaceId), row => row.Id, CharacterPlayedTime.Combine);
        var money = LedgerStatement.ObserveLines(workspaceId, models).Select(lines =>
        {
            var now = clock.GetUtcNow();
            return (Sales: BestSales(lines, now), Weeks: BestWeeks(lines, zone, now));
        });

        return Observable.CombineLatest(
            models.Observe<ListedWorkspace>(row => row.Id == workspaceId),
            FarmSessionView.SessionsInWorkspace(workspaceId, models).Select(rows => BestFarmRates(rows, clock.GetUtcNow())),
            money,
            played.Select(rows => FastestLevels(rows, clock.GetUtcNow())),
            (workspaces, farms, gold, levels) => workspaces.SingleOrDefault() is { } workspace
                ? new PersonalBests(farms, gold.Sales, levels, gold.Weeks, workspace.IsDemo) : _empty)
            .AsLiveQuery();
    }

    internal static FarmRateBest[] BestFarmRates(IEnumerable<FarmSessionView> sessions, DateTimeOffset now) =>
        Best(RecordedFarmRates(sessions, now), record => record.CopperPerHour, record => record.At);

    internal static IEnumerable<FarmRateBest> RecordedFarmRates(IEnumerable<FarmSessionView> sessions, DateTimeOffset now) =>
        sessions.Where(session => session is { IsSample: false, State: FarmSessionState.Ended, RealizedCopperPerHour: not null } && session.EndedAt <= now)
            .Select(session => new FarmRateBest(session.Id, session.RouteName, session.EndedAt!.Value, session.RealizedCopperPerHour!.Value));

    internal static SaleBest[] BestSales(IEnumerable<LedgerLine> lines, DateTimeOffset now) => Best(
        lines.Where(line => LedgerMath.IsCounted(line) && line.SignedCopper > 0 && line.At <= now &&
            line.Category is LedgerCategory.VendorSale or LedgerCategory.AuctionSale or LedgerCategory.Trade)
            .Select(line => new SaleBest(line.Key, line.OriginId, line.Description, line.At, line.SignedCopper)),
        record => record.Copper, record => record.At);

    internal static LevelBest[] FastestLevels(IEnumerable<CharacterPlayedTime> played, DateTimeOffset now) => Best(
        played.SelectMany(row => CompletedLevels(row, now)), record => record.PlayedSeconds, record => record.At, lowest: true);

    static IEnumerable<LevelBest> CompletedLevels(CharacterPlayedTime played, DateTimeOffset now)
    {
        // Use the same /played level starts as ETA, but keep each complete interval, not a recent pace range.
        var snapshots = played.Snapshots.Where(snapshot => snapshot.At <= now).ToArray();
        var starts = PlayedTimeRules.PlayedAtLevelStart(snapshots);
        var byLevel = snapshots.ToLookup(snapshot => snapshot.Level);
        foreach (var (nextLevel, end) in starts)
        {
            var level = nextLevel - 1;
            if (level <= 0 || !starts.TryGetValue(level, out var start)) continue;
            var seconds = end.Seconds - start.Seconds;
            if (seconds <= 0) continue;
            yield return new(played.Id, level, LevelCompletedAt(byLevel[nextLevel], end), seconds);
        }
    }

    static DateTimeOffset LevelCompletedAt(IEnumerable<ObservedProgressSnapshot> snapshots, (long Seconds, DateTimeOffset ObservedAt) end) =>
        snapshots.FirstOrDefault(snapshot => snapshot.Reason == ProgressSnapshotReason.LevelUp)?.At ??
        snapshots.FirstOrDefault(snapshot => snapshot.Reason == ProgressSnapshotReason.Played &&
            snapshot.TotalPlayedSeconds - snapshot.LevelPlayedSeconds == end.Seconds)?.At ?? end.ObservedAt;

    internal static WeekGoldBest[] BestWeeks(IEnumerable<LedgerLine> lines, TimeZoneInfo zone, DateTimeOffset now)
    {
        var currentWeek = WeekStart(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime));
        // The same counted, local ledger days used by the Weekly Review; omit weeks with no evidence and the unfinished week.
        var weeks = LedgerPeriod.CountedDays(lines, zone, now).Where(row => row.Day < currentWeek)
            .GroupBy(row => WeekStart(row.Day)).Select(week =>
            {
                var closes = week.Key.AddDays(7).ToDateTime(TimeOnly.MinValue);
                return new WeekGoldBest(new(week.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                    new DateTimeOffset(closes, zone.GetUtcOffset(closes)), week.Sum(row => row.Line.SignedCopper));
            });
        return Best(weeks, record => record.NetCopper, record => record.At);
    }

    static DateOnly WeekStart(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    static T[] Best<T>(IEnumerable<T> candidates, Func<T, long> value, Func<T, DateTimeOffset> at, bool lowest = false) where T : class
    {
        var rows = candidates.ToArray();
        var best = lowest ? rows.MinBy(value) : rows.MaxBy(value);
        return best is null ? [] : [.. rows.Where(row => value(row) == value(best)).OrderByDescending(at)];
    }
}
