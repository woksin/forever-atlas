using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Progression.Leveling.PlayedTime;

/// <summary>Retained level, experience and played-time snapshots of one character, oldest first.</summary>
[ReadModel]
public record CharacterPlayedTime(
    CharacterId Id,
    WorkspaceId WorkspaceId,
    AccountAlias AccountAlias,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedProgressSnapshot> Snapshots)
{
    public const int MaximumSnapshots = ExportedPlayedTime.MaximumEntries;

    public static ISubject<IEnumerable<CharacterPlayedTime>> PlayedTimeForCharacter(WorkspaceId workspaceId, CharacterId characterId, IReadModels rm) =>
        LinkedObservations.ObserveFor(characterId, rm,
            ids => rm.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspaceId && ids.Contains(row.Id)), row => row.Id,
            rows => Combine(characterId, rows)).AsLiveQuery();

    internal static CharacterPlayedTime? Combine(CharacterId id, CharacterPlayedTime[] rows) =>
        LinkedObservations.Latest(rows, row => row.ObservedAt) is { } latest ? latest with
        {
            Id = id,
            Snapshots = [.. rows.SelectMany(row => row.Snapshots).DistinctBy(snapshot => snapshot.RecordId)
                .OrderBy(snapshot => snapshot.At).ThenBy(snapshot => snapshot.Sequence ?? long.MaxValue)
                .ThenBy(snapshot => snapshot.RecordId, StringComparer.Ordinal)]
        } : null;

    public static CharacterPlayedTime Reduce(PlayedTimeObserved observed, CharacterPlayedTime? current, EventContext context)
    {
        // Prefer the previously observed record for a repeated key. A new batch is not a new snapshot.
        var snapshots = (current?.Snapshots ?? []).Concat(observed.Snapshots).DistinctBy(snapshot => snapshot.RecordId)
            .OrderBy(snapshot => snapshot.At).ThenBy(snapshot => snapshot.Sequence ?? long.MaxValue)
            .ThenBy(snapshot => snapshot.RecordId, StringComparer.Ordinal)
            .TakeLast(MaximumSnapshots).ToArray();
        var observedAt = Nullable.Compare(observed.ObservedAt, current?.ObservedAt) > 0 ? observed.ObservedAt : current?.ObservedAt;
        return new(new CharacterId(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, observed.AccountAlias, observedAt, snapshots);
    }

    public static CharacterPlayedTime? Reduce(WorkspaceItemRemoved removed, CharacterPlayedTime? current) => null;
    public static CharacterPlayedTime? Reduce(CharacterRemovedWithWorkspace removed, CharacterPlayedTime? current) => null;
}

/// <summary>
/// Played time and leveling pace of every character in a workspace, derived on read from the retained snapshots.
/// A null value is unknown; nothing is filled in for a character without a played-time observation.
/// </summary>
/// <param name="TotalPlayedSeconds">Sum of the latest observed totals. A lower bound while <paramref name="UnknownCharacters"/> is above zero.</param>
[ReadModel]
public record PlayedTimeOverview(
    long? TotalPlayedSeconds,
    int ObservedCharacters,
    int UnknownCharacters,
    IEnumerable<AccountPlayedTime> Accounts,
    IEnumerable<CharacterPlayedTimeRow> Characters)
{
    public static ISubject<PlayedTimeOverview> PlayedTimeInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
            PinnedSections.Observe(workspaceId, rm),
            rm.Observe<CharacterDetail>(character => character.WorkspaceId == workspaceId),
            rm.Observe<CharacterPlayedTime>(played => played.WorkspaceId == workspaceId),
            (directory, characters, played) => PlayedTimeRules.Evaluate(directory,
                LinkedObservations.ForActive(characters, played, row => row.Id, CharacterPlayedTime.Combine))).AsLiveQuery();
}

/// <summary>One imported account. Only characters with retained snapshots are attributed to an account.</summary>
public record AccountPlayedTime(AccountAlias AccountAlias, long? TotalPlayedSeconds, int ObservedCharacters, int UnknownCharacters);

/// <param name="PlayedObservedAt">When the client last reported played time. The total has not been advanced since then.</param>
/// <param name="LastLoginAt">Latest retained login snapshot, not proof of the character's latest login.</param>
/// <param name="XpPerPlayedHour">Experience gained per played hour between <paramref name="PaceFrom"/> and <paramref name="PaceTo"/>.</param>
/// <param name="PaceIsEstimate">True when played time was approximated by the observed login sessions instead of two played-time observations.</param>
public record CharacterPlayedTimeRow(
    CharacterId Id,
    CharacterName Name,
    int? Level,
    bool IsDemo,
    AccountAlias? AccountAlias,
    long? TotalPlayedSeconds,
    long? LevelPlayedSeconds,
    int? PlayedAtLevel,
    DateTimeOffset? PlayedObservedAt,
    DateTimeOffset? LastLoginAt,
    DateTimeOffset? LastSnapshotAt,
    double? XpPerPlayedHour,
    bool PaceIsEstimate,
    DateTimeOffset? PaceFrom,
    DateTimeOffset? PaceTo,
    IEnumerable<LevelTimelineEntry> Timeline,
    IEnumerable<PlayedObservation> PlayedObservations);

