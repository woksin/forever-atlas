using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>A bounded append-only log, not proof of every entry made by the character.</summary>
public record ExportedInstanceEntries(
    int Version,
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedInstanceEntry> Entries)
{
    public const int CurrentVersion = 1;
    public const int MaximumEntries = 200;

    public bool IsValid() => Version == CurrentVersion && Completeness == SectionCompleteness.Partial &&
        Entries is not null && Entries.Take(MaximumEntries + 1).Count() <= MaximumEntries &&
        Entries.All(entry => entry is not null && entry.IsValid()) &&
        Entries.Select(entry => entry.RecordId).Distinct(StringComparer.Ordinal).Count() == Entries.Count();
}

public record ObservedInstanceEntry(
    string RecordId,
    string? Name,
    int? InstanceId,
    int? DifficultyId,
    string? Difficulty,
    DateTimeOffset? EnteredAtServer,
    DateTimeOffset? EnteredAtUtc)
{
    static readonly DateTimeOffset _latestEntry = DateTimeOffset.MaxValue.AddHours(-1);

    // Earlier exports recorded party and raid entries without distinguishing them.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Raid { get; init; }

    public DateTimeOffset EntryInstant() => (EnteredAtServer ?? EnteredAtUtc)?.ToUniversalTime() ?? default;

    internal bool IsValid() => !string.IsNullOrWhiteSpace(RecordId) && RecordId.Length <= 128 &&
        Name is null or { Length: > 0 and <= 96 } && Difficulty is null or { Length: > 0 and <= 64 } &&
        InstanceId is null or > 0 && DifficultyId is null or > 0 &&
        EntryInstant() > DateTimeOffset.UnixEpoch && EntryInstant() <= _latestEntry;
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("instance-entries-observed")]
public record InstanceEntriesObserved(
    WorkspaceId WorkspaceId,
    AccountAlias AccountAlias,
    ImportBatchId ImportBatchId,
    SourceName Source,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedInstanceEntry> Entries);
