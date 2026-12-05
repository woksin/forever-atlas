using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Positive death observations; the log cannot establish that no deaths occurred.</summary>
public record ExportedDeaths(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset ObservedAt,
    ObservedDeath[] Records)
{
    public const int CurrentVersion = 1;
    public const int MaximumEntries = 128;

    internal bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        ObservedAt > DateTimeOffset.UnixEpoch && Records is { Length: > 0 and <= MaximumEntries } &&
        Records.All(record => record is not null && record.IsValid(ObservedAt)) &&
        Records.Select(record => record.RecordId).Distinct(StringComparer.Ordinal).Count() == Records.Length;
}

/// <param name="Cause">Only a cause explicitly named by the client. Missing is unknown.</param>
public record ObservedDeath(string RecordId, DateTimeOffset At, int? Level = null, string? Zone = null, string? Cause = null)
{
    internal bool IsValid(DateTimeOffset observedAt) => IsPlain(RecordId, 128) && At > DateTimeOffset.UnixEpoch && At <= observedAt &&
        Level is null or (> 0 and <= 1000) && (Zone is null || IsPlain(Zone, 96)) && (Cause is null || IsPlain(Cause, 96));

    static bool IsPlain(string value, int maximum) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= maximum && !value.Any(char.IsControl) && !value.Contains('|');
}

[EventType("deaths-observed")]
public record DeathsObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, DateTimeOffset ObservedAt, ObservedDeath[] Records);