/// <param name="ReachedAt">When the level-up was observed; null when it was not.</param>
/// <param name="PlayedSeconds">Played time spent on the level, or so far when <paramref name="IsCurrent"/>.</param>
/// <param name="IsEstimate">True when derived from observed login sessions instead of played-time observations.</param>
public record LevelTimelineEntry(int Level, DateTimeOffset? ReachedAt, long? PlayedSeconds, bool IsEstimate, bool IsCurrent);

public record PlayedObservation(DateTimeOffset At, long TotalPlayedSeconds);

static class PlayedTimeRules
{
    /// <summary>A shorter span gives a rate dominated by rounding and by a single quest turn-in.</summary>
    const long MinimumPaceSeconds = 300;

    public static PlayedTimeOverview Evaluate(IEnumerable<CharacterDirectoryEntry> characters, IEnumerable<CharacterPlayedTime> played)
    {
        var byCharacter = played.DistinctBy(row => row.Id).ToDictionary(row => row.Id);
        var rows = characters.OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase)
            .Select(character => Row(character, byCharacter.GetValueOrDefault(character.Id))).ToArray();
        var accounts = rows.Where(row => row.AccountAlias is not null).GroupBy(row => row.AccountAlias!)
            .Select(account => new AccountPlayedTime(account.Key, Total(account), account.Count(row => row.TotalPlayedSeconds is not null),
                account.Count(row => row.TotalPlayedSeconds is null)))
            .OrderBy(account => account.AccountAlias.Value, StringComparer.Ordinal).ToArray();
        return new(Total(rows), rows.Count(row => row.TotalPlayedSeconds is not null), rows.Count(row => row.TotalPlayedSeconds is null), accounts, rows);
    }

    static long? Total(IEnumerable<CharacterPlayedTimeRow> rows) =>
        rows.Any(row => row.TotalPlayedSeconds is not null) ? rows.Sum(row => row.TotalPlayedSeconds ?? 0) : null;

    internal static bool IsPlayedObservation(ObservedProgressSnapshot snapshot) =>
        snapshot is { Reason: ProgressSnapshotReason.Played, TotalPlayedSeconds: not null };

    static CharacterPlayedTimeRow Row(CharacterDirectoryEntry character, CharacterPlayedTime? record)
    {
        var snapshots = (record?.Snapshots ?? []).ToArray();
        var observations = snapshots.Where(IsPlayedObservation).ToArray();
        var latest = observations.LastOrDefault();
        var pace = Pace(snapshots, observations);
        return new(character.Id, character.Name, character.Level ?? snapshots.LastOrDefault(snapshot => snapshot.Level is not null)?.Level,
            character.IsDemo, record?.AccountAlias, latest?.TotalPlayedSeconds, latest?.LevelPlayedSeconds, latest?.Level, latest?.At,
            snapshots.LastOrDefault(snapshot => snapshot.Reason == ProgressSnapshotReason.Login)?.At, snapshots.LastOrDefault()?.At,
            pace?.Rate, pace?.IsEstimate ?? false, pace?.From, pace?.To, Timeline(snapshots, latest),
            observations.Select(snapshot => new PlayedObservation(snapshot.At, snapshot.TotalPlayedSeconds!.Value)).ToArray());
    }

    // A played-time observation gives the played total at which its level began: total minus time on the level.
    internal static IReadOnlyDictionary<int, (long Seconds, DateTimeOffset ObservedAt)> PlayedAtLevelStart(ObservedProgressSnapshot[] snapshots) => snapshots
        .Where(snapshot => snapshot is { Reason: ProgressSnapshotReason.Played, Level: not null, TotalPlayedSeconds: not null, LevelPlayedSeconds: not null })
        .GroupBy(snapshot => snapshot.Level!.Value)
        .ToDictionary(level => level.Key, level =>
        {
            var latest = level.Last();
            return (latest.TotalPlayedSeconds!.Value - latest.LevelPlayedSeconds!.Value, latest.At);
        });

    internal static IEnumerable<LevelTimelineEntry> Timeline(ObservedProgressSnapshot[] snapshots, ObservedProgressSnapshot? latestPlayed)
    {
        var levels = snapshots.Where(snapshot => snapshot.Level is not null).Select(snapshot => snapshot.Level!.Value).Distinct().Order().ToArray();
        if (levels.Length == 0) return [];

        var startedAtPlayed = PlayedAtLevelStart(snapshots);
        var reachedAt = snapshots.Where(snapshot => snapshot is { Reason: ProgressSnapshotReason.LevelUp, Level: not null })
            .GroupBy(snapshot => snapshot.Level!.Value).ToDictionary(level => level.Key, level => level.First().At);
        var current = snapshots.Last(snapshot => snapshot.Level is not null).Level!.Value;
        var sessions = OnlineSessions.From(snapshots);

        return levels.Select(level =>
        {
            DateTimeOffset? reached = reachedAt.TryGetValue(level, out var at) ? at : null;
            if (startedAtPlayed.TryGetValue(level, out var from) && startedAtPlayed.TryGetValue(level + 1, out var to) && to.Seconds >= from.Seconds)
                return new LevelTimelineEntry(level, reached, to.Seconds - from.Seconds, false, false);
            if (reached is not null && reachedAt.TryGetValue(level + 1, out var next) && sessions.OnlineSeconds(reached.Value, next) is { } online)
                return new LevelTimelineEntry(level, reached, online, true, false);
            return level == current && latestPlayed?.Level == level
                ? new LevelTimelineEntry(level, reached, latestPlayed.LevelPlayedSeconds, false, true)
                : new LevelTimelineEntry(level, reached, null, false, level == current);
        }).ToArray();
    }

    static PaceResult? Pace(ObservedProgressSnapshot[] snapshots, ObservedProgressSnapshot[] observations)
    {
        var isEstimate = observations.Length < 2;
        var measured = isEstimate ? snapshots.Where(snapshot => snapshot is { Level: not null, Xp: not null }).ToArray() : observations;
        if (measured.Length < 2) return null;
        var (from, to) = (measured[0], measured[^1]);
        var seconds = isEstimate ? OnlineSessions.From(snapshots).OnlineSeconds(from.At, to.At) : to.TotalPlayedSeconds - from.TotalPlayedSeconds;
        var gained = ExperienceGained(snapshots, from, to);
        return seconds is null or < MinimumPaceSeconds || gained is null ? null
            : new(gained.Value * 3600d / seconds.Value, isEstimate, from.At, to.At);
    }

    /// <summary>Experience between two snapshots. Unknown when the bar size of a level in between was never observed.</summary>
    internal static long? ExperienceGained(ObservedProgressSnapshot[] snapshots, ObservedProgressSnapshot from, ObservedProgressSnapshot to)
    {
        if (from.Level is not { } first || to.Level is not { } last || from.Xp is not { } start || to.Xp is not { } end || last < first) return null;
        if (first == last) return end >= start ? end - start : null;
        if (from.XpMax is not { } firstBar || firstBar < start) return null;
        var gained = firstBar - start + end;
        for (var level = first + 1; level < last; level++)
        {
            var bar = snapshots.LastOrDefault(snapshot => snapshot.Level == level && snapshot.XpMax is > 0)?.XpMax;
            if (bar is null) return null;
            gained += bar.Value;
        }

        return gained;
    }

    sealed record PaceResult(double Rate, bool IsEstimate, DateTimeOffset From, DateTimeOffset To);
}

