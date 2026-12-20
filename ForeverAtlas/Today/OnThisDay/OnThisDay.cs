using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Exporting;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Recap.Bests;
using ForeverAtlas.Recap.Feats;
using ForeverAtlas.Recap.WeeklyReview;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using AtlasFeats = ForeverAtlas.Recap.Feats.Feats;
using ListedWorkspace = ForeverAtlas.Workspaces.Workspace.Listing.Workspace;

namespace ForeverAtlas.Today.OnThisDay;

public enum OnThisDayKind { LevelReached, FirstZoneVisit, BossKilled, FeatEarned, PersonalBest, Death }

public record OnThisDayFeat(FeatId Id, FeatMedal Medal, ReviewWeekStart? WeekStart);

public record OnThisDayMoment(
    string Key, OnThisDayKind Kind, DateTimeOffset At, CharacterId? CharacterId = null, CharacterName? CharacterName = null,
    string? Subject = null, int? Level = null, OnThisDayFeat? Feat = null, bool FromPlayedTime = false);

public record Anniversary(OnThisDayMoment Moment, int Months);

internal record OnThisDayEvidence(IEnumerable<CharacterDetail> Roster, IEnumerable<CharacterJourney> Journeys,
    IEnumerable<CharacterPlayedTime> Played, AtlasFeats Feats);

/// <summary>Anniversaries of retained workspace evidence, in the browser's time zone.</summary>
[ReadModel]
[LocalOperation(LocalAccess.Owner)]
public record OnThisDay(Anniversary[] Entries, bool IsDemo)
{
    static readonly OnThisDay _empty = new([], false);

