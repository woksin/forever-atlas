using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Progression.Leveling.PlayedTime;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Progression.Leveling.RestedXp;

/// <summary>Rested XP advice derived from the workspace's own observations, not a stored game state.</summary>
[ReadModel]
public record RestedXpBank(int MinimumPairs, RestedXpAlt[] Alts, CharacterId? SuggestedAltId)
{
    public static ISubject<RestedXpBank> RestedXpInWorkspace(WorkspaceId workspaceId, IReadModels models, TimeProvider clock) =>
        Observable.CombineLatest(
            models.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null),
            models.Observe<CharacterDetail>(row => row.WorkspaceId == workspaceId),
            models.Observe<CharacterPlayedTime>(row => row.WorkspaceId == workspaceId),
            Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(1)),
            (directory, roster, observations, _) => RestedXpRules.Evaluate(PinnedSections.Apply(directory, roster),
                LinkedObservations.ForActive(roster, observations, row => row.Id, LatestHistory), clock.GetUtcNow())).AsLiveQuery();

    // A linked alias may supply the latest reading, but two logs must not be joined to make a pair.
    internal static CharacterPlayedTime? LatestHistory(CharacterId id, CharacterPlayedTime[] rows) =>
        rows.Where(row => row.Snapshots.Any()).OrderByDescending(row => row.Snapshots.Last().At).FirstOrDefault() is { } latest
            ? latest with { Id = id }
            : null;
}

public record RestedXpAlt(
    CharacterId Id,
    CharacterName Name,
    bool IsDemo,
    DateTimeOffset? LogoutAt,
    long? RestedXpAtLogout,
    long? XpMaxAtLogout,
    bool? WasResting,
    int Pairs,
    RestedXpRange? Forecast,
    long? ObservedXpAtLogout = null);

/// <summary>Estimated bank on logging in now, if the character has stayed offline since the observed logout.</summary>
public record RestedXpRange(long Low, long High, bool LikelyFull, bool Wasting);

static class RestedXpRules
{
    const int MinimumPairs = 3;
    static readonly TimeSpan _minimumOffline = TimeSpan.FromMinutes(30);

    public static RestedXpBank Evaluate(IEnumerable<CharacterDirectoryEntry> directory, IEnumerable<CharacterPlayedTime> observations, DateTimeOffset now)
    {
        var byCharacter = observations.ToDictionary(row => row.Id);
        var alts = directory.Select(row => Alt(row, byCharacter.GetValueOrDefault(row.Id), now))
            .OrderBy(row => row.Name.Value, StringComparer.OrdinalIgnoreCase).ThenBy(row => row.Id.Value).ToArray();
        var suggestion = alts.Where(row => row.Forecast is { Low: > 0 })
            .OrderByDescending(row => row.Forecast!.Wasting).ThenByDescending(row => row.Forecast!.LikelyFull)
            .ThenByDescending(row => row.Forecast!.Low).FirstOrDefault();
        return new(MinimumPairs, alts, suggestion?.Id);
    }

    internal static RestedXpAlt Alt(CharacterDirectoryEntry row, CharacterPlayedTime? history, DateTimeOffset now)
    {
        var snapshots = history?.Snapshots.ToArray() ?? [];
        var logout = snapshots.LastOrDefault(snapshot => snapshot.Reason == ProgressSnapshotReason.Logout);
        var alt = new RestedXpAlt(row.Id, row.Name, row.IsDemo, logout?.At, logout?.RestedXp, logout?.XpMax, logout?.IsResting, 0, null, logout?.Xp);
        if (logout is null || logout != snapshots.LastOrDefault() || !CanProject(row.Level, logout, now)) return alt;
        return WithForecast(alt, logout, snapshots, now);
    }

    static bool CanProject(int? level, ObservedProgressSnapshot logout, DateTimeOffset now) =>
        logout.At <= now && logout.IsResting.HasValue && logout.Level == (level ?? logout.Level) && HasBar(logout);