/// <summary>
/// Stretches during which the character was observed online: from a login snapshot to the last snapshot before the next login.
/// Summing them approximates played time, and misses whatever followed the last snapshot of a session that had no logout snapshot.
/// </summary>
sealed class OnlineSessions
{
    readonly List<(DateTimeOffset Start, DateTimeOffset End)> _spans = [];

    // Instants at which the retained snapshots stop being consecutive; nothing is known across them.
    readonly List<DateTimeOffset> _gaps = [];
    DateTimeOffset? _first;

    public static OnlineSessions From(ObservedProgressSnapshot[] snapshots)
    {
        var sessions = new OnlineSessions { _first = snapshots.FirstOrDefault()?.At };
        ObservedProgressSnapshot? previous = null;
        foreach (var snapshot in snapshots)
        {
            var consecutive = previous?.Sequence is { } before && snapshot.Sequence == before + 1;
            if (previous is not null && !consecutive) sessions._gaps.Add(snapshot.At);
            if (previous is null || !consecutive || snapshot.Reason == ProgressSnapshotReason.Login)
                sessions._spans.Add((snapshot.At, snapshot.At));
            else
                sessions._spans[^1] = (sessions._spans[^1].Start, snapshot.At);
            previous = snapshot;
        }

        return sessions;
    }

    /// <summary>Observed online seconds within the span, or null when the span is not covered by consecutive snapshots.</summary>
    public long? OnlineSeconds(DateTimeOffset from, DateTimeOffset to)
    {
        if (_first is null || from < _first || to < from || _gaps.Any(gap => gap > from && gap <= to)) return null;
        return (long)_spans.Sum(span => Math.Max(0, ((span.End < to ? span.End : to) - (span.Start > from ? span.Start : from)).TotalSeconds));
    }
}