    [NotAnExport("Owner-only memories from retained workspace records.")]
    public static ISubject<OnThisDay> AnniversariesForWorkspace(WorkspaceId workspaceId, string timeZoneId, IReadModels models, TimeProvider clock)
    {
        if (workspaceId is null || workspaceId == WorkspaceId.NotSet) return new BehaviorSubject<OnThisDay>(_empty);
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var zone)) return new BehaviorSubject<OnThisDay>(_empty);

        return models.Observe<ListedWorkspace>(row => row.Id == workspaceId)
            .Select(rows => rows.SingleOrDefault()).DistinctUntilChanged(workspace => workspace?.IsDemo)
            .Select(workspace => workspace is null ? Observable.Return(_empty) : ObserveEvidence(workspace, zone, models, clock))
            .Switch().AsLiveQuery();
    }

    static IObservable<OnThisDay> ObserveEvidence(ListedWorkspace workspace, TimeZoneInfo zone, IReadModels models, TimeProvider clock)
    {
        var roster = models.Observe<CharacterDetail>(row => row.WorkspaceId == workspace.Id && row.IsDemo == workspace.IsDemo).Replay(1).RefCount();
        // Journey rows have no workspace id; observe only the scoped roster's streams.
        var journeys = roster.Select(rows => rows.Select(row => row.Id).OrderBy(id => id.Value).ToArray())
            .DistinctUntilChanged(ids => string.Join(",", ids.Select(id => id.Value)))
            .Select(ids => ids.Length == 0 ? Observable.Return(Enumerable.Empty<CharacterJourney>()) :
                models.Observe<CharacterJourney>(row => ids.Contains(row.Id))).Switch();
        return Observable.CombineLatest(roster, journeys, models.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspace.Id),
            AtlasFeats.FeatsInWorkspace(workspace.Id, zone.Id, models, clock),
            (characters, journey, played, feats) => Build(new(characters, journey, played, feats), workspace.IsDemo, clock.GetUtcNow(), zone));
    }

    internal static OnThisDay Build(OnThisDayEvidence evidence, bool isDemo, DateTimeOffset now, TimeZoneInfo zone)
    {
        var characters = evidence.Roster.Where(row => row.IsDemo == isDemo).ToArray();
        var names = characters.Where(row => row.RetiredAt is null).ToDictionary(row => row.Id, row => row.Name);
        var journeyMoments = LinkedObservations.ForActive(characters, evidence.Journeys, row => row.Id, CharacterJourney.Combine)
            .SelectMany(row => JourneyMoments(row, names[row.Id])).Where(moment => moment.At <= now).ToArray();
        var journeyLevels = journeyMoments.Where(moment => moment.Kind == OnThisDayKind.LevelReached)
            .Select(moment => (moment.CharacterId, moment.Level)).ToHashSet();
        var snapshots = LinkedObservations.ForActive(characters, evidence.Played, row => row.Id, CharacterPlayedTime.Combine).ToArray();
        var levelUps = snapshots.SelectMany(row => LevelUps(row, names[row.Id], now))
            .Where(moment => !journeyLevels.Contains((moment.CharacterId, moment.Level)));
        // Level records use the snapshots already loaded above; no additional farm or ledger reads are needed for them.
        var bests = PersonalBests.FastestLevels(snapshots, now).Select(row => new OnThisDayMoment($"best/{row.CharacterId.Value}/{row.Level}",
            OnThisDayKind.PersonalBest, row.At, row.CharacterId, names[row.CharacterId], Level: row.Level));
        var earned = evidence.Feats.IsDemo == isDemo ? EarnedFeats(evidence.Feats) : [];
        var moments = journeyMoments.Concat(levelUps).Concat(earned).Concat(bests);
        return new(Pick(moments, LocalDate(now, zone), zone), isDemo);
    }

    static IEnumerable<OnThisDayMoment> JourneyMoments(CharacterJourney journey, CharacterName name)
    {
        foreach (var moment in journey.Moments)
        {
            OnThisDayKind? kind = moment.Kind switch
            {
                JourneyMomentKind.LevelReached when moment.Number is > 0 => OnThisDayKind.LevelReached,
                JourneyMomentKind.ZoneFirstVisited when !string.IsNullOrWhiteSpace(moment.Subject) => OnThisDayKind.FirstZoneVisit,
                JourneyMomentKind.BossKilled when !string.IsNullOrWhiteSpace(moment.Subject) => OnThisDayKind.BossKilled,
                _ => null,
            };
            if (kind is { } value) yield return new($"journey/{journey.Id.Value}/{moment.Key}", value, moment.OccurredAt,
                journey.Id, name, moment.Subject, moment.Number);
        }
    }

    static IEnumerable<OnThisDayMoment> LevelUps(CharacterPlayedTime played, CharacterName name, DateTimeOffset now) =>
        played.Snapshots.Where(row => row.Reason == ProgressSnapshotReason.LevelUp && row.Level is > 0 && row.At <= now)
            .DistinctBy(row => row.Level).Select(row => new OnThisDayMoment($"level/{played.Id.Value}/{row.Level}", OnThisDayKind.LevelReached,
                row.At, played.Id, name, Level: row.Level, FromPlayedTime: true));

    static IEnumerable<OnThisDayMoment> EarnedFeats(AtlasFeats feats) =>
        from feat in feats.Entries
        from tier in feat.Tiers
        where tier.EarnedAt.HasValue
        select new OnThisDayMoment($"feat/{feat.Id}/{tier.Medal}", OnThisDayKind.FeatEarned, tier.EarnedAt!.Value,
            tier.CharacterId, Feat: new(feat.Id, tier.Medal, tier.WeekStart));

    internal static Anniversary[] Pick(IEnumerable<OnThisDayMoment> moments, DateOnly today, TimeZoneInfo timeZone) =>
        [.. moments.Where(moment => moment.Kind != OnThisDayKind.Death)
            .Select(moment => new Anniversary(moment, MonthsSince(LocalDate(moment.At, timeZone), today)))
            .Where(entry => entry.Months > 0)
            .OrderByDescending(entry => entry.Months).ThenBy(entry => entry.Moment.Kind)
            .ThenBy(entry => entry.Moment.Key, StringComparer.Ordinal).Take(3)];

    static DateOnly LocalDate(DateTimeOffset instant, TimeZoneInfo zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);

    static int MonthsSince(DateOnly date, DateOnly today)
    {
        var months = ((today.Year - date.Year) * 12) + today.Month - date.Month;
        if (!IsAnniversaryInterval(months)) return 0;
        return today.Day == date.Day || ObservesLeapDay(date, today) ? months : 0;
    }

    static bool IsAnniversaryInterval(int months) => months switch
    {
        <= 0 => false,
        1 or 3 or 6 => true,
        _ => months % 12 == 0,
    };

    // Annual anniversaries of a leap day move to 28 February in non-leap years.
    static bool ObservesLeapDay(DateOnly date, DateOnly today) =>
        date is { Month: 2, Day: 29 } && today is { Month: 2, Day: 28 } && !DateTime.IsLeapYear(today.Year);
}
