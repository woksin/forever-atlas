using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Recap.Bests;
using ForeverAtlas.Recap.WeeklyReview;
using ForeverAtlas.Today.Challenges.Abandoning;
using ForeverAtlas.Today.Challenges.Accepting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Today.Challenges.Progress;

/// <summary>Accepted, non-abandoned decisions. Past weeks remain available to the Challenger feat and private backup.</summary>
[ReadModel]
public record AcceptedChallenges(WorkspaceId Id, WeeklyChallengeAccepted[] Entries)
{
    public static AcceptedChallenges Reduce(WorkspaceCreated created, AcceptedChallenges? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), []);

    public static AcceptedChallenges Reduce(WeeklyChallengeAccepted accepted, AcceptedChallenges? current) =>
        new(accepted.WorkspaceId, [.. current?.Entries ?? [], accepted]);

    public static AcceptedChallenges? Reduce(WeeklyChallengeAbandoned abandoned, AcceptedChallenges? current) => current is null ? null :
        current with { Entries = [.. current.Entries.Where(row => row.ChallengeId != abandoned.ChallengeId)] };

    public static AcceptedChallenges? Reduce(WorkspaceItemRemoved removed, AcceptedChallenges? current) => null;
    public static AcceptedChallenges? Reduce(WorkspaceDeleted deleted, AcceptedChallenges? current) => null;

    internal WeeklyChallengeAccepted[] ForWeek(ReviewWeekStart week) => [.. Entries.Where(row => row.WeekStart == week)];
}

public record ChallengeProgressRow(ChallengeId ChallengeId, ChallengeKind Kind, long Target, CharacterName? CharacterName,
    string? RouteName, long Progress, decimal? SellThrough, DateTimeOffset? CompletedAt);

[ReadModel]
public record WeeklyChallengeProgress(ReviewWeekStart? WeekStart, ChallengeProgressRow[] Entries)
{
    public static ISubject<WeeklyChallengeProgress> WeeklyChallengesInWorkspace(WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || ChallengeWeek.FindZone(timeZoneId) is not { } zone)
            return new BehaviorSubject<WeeklyChallengeProgress>(new(null, []));

        return Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId),
            models.Observe<AcceptedChallenges>(row => row.Id == workspaceId), ChallengeEvidence.Observe(workspaceId, models),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (workspaces, challenges, evidence, _) => workspaces.SingleOrDefault() is { IsDeleted: false, IsDemo: false }
                ? ChallengeProgressRules.Current(challenges.SingleOrDefault(), evidence, zone, clock.GetUtcNow()) : new WeeklyChallengeProgress(null, []))
            .AsLiveQuery();
    }
}

internal static class ChallengeProgressRules
{
    internal static WeeklyChallengeProgress Current(AcceptedChallenges? challenges, ChallengeEvidence evidence, TimeZoneInfo zone, DateTimeOffset now)
    {
        var week = ChallengeWeek.Current(now, zone);
        return new(week.Key, [.. (challenges?.ForWeek(week.Key) ?? []).Select(row => Evaluate(row, evidence, week, now))]);
    }

    internal static ChallengeProgressRow Evaluate(WeeklyChallengeAccepted row, ChallengeEvidence evidence, ChallengeWeek week, DateTimeOffset now)
    {
        var (value, rate, completed) = row.Kind.Value switch
        {
            ChallengeKind.FarmRate => Farm(row, evidence, week, now),
            ChallengeKind.Auctions => Auctions(row, evidence.AuctionWeek(week, now)),
            ChallengeKind.Levels => Count(row, evidence.LevelsFor(row.CharacterId, week.Start, now), week, now),
            ChallengeKind.Goals => Count(row, evidence.Goals.Select(goal => goal.MarkedDoneAt).OfType<DateTimeOffset>(), week, now),
            ChallengeKind.PlayDays => Count(row, evidence.PlayDays(week, now), week, now),
            _ => (0L, null, null),
        };
        var name = evidence.Roster.FirstOrDefault(character => character.Id == row.CharacterId)?.Name;
        return new(row.ChallengeId, row.Kind, row.Target, name, row.RouteName, value, rate, completed);
    }

    static (long, decimal?, DateTimeOffset?) Farm(WeeklyChallengeAccepted row, ChallengeEvidence evidence, ChallengeWeek week, DateTimeOffset now)
    {
        var rates = PersonalBests.RecordedFarmRates(evidence.Farms, now)
            .Where(farm => farm.RouteName == row.RouteName && week.Includes(farm.At, now)).ToArray();
        return (rates.Select(farm => farm.CopperPerHour).DefaultIfEmpty(0).Max(), null,
            rates.Where(farm => farm.CopperPerHour >= row.Target).Select(farm => (DateTimeOffset?)farm.At).Min());
    }

    static (long, decimal?, DateTimeOffset?) Auctions(WeeklyChallengeAccepted row, AuctionChallengeEvidence evidence)
    {
        var sellThrough = evidence.SellThrough;
        var count = evidence.Postings.Length;
        if (count < row.Target || sellThrough is not >= 50) return (count, sellThrough, null);
        var reachedTarget = evidence.Postings[(int)row.Target - 1];
        var lastOutcome = evidence.Outcomes.Max(outcome => outcome.At);
        return (count, sellThrough, lastOutcome > reachedTarget ? lastOutcome : reachedTarget);
    }

    static (long, decimal?, DateTimeOffset?) Count(WeeklyChallengeAccepted row, IEnumerable<DateTimeOffset> times, ChallengeWeek week, DateTimeOffset now)
    {
        var ordered = times.Where(at => week.Includes(at, now)).Order().ToArray();
        return (ordered.Length, null, ordered.Length >= row.Target ? ordered[(int)row.Target - 1] : null);
    }
}
