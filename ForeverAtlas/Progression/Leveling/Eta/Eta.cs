using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Journey;
using ForeverAtlas.Characters.Journey.Timeline;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Charts;
using ForeverAtlas.Progression.Leveling.Experience;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Leveling.Eta;

/// <summary>Recent completed-level pace for one character, derived from the retained observations on read.</summary>
[ReadModel]
public record LevelingEta(CharacterId CharacterId, int? Level, int? LevelCap, bool IsDemo, LevelPace PlayedTime, LevelPace CalendarTime)
{
    public XpActivityPace? ActivityPace { get; init; }

    public LevelReading[] LevelHistory { get; init; } = [];

    public static ISubject<IEnumerable<LevelingEta>> LevelingEtaForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels models) =>
        Observable.CombineLatest(
            PinnedSections.Observe(workspaceId, models).Select(characters => characters.Where(character => character.Id == characterId)),
            CharacterPlayedTime.PlayedTimeForCharacter(workspaceId, characterId, models),
            ProgressChartRoster.ObserveMembers(workspaceId, characterId, models)
                .Select(ids => ids.Length == 0 ? Observable.Return<CharacterJourney?>(null) : models.Observe<CharacterJourney>(row => ids.Contains(row.Id))
                    .Select(rows => CharacterJourney.Combine(characterId, rows.OrderBy(row => row.Id != characterId).ThenBy(row => row.Id.Value).ToArray())))
                .Switch(),
            LinkedObservations.ObserveFor(characterId, models,
                ids => models.Observe<CharacterExperience>(row => row.WorkspaceId == workspaceId && ids.Contains(row.Id)),
                row => row.Id, rows => CharacterExperience.Combine(characterId, rows)),
            (characters, played, journey, xp) => Compose(characters.FirstOrDefault(), played.FirstOrDefault(), journey, xp.FirstOrDefault()))
        .AsLiveQuery();

    internal static IEnumerable<LevelingEta> Compose(CharacterDirectoryEntry? character, CharacterPlayedTime? played, CharacterJourney? journey, CharacterExperience? experience = null)
    {
        if (character is null) return [];

        var eta = Evaluate(character, played, journey).Eta;
        var snapshots = (played?.Snapshots ?? []).ToArray();
        return [eta with
        {
            ActivityPace = XpActivityPace.From(experience, snapshots, eta.Level),
            LevelHistory = LevelReading.From(snapshots, journey?.Moments ?? [])
        }];
    }

    internal static (LevelingEta Eta, DateTimeOffset? LevelObservedAt) Evaluate(
        CharacterDirectoryEntry character, CharacterPlayedTime? played, CharacterJourney? journey)
    {
        var snapshots = (played?.Snapshots ?? []).ToArray();
        var moments = journey?.Moments ?? [];
        var reachedAt = ReachedAt(snapshots, moments);
        var (level, observedAt) = LatestHighestLevel(character, snapshots, moments);
        return (new(character.Id, level, level > TargetLevel.Cap ? null : TargetLevel.Cap, character.IsDemo,
            LevelPace.FromConsecutiveStarts(PlayedTimeRules.PlayedAtLevelStart(snapshots), (from, to) => to.Seconds - from.Seconds, start => start.ObservedAt),
            LevelPace.FromConsecutiveStarts(reachedAt, (from, to) => (to - from).TotalSeconds, start => start)), observedAt);
    }

    // Age belongs to the evidence for the displayed level, not to a more recent import that may not have seen it.
    static (int? Level, DateTimeOffset? At) LatestHighestLevel(
        CharacterDirectoryEntry character, IEnumerable<ObservedProgressSnapshot> snapshots, IEnumerable<JourneyMoment> moments) =>
        snapshots.Select(snapshot => (snapshot.Level, At: (DateTimeOffset?)snapshot.At))
            .Concat(moments.Where(moment => moment.Kind == JourneyMomentKind.LevelReached)
                .Select(moment => (Level: moment.Number, At: (DateTimeOffset?)moment.OccurredAt)))
            .Append((character.Level, character.LastObservedAt))
            .Where(observation => observation.Level is > 0)
            .OrderByDescending(observation => observation.Level).ThenByDescending<(int? Level, DateTimeOffset? At), DateTimeOffset?>(observation => observation.At)
            .FirstOrDefault();

    // Both inputs are oldest first; prefer a directly observed level-up over an imported journey moment.
    static Dictionary<int, DateTimeOffset> ReachedAt(IEnumerable<ObservedProgressSnapshot> snapshots, IEnumerable<JourneyMoment> moments) =>
        snapshots.Where(snapshot => snapshot is { Reason: ProgressSnapshotReason.LevelUp, Level: > 0 })
            .Select(snapshot => (Level: snapshot.Level!.Value, snapshot.At))
            .Concat(moments.Where(moment => moment is { Kind: JourneyMomentKind.LevelReached, Number: > 0 })
                .Select(moment => (Level: moment.Number!.Value, At: moment.OccurredAt)))
            .GroupBy(moment => moment.Level)
            .ToDictionary(level => level.Key, level => level.First().At);
}

/// <summary>Observed seconds per completed level. A range needs at least two measured levels on that clock.</summary>
public record LevelPace(int SampleCount, double? MinimumSeconds, double? MedianSeconds, double? MaximumSeconds)
{
    const int MinimumSamples = 2;
    const int MaximumSamples = 5;

    internal DateTimeOffset? OldestSampleAt { get; init; }

    internal DateTimeOffset? NewestSampleAt { get; init; }

    internal LevelPace ForLevels(int levels) => this with
    {
        MinimumSeconds = MinimumSeconds * levels,
        MedianSeconds = MedianSeconds * levels,
        MaximumSeconds = MaximumSeconds * levels
    };

    internal static LevelPace FromConsecutiveStarts<T>(IReadOnlyDictionary<int, T> starts, Func<T, T, double> secondsBetween,
        Func<T, DateTimeOffset> observedAt)
    {
        var samples = starts.Where(start => starts.ContainsKey(start.Key - 1))
            .Select(start => (Level: start.Key, From: starts[start.Key - 1], To: start.Value))
            .Select(pair => (pair.Level, Seconds: secondsBetween(pair.From, pair.To), From: observedAt(pair.From), To: observedAt(pair.To)))
            .Where(sample => sample.Seconds > 0)
            .OrderByDescending(sample => sample.Level)
            .Take(MaximumSamples)
            .ToArray();
        if (samples.Length == 0) return new(0, null, null, null);

        var seconds = samples.Select(sample => sample.Seconds).Order().ToArray();
        var pace = seconds.Length < MinimumSamples
            ? new LevelPace(seconds.Length, null, null, null)
            : new LevelPace(seconds.Length, seconds[0], (seconds[(seconds.Length - 1) / 2] + seconds[seconds.Length / 2]) / 2, seconds[^1]);
        return pace with
        {
            OldestSampleAt = samples.Min(sample => sample.From <= sample.To ? sample.From : sample.To),
            NewestSampleAt = samples.Max(sample => sample.From >= sample.To ? sample.From : sample.To)
        };
    }
}
