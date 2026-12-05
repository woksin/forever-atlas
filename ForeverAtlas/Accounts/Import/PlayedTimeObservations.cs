using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// A bounded log of level and experience snapshots. Played time is present only on the snapshots taken when the client
/// reported it; a missing section or snapshot means unknown, never zero.
/// </summary>
public record ExportedPlayedTime(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedProgressSnapshot> Snapshots)
{
    public const int CurrentVersion = 1;

    /// <summary>The addon keeps 200; the larger bound lets a workspace export carry what several imports accumulated.</summary>
    public const int MaximumEntries = 1000;

    public bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        Snapshots is not null && Snapshots.Take(MaximumEntries + 1).Count() <= MaximumEntries &&
        Snapshots.All(snapshot => snapshot is not null && snapshot.IsValid()) &&
        Snapshots.Select(snapshot => snapshot.RecordId).Distinct(StringComparer.Ordinal).Count() == Snapshots.Count();
}

public enum ProgressSnapshotReason
{
    Login = 0,
    Logout = 1,
    LevelUp = 2,

    /// <summary>The client reported played time, for example after /played.</summary>
    Played = 3
}

/// <param name="Sequence">The addon's per-character counter. Consecutive values prove that no snapshot between two retained ones was dropped.</param>
/// <param name="RestedXp">Absent when the character has no rested experience or the client did not report it.</param>
/// <param name="TotalPlayedSeconds">Only on <see cref="ProgressSnapshotReason.Played"/> snapshots.</param>
/// <param name="LevelPlayedSeconds">Played time on <paramref name="Level"/> when the client reported it.</param>
public record ObservedProgressSnapshot(
    string RecordId,
    ProgressSnapshotReason Reason,
    DateTimeOffset At,
    long? Sequence = null,
    int? Level = null,
    long? Xp = null,
    long? XpMax = null,
    long? RestedXp = null,
    long? TotalPlayedSeconds = null,
    long? LevelPlayedSeconds = null)
{
    const int MaximumLevel = 1000;
    static readonly DateTimeOffset _latest = DateTimeOffset.MaxValue.AddHours(-1);

    internal bool IsValid() => !string.IsNullOrWhiteSpace(RecordId) && RecordId.Length <= 128 &&
        Enum.IsDefined(Reason) && At > DateTimeOffset.UnixEpoch && At <= _latest &&
        Sequence is null or > 0 && Level is null or (> 0 and <= MaximumLevel) &&
        Xp is null or >= 0 && XpMax is null or >= 0 && RestedXp is null or >= 0 &&
        (Reason == ProgressSnapshotReason.Played
            ? TotalPlayedSeconds is >= 0 && (LevelPlayedSeconds is null || (LevelPlayedSeconds >= 0 && LevelPlayedSeconds <= TotalPlayedSeconds))
            : TotalPlayedSeconds is null && LevelPlayedSeconds is null);
}

[EventType("played-time-observed")]
public record PlayedTimeObserved(
    WorkspaceId WorkspaceId,
    AccountAlias AccountAlias,
    ImportBatchId ImportBatchId,
    SourceName Source,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedProgressSnapshot> Snapshots);