    static RestedXpAlt WithForecast(RestedXpAlt alt, ObservedProgressSnapshot logout, ObservedProgressSnapshot[] snapshots, DateTimeOffset now)
    {
        var pairs = snapshots.Zip(snapshots.Skip(1), (from, to) => Pair(from, to, logout)).OfType<OfflinePair>().ToArray();
        var cap = InferredCap(pairs, snapshots, logout);
        var rates = pairs.Where(pair => cap is null || pair.Finish < cap.Value).ToArray();
        return alt with { Pairs = rates.Length, Forecast = Forecast(logout, now - logout.At, rates, cap) };
    }

    static bool HasBar(ObservedProgressSnapshot snapshot) => snapshot is
        { Level: > 0, XpMax: > 0 and <= int.MaxValue, Xp: >= 0, RestedXp: >= 0 and <= int.MaxValue } && snapshot.Xp < snapshot.XpMax;

    static OfflinePair? Pair(ObservedProgressSnapshot from, ObservedProgressSnapshot to, ObservedProgressSnapshot latest)
    {
        if (!ConsecutiveOfflineReadings(from, to) || from.IsResting != latest.IsResting || !SameBar(latest, from)) return null;
        if (!HasBar(from) || !HasBar(to) || !SameBar(from, to) || from.Xp != to.Xp || to.RestedXp < from.RestedXp) return null;
        var offline = to.At - from.At;
        return offline < _minimumOffline ? null : new(from.RestedXp!.Value, to.RestedXp!.Value, offline);
    }

    static bool ConsecutiveOfflineReadings(ObservedProgressSnapshot from, ObservedProgressSnapshot to) =>
        from.Reason == ProgressSnapshotReason.Logout && to is { Reason: ProgressSnapshotReason.Login, InitialLogin: true } &&
        from.Sequence is > 0 and < long.MaxValue && to.Sequence == from.Sequence + 1;

    static bool SameBar(ObservedProgressSnapshot a, ObservedProgressSnapshot b) => a.Level == b.Level && a.XpMax == b.XpMax;

    static long? InferredCap(OfflinePair[] pairs, ObservedProgressSnapshot[] snapshots, ObservedProgressSnapshot latest)
    {
        if (pairs.Length == 0) return null;
        var top = pairs.Max(pair => pair.Finish);
        // Look for both a gain up to the plateau and a later offline interval holding there. A larger reading disproves it.
        return HeldAfterReaching(pairs, top) && !snapshots.Any(row => SameBar(row, latest) && row.RestedXp > top) ? top : null;
    }

    static bool HeldAfterReaching(IEnumerable<OfflinePair> pairs, long top) => pairs
        .SkipWhile(pair => pair.Finish != top || pair.Start == top).Skip(1).Any(pair => pair.Start == top && pair.Finish == top);

    static RestedXpRange? Forecast(ObservedProgressSnapshot logout, TimeSpan offline, OfflinePair[] pairs, long? inferredCap)
    {
        if (pairs.Length < MinimumPairs) return null;
        if (inferredCap is null && offline > pairs.Max(pair => pair.Offline)) return null;
        var maximumBank = logout.XpMax!.Value * 3L / 2;
        var ceiling = Math.Min(inferredCap ?? maximumBank, maximumBank);
        var bank = logout.RestedXp!.Value;
        var amounts = pairs.Select(pair => bank + (pair.Finish - pair.Start) * (offline.Ticks / (decimal)pair.Offline.Ticks)).ToArray();
        var low = amounts.Min();
        var high = amounts.Max();
        return new((long)decimal.Floor(Math.Min(low, ceiling)), (long)decimal.Ceiling(Math.Min(high, ceiling)), low >= ceiling, low > ceiling);
    }

    sealed record OfflinePair(long Start, long Finish, TimeSpan Offline);
}
