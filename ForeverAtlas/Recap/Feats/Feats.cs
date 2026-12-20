using System.Globalization;
using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Agenda.Lockouts.Attendance;
using ForeverAtlas.Agenda.PlaySessions.Listing;
using ForeverAtlas.Agenda.Resets;
using ForeverAtlas.Characters.Deaths.Observing;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Farming.Sessions;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Ledger;
using ForeverAtlas.Ledger.Statement;
using ForeverAtlas.Ledger.Statement.Period;
using ForeverAtlas.Market.Selling.Outcomes;
using ForeverAtlas.Progression.ForeverMechanics.Observing;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Recap.Gains;
using ForeverAtlas.Recap.WeeklyReview;
using ForeverAtlas.Today.Challenges;
using ForeverAtlas.Today.Challenges.Accepting;
using ForeverAtlas.Today.Challenges.Progress;
using ForeverAtlas.Workspaces;
using ListedWorkspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Recap.Feats;

public record FeatTier(FeatMedal Medal, decimal Target, DateTimeOffset? EarnedAt, CharacterId? CharacterId, ReviewWeekStart? WeekStart);

/// <summary>Null progress means there is not enough retained evidence to report a value.</summary>
public record AtlasFeat(FeatId Id, FeatGroup Group, decimal? Progress, FeatTier[] Tiers);

public record PlayWeekStreak(int? Current, int? Best);

/// <summary>Milestones and play weeks derived on read from retained workspace evidence.</summary>
[ReadModel]
public record Feats(int CatalogVersion, AtlasFeat[] Entries, PlayWeekStreak Streak, bool IsDemo)
{
    static readonly Feats _empty = new(FeatCatalog.Version, [], new(null, null), false);

