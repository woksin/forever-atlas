using System.Text.Json;
using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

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
/// <param name="RestedXp">Absent when the client did not report a number, including clients that use nil for no bonus.</param>
/// <param name="TotalPlayedSeconds">Only on <see cref="ProgressSnapshotReason.Played"/> snapshots.</param>
/// <param name="LevelPlayedSeconds">Played time on <paramref name="Level"/> when the client reported it.</param>
public record ObservedProgressSnapshot(
    string RecordId,
    ProgressSnapshotReason Reason,
    DateTimeOffset At,
    long? Sequence = null,
    int? Level = null,
    long? Xp = null,
    [property: JsonConverter(typeof(OptionalObservedXpConverter))] long? XpMax = null,
    [property: JsonConverter(typeof(OptionalObservedXpConverter))] long? RestedXp = null,
    long? TotalPlayedSeconds = null,
    long? LevelPlayedSeconds = null)
{
    const int MaximumLevel = 1000;
    static readonly DateTimeOffset _latest = DateTimeOffset.MaxValue.AddHours(-1);

    /// <summary>Resting status at logout, only when explicitly reported by the client.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull), JsonConverter(typeof(OptionalObservedFlagConverter))]
    public bool? IsResting { get; init; }

    /// <summary>Whether the client identified the login as an initial world entry rather than a UI reload.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull), JsonConverter(typeof(OptionalObservedFlagConverter))]
    public bool? InitialLogin { get; init; }

    internal bool IsValid() => !string.IsNullOrWhiteSpace(RecordId) && RecordId.Length <= 128 &&
        Enum.IsDefined(Reason) && At > DateTimeOffset.UnixEpoch && At <= _latest &&
        Sequence is null or > 0 && Level is null or (> 0 and <= MaximumLevel) &&
        Xp is null or >= 0 && XpMax is null or >= 0 && RestedXp is null or >= 0 &&
        (Reason == ProgressSnapshotReason.Played
            ? TotalPlayedSeconds is >= 0 && (LevelPlayedSeconds is null || (LevelPlayedSeconds >= 0 && LevelPlayedSeconds <= TotalPlayedSeconds))
            : TotalPlayedSeconds is null && LevelPlayedSeconds is null);
}

sealed class OptionalObservedXpConverter : JsonConverter<long?>
{
    public OptionalObservedXpConverter() { }

    public override long? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number && reader.TryGetInt64(out var xp) && xp >= 0) return xp;
        reader.Skip();
        return null;
    }

    public override void Write(Utf8JsonWriter writer, long? value, JsonSerializerOptions options)
    {
        if (value is { } xp) writer.WriteNumberValue(xp);
        else writer.WriteNullValue();
    }
}

sealed class OptionalObservedFlagConverter : JsonConverter<bool?>
{
    public OptionalObservedFlagConverter() { }

    public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.True) return true;
        if (reader.TokenType == JsonTokenType.False) return false;
        reader.Skip();
        return null;
    }

    public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
    {
        if (value is { } flag) writer.WriteBooleanValue(flag);
        else writer.WriteNullValue();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("played-time-observed")]
public record PlayedTimeObserved(
    WorkspaceId WorkspaceId,
    AccountAlias AccountAlias,
    ImportBatchId ImportBatchId,
    SourceName Source,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedProgressSnapshot> Snapshots);
