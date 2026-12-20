using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Progression.Leveling;
using ForeverAtlas.Recap.Bests;
using ForeverAtlas.Recap.WeeklyReview;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Today.Challenges.Suggesting;

public record ChallengeSuggestion(ChallengeKind Kind, long Target, CharacterId? CharacterId = null, string? RouteName = null,
    CharacterName? CharacterName = null);

[ReadModel]
public record ChallengeSuggestions(ReviewWeekStart? WeekStart, ChallengeSuggestion[] Entries)
{
    public static ISubject<ChallengeSuggestions> WeeklyChallengeSuggestions(WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet || ChallengeWeek.FindZone(timeZoneId) is not { } zone)
            return new BehaviorSubject<ChallengeSuggestions>(new(null, []));

        return Observable.CombineLatest(
            models.Observe<WorkspaceContents>(row => row.Id == workspaceId), ChallengeEvidence.Observe(workspaceId, models),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (workspaces, evidence, _) => workspaces.SingleOrDefault() is { IsDeleted: false, IsDemo: false }
                ? ChallengeSuggestionRules.Suggest(evidence, ChallengeWeek.Current(clock.GetUtcNow(), zone)) : new ChallengeSuggestions(null, []))
            .AsLiveQuery();
    }
}

internal static class ChallengeSuggestionRules
{
    internal static ChallengeSuggestions Suggest(ChallengeEvidence evidence, ChallengeWeek week)
    {
        var entries = new List<ChallengeSuggestion>();
        if (Farm(evidence, week) is { } farm) entries.Add(farm);
        if (Levels(evidence, week) is { } levels) entries.Add(levels);
        var auction = evidence.AuctionWeek(week.Earlier(1), week.Start.AddTicks(-1));
        if (auction is { Outcomes.Length: >= AuctionOutcomeHistory.Minimum, SellThrough: >= 50 } && auction.Postings.Length > 0)
            entries.Add(new(new(ChallengeKind.Auctions), Paced(auction.Postings.Length, 20)));
        var openGoals = evidence.Goals.Count(goal => goal.MarkedDoneAt is null);
        if (openGoals > 0) entries.Add(new(new(ChallengeKind.Goals), Math.Min(openGoals, 3)));
        var days = evidence.PlayDays(week.Earlier(1), week.Start.AddTicks(-1)).Count();
        if (days > 0) entries.Add(new(new(ChallengeKind.PlayDays), Paced(days, 3)));
        return new(week.Key, [.. entries]);
    }

    static ChallengeSuggestion? Farm(ChallengeEvidence evidence, ChallengeWeek week)
    {
        var best = PersonalBests.RecordedFarmRates(evidence.Farms, week.Start.AddTicks(-1))
            .Where(row => row.CopperPerHour > 0 && row.RouteName is { Length: > 0 and <= 96 })
            .OrderByDescending(row => row.CopperPerHour).ThenBy(row => row.RouteName, StringComparer.Ordinal).FirstOrDefault();
        if (best is null) return null;
        var target = (long)Math.Min(long.MaxValue, decimal.Floor(best.CopperPerHour * 1.05m));
        return target > best.CopperPerHour ? new(new(ChallengeKind.FarmRate), target, RouteName: best.RouteName) : null;
    }

    static ChallengeSuggestion? Levels(ChallengeEvidence evidence, ChallengeWeek week) => LinkedObservations.Active(evidence.Roster.ToArray())
        .Where(row => !row.IsDemo && row.Level is > 0 and < TargetLevel.Cap)
        .Select(row => new ChallengeSuggestion(new(ChallengeKind.Levels),
            Paced(evidence.LevelsFor(row.Id, week.Earlier(4).Start, week.Start.AddTicks(-1)).Count() / 4m,
                Math.Min(2, TargetLevel.Cap - row.Level!.Value)), row.Id, CharacterName: row.Name))
        .Where(row => row.Target > 0).OrderByDescending(row => row.Target).ThenBy(row => row.CharacterId!.Value).FirstOrDefault();

    static long Paced(decimal observedPerWeek, int maximum) => (long)Math.Min(maximum, decimal.Floor(observedPerWeek * 1.2m));
}