    public static ISubject<Feats> FeatsInWorkspace(WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet)
            return new BehaviorSubject<Feats>(_empty);
        if (string.IsNullOrWhiteSpace(timeZoneId) || !TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone))
            return new BehaviorSubject<Feats>(_empty);

        var roster = models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId).Replay(1).RefCount();
        // These character-stream models do not carry a workspace id. Only observe members of the scoped roster.
        var members = roster.Select(rows => rows.Select(row => row.Id).OrderBy(id => id.Value).ToArray())
            .DistinctUntilChanged(ids => string.Join(",", ids.Select(id => id.Value)));
        var journeys = ObserveMembers(members, ids => models.Observe<CharacterJourney>(row => ids.Contains(row.Id)));
        var legacy = ObserveMembers(members, ids => models.Observe<CharacterForeverProgression>(row => ids.Contains(row.Id)));

        return Observable.CombineLatest(
            models.Observe<ListedWorkspace>(row => row.Id == workspaceId), roster,
            FarmSessionView.SessionsInWorkspace(workspaceId, models), LedgerStatement.ObserveLines(workspaceId, models),
            CharacterPlayReceipt.PlayReceiptsInWorkspace(workspaceId, models),
            models.Observe<GoalTree>(row => row.Id == workspaceId && !row.IsDeleted), journeys,
            models.Observe<CharacterDeaths>(row => row.WorkspaceId == workspaceId),
            models.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspaceId),
            models.Observe<ProfessionObservationHistory>(row => row.WorkspaceId == workspaceId), legacy,
            models.Observe<RaidAttendanceEvidence>(row => row.WorkspaceId == workspaceId),
            AuctionOutcomeHistory.Evidence(workspaceId, models), models.Observe<AcceptedChallenges>(row => row.Id == workspaceId),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (workspaces, characters, farms, ledger, receipts, goals, journey, deaths, levels, skills, challenges, raids, auctions, weekly, _) =>
                workspaces.SingleOrDefault() is { } workspace ? Evaluate(new(zone)
                {
                    IsDemo = workspace.IsDemo,
                    Roster = characters,
                    Farms = farms,
                    Ledger = ledger,
                    Receipts = receipts,
                    Goals = goals.SingleOrDefault()?.Goals ?? [],
                    Journeys = journey,
                    Deaths = deaths,
                    Played = levels,
                    Skills = skills,
                    Legacy = challenges,
                    Raids = raids,
                    Auctions = auctions,
                    WeeklyChallenges = weekly.SingleOrDefault()?.Entries ?? [],
                }, clock.GetUtcNow()) : _empty).AsLiveQuery();
    }

    static IObservable<IEnumerable<T>> ObserveMembers<T>(IObservable<CharacterId[]> members, Func<CharacterId[], IObservable<IEnumerable<T>>> observe) =>
        members.Select(ids => ids.Length == 0 ? Observable.Return(Enumerable.Empty<T>()) : observe(ids)).Switch();

    internal static Feats Evaluate(FeatEvidence evidence, DateTimeOffset now)
    {
        var characters = evidence.Roster.ToArray();
        var roster = characters.Where(row => row.RetiredAt is null && row.IsDemo == evidence.IsDemo).ToArray();
        var members = roster.SelectMany(character => LinkedObservations.Members(character.Id, characters)
            .Select(id => (Id: id, Character: character))).ToDictionary(row => row.Id, row => row.Character);
        var journeys = evidence.Journeys.Where(row => members.ContainsKey(row.Id)).ToArray();
        var levels = Levels(evidence, roster, members, journeys).Where(row => row.At <= now).ToArray();
        var receipts = evidence.Receipts.Where(row => row.IsDemo == evidence.IsDemo && row.Receipt.EndedAt <= now).ToArray();
        var farms = evidence.Farms.Where(row => !row.IsSample && row.State == FarmSessionState.Ended && row.EndedAt <= now).ToArray();
        var ledger = evidence.Ledger.Where(row => LedgerMath.IsCounted(row) && row.At <= now).ToArray();
        var floors = new Dictionary<FeatId, IEnumerable<Reading>>
        {
            [FeatId.Levels] = levels,
            [FeatId.Profession] = SkillReadings(evidence, members, now),
            [FeatId.Legacy] = Count(LegacyCompletions(evidence, members, now)),
            [FeatId.Zones] = Count(FirstVisits(journeys, members, now)),
            [FeatId.Survivor] = SurvivorLevels(evidence, members, journeys, levels, receipts, now),
            [FeatId.Planner] = Count(evidence.Goals.Where(goal => goal.MarkedDoneAt <= now && goal.MarkedDoneAt < goal.Deadline)
                .Select(goal => new Reading(0, goal.MarkedDoneAt!.Value))),
            [FeatId.Grinder] = Count(farms.Select(row => new Reading(0, row.EndedAt!.Value))),
            [FeatId.StrongSession] = SessionRates(farms),
            [FeatId.WeekGold] = FinishedWeekGold(ledger, evidence.Zone, now),
            [FeatId.Sale] = ledger.Where(row => row.SignedCopper > 0 && row.Category is
                LedgerCategory.VendorSale or LedgerCategory.AuctionSale or LedgerCategory.Trade).Select(row => new Reading(Gold(row.SignedCopper), row.At)),
            [FeatId.SellThrough] = AuctionRates(evidence.Auctions, now),
            [FeatId.Raider] = Count(RaidWeeks(evidence, members, now)),
            [FeatId.Challenger] = Count(ChallengeCompletions(evidence, now)),
        };
        return new(FeatCatalog.Version, [.. FeatCatalog.Definitions.Select(definition => EvaluateFeat(definition, floors[definition.Id]))],
            StreakFor(receipts, evidence.Zone, now), evidence.IsDemo);
    }

    static IEnumerable<Reading> ChallengeCompletions(FeatEvidence evidence, DateTimeOffset now)
    {
        if (evidence.IsDemo) yield break;
        var observations = new ChallengeEvidence
        {
            Farms = evidence.Farms, Played = evidence.Played, Goals = evidence.Goals,
            Receipts = evidence.Receipts, Auctions = evidence.Auctions, Roster = evidence.Roster,
        };
        foreach (var row in evidence.WeeklyChallenges)
            if (ChallengeWeek.TryParse(row.WeekStart, out var monday) &&
                ChallengeProgressRules.Evaluate(row, observations, new(monday, evidence.Zone), now).CompletedAt is { } at)
                yield return new Reading(0, at, row.CharacterId, row.WeekStart);
    }

    static AtlasFeat EvaluateFeat(FeatDefinition definition, IEnumerable<Reading> readings)
    {
        var ordered = readings.OrderBy(row => row.At).ThenBy(row => row.CharacterId?.Value).ToArray();
        return new(definition.Id, definition.Group, ordered.Select(row => (decimal?)row.Value).Max(), [.. definition.Tiers.Select(tier =>
        {
            var earned = ordered.FirstOrDefault(row => row.Value >= tier.Target);
            return new FeatTier(tier.Medal, tier.Target, earned?.At, earned?.CharacterId, earned?.WeekStart);
        })]);
    }

    // The date of a count milestone is the date of the Nth retained occurrence, not the date the query was run.
    static IEnumerable<Reading> Count(IEnumerable<Reading> occurrences) => occurrences.OrderBy(row => row.At)
        .ThenBy(row => row.CharacterId?.Value).Select((row, index) => row with { Value = index + 1 });

    static IEnumerable<Reading> Levels(FeatEvidence evidence, CharacterDetail[] roster,
        IReadOnlyDictionary<CharacterId, CharacterDetail> members, CharacterJourney[] journeys) => roster.Where(row => row.Level > 0)
        .Select(row => new Reading(row.Level!.Value, row.LastObservedAt, row.Id))
        .Concat(evidence.Played.Where(row => members.ContainsKey(row.Id)).SelectMany(row => row.Snapshots
            .Where(reading => reading.Level > 0).Select(reading => new Reading(reading.Level!.Value, reading.At, members[row.Id].Id))))
        .Concat(journeys.SelectMany(row => row.Moments.Where(moment => moment.Kind == JourneyMomentKind.LevelReached && moment.Number > 0)
            .Select(moment => new Reading(moment.Number!.Value, moment.OccurredAt, members[row.Id].Id))));

    static IEnumerable<Reading> SkillReadings(FeatEvidence evidence, IReadOnlyDictionary<CharacterId, CharacterDetail> members, DateTimeOffset now) =>
        evidence.Skills.Where(row => members.ContainsKey(row.Id)).SelectMany(row => row.SkillLines.Concat(row.Skills)
            .Where(snapshot => snapshot.At <= now).SelectMany(snapshot => snapshot.Skills.Select(skill => (snapshot.At, skill)))
            // Prefer skill-line readings to window reports at the same instant, as in Skill Pace.
            .DistinctBy(entry => (entry.At, entry.skill.Key))
            .Select(entry => new Reading(entry.skill.Skill, entry.At, members[row.Id].Id)));

    static IEnumerable<Reading> LegacyCompletions(FeatEvidence evidence, IReadOnlyDictionary<CharacterId, CharacterDetail> members, DateTimeOffset now) =>
        evidence.Legacy.Where(row => members.ContainsKey(row.Id) && row.Evidence.Challenges?.ObservedAt <= now)
            .SelectMany(row => row.Evidence.Challenges!.Rows.Where(challenge => challenge.Completed == true)
                .Select(challenge => (challenge.AchievementId, Reading: new Reading(0, row.Evidence.Challenges!.ObservedAt, members[row.Id].Id))))
            .OrderBy(row => row.Reading.At).ThenBy(row => row.Reading.CharacterId?.Value)
            .DistinctBy(row => row.AchievementId).Select(row => row.Reading);

    static IEnumerable<Reading> FirstVisits(CharacterJourney[] journeys, IReadOnlyDictionary<CharacterId, CharacterDetail> members, DateTimeOffset now) =>
        journeys.SelectMany(row => row.Moments.Where(moment => moment.Kind == JourneyMomentKind.ZoneFirstVisited &&
                !string.IsNullOrWhiteSpace(moment.Subject) && moment.OccurredAt <= now)
            .Select(moment => (Zone: moment.Subject!.Trim(), Reading: new Reading(0, moment.OccurredAt, members[row.Id].Id))))
            .OrderBy(row => row.Reading.At).ThenBy(row => row.Reading.CharacterId?.Value)
            .DistinctBy(row => row.Zone, StringComparer.OrdinalIgnoreCase).Select(row => row.Reading);

    static IEnumerable<Reading> SurvivorLevels(FeatEvidence evidence, IReadOnlyDictionary<CharacterId, CharacterDetail> members,
        CharacterJourney[] journeys, Reading[] levels, CharacterPlayReceipt[] receipts, DateTimeOffset now)
    {
        // The death log imports positive entries only. A zero death reading on a play receipt is explicit
        // evidence for that interval; an absent log or a null receipt reading is not a zero.
        var deaths = journeys.Where(row => row.Moments.Any(moment => moment.Kind == JourneyMomentKind.Died && moment.OccurredAt <= now))
            .Select(row => members[row.Id].Id)
            .Concat(evidence.Deaths.Where(row => members.ContainsKey(row.Id) && row.Records.Any(death => death.At <= now))
                .Select(row => members[row.Id].Id))
            .Concat(receipts.Where(row => row.Receipt.Deaths > 0).Select(row => row.CharacterId)).ToHashSet();
        var byCharacter = levels.ToLookup(row => row.CharacterId);
        foreach (var row in receipts.Where(row => row.Receipt.Deaths == 0 && !deaths.Contains(row.CharacterId)))
        {
            foreach (var level in byCharacter[row.CharacterId].Where(level => level.At >= row.Receipt.StartedAt && level.At <= row.Receipt.EndedAt))
                yield return level with { At = row.Receipt.EndedAt };
        }
    }

    static IEnumerable<Reading> SessionRates(FarmSessionView[] farms)
    {
        var rated = farms.Where(row => row.RealizedCopperPerHour is not null).OrderBy(row => row.RealizedCopperPerHour).ToArray();
        if (rated.Length < FeatCatalog.MinimumRatedSessions) yield break;
        var median = ((decimal)rated[(rated.Length - 1) / 2].RealizedCopperPerHour!.Value + rated[rated.Length / 2].RealizedCopperPerHour!.Value) / 2;
        if (median <= 0) yield break;
        foreach (var row in rated) yield return new(row.RealizedCopperPerHour!.Value / median, row.EndedAt!.Value);
    }

    static IEnumerable<Reading> FinishedWeekGold(LedgerLine[] ledger, TimeZoneInfo zone, DateTimeOffset now)
    {
        var current = WeekOf(now, zone);
        return LedgerPeriod.CountedDays(ledger, zone, now).Where(row => row.Day < current).GroupBy(row => MondayOf(row.Day)).Select(week =>
        {
            var close = week.Key.AddDays(7).ToDateTime(TimeOnly.MinValue);
            return new Reading(week.Sum(row => Gold(row.Line.SignedCopper)), new(close, zone.GetUtcOffset(close)),
                WeekStart: new(week.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
        });
    }

    static IEnumerable<Reading> AuctionRates(AuctionOutcomeHistory.OutcomeEvidence? auctions, DateTimeOffset now)
    {
        if (auctions is null) yield break;
        var outcomes = AuctionOutcomeHistory.Select(auctions, new(null, null), now).Outcomes.Select(entry => entry.Row);
        var (total, sold) = (0, 0);
        foreach (var batch in outcomes.GroupBy(row => row.At).OrderBy(group => group.Key))
        {
            total += batch.Count();
            sold += batch.Count(row => row.Kind == AuctionMailKind.Sale);
            if (total >= FeatCatalog.MinimumAuctionOutcomes) yield return new(100m * sold / total, batch.Key);
        }
    }

    static IEnumerable<Reading> RaidWeeks(FeatEvidence evidence, IReadOnlyDictionary<CharacterId, CharacterDetail> members, DateTimeOffset now) =>
        evidence.Raids.Where(row => members.ContainsKey(row.Id)).SelectMany(row =>
            row.Captures.Where(capture => capture is { Raid: not null, EntryRecordId: not null } && capture.At <= now)
                .Select(capture => (Reset: RaidReset(members[row.Id].Region, capture.At), Reading: new Reading(0, capture.At, members[row.Id].Id))))
            .Where(row => row.Reset is not null).OrderBy(row => row.Reading.At).ThenBy(row => row.Reading.CharacterId?.Value)
            .DistinctBy(row => row.Reset).Select(row => row.Reading);

    static (GameRegion Region, DateTimeOffset Start)? RaidReset(GameRegion region, DateTimeOffset at) =>
        ResetScheduleFixture.Rules.SingleOrDefault(row => row.Region == region && row.Cadence == ResetCadence.Weekly) is { } rule &&
        ResetOccurrences.Previous(rule, at) is { } reset ? (region, reset) : null;

    static PlayWeekStreak StreakFor(IEnumerable<CharacterPlayReceipt> receipts, TimeZoneInfo zone, DateTimeOffset now)
    {
        var weeks = receipts.Select(row => WeekOf(row.Receipt.EndedAt, zone)).Distinct().Order().ToArray();
        if (weeks.Length == 0) return new(null, null);

        var (run, best) = (1, 1);
        for (var index = 1; index < weeks.Length; index++)
        {
            run = weeks[index - 1].DayNumber + 7 == weeks[index].DayNumber ? run + 1 : 1;
            best = Math.Max(run, best);
        }
        // The open week need not have a receipt yet. After a gap, latest play is unknown rather than zero.
        return new(WeekOf(now, zone).DayNumber - weeks[^1].DayNumber <= 7 ? run : null, best);
    }

    static decimal Gold(long copper) => (decimal)copper / FeatCatalog.CopperPerGold;

    static DateOnly WeekOf(DateTimeOffset at, TimeZoneInfo zone) => MondayOf(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(at, zone).DateTime));

    static DateOnly MondayOf(DateOnly day) => day.AddDays(-(((int)day.DayOfWeek + 6) % 7));

    sealed record Reading(decimal Value, DateTimeOffset At, CharacterId? CharacterId = null, ReviewWeekStart? WeekStart = null);
}

internal sealed record FeatEvidence(TimeZoneInfo Zone)
{
    internal bool IsDemo { get; init; }
    internal IEnumerable<CharacterDetail> Roster { get; init; } = [];
    internal IEnumerable<FarmSessionView> Farms { get; init; } = [];
    internal IEnumerable<LedgerLine> Ledger { get; init; } = [];
    internal IEnumerable<CharacterPlayReceipt> Receipts { get; init; } = [];
    internal IEnumerable<AccountGoal> Goals { get; init; } = [];
    internal IEnumerable<CharacterJourney> Journeys { get; init; } = [];
    internal IEnumerable<CharacterDeaths> Deaths { get; init; } = [];
    internal IEnumerable<CharacterPlayedTime> Played { get; init; } = [];
    internal IEnumerable<ProfessionObservationHistory> Skills { get; init; } = [];
    internal IEnumerable<CharacterForeverProgression> Legacy { get; init; } = [];
    internal IEnumerable<RaidAttendanceEvidence> Raids { get; init; } = [];
    internal AuctionOutcomeHistory.OutcomeEvidence? Auctions { get; init; }
    internal IEnumerable<WeeklyChallengeAccepted> WeeklyChallenges { get; init; } = [];
}
