using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>
/// The saved-instance list as the client reported it. A row with no reset instant is a lockout whose reset
/// the client did not expose; it is never given an inferred time.
/// </summary>
public record ExportedLockouts(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedLockout>? Instances);

/// <summary>
/// One saved instance. <paramref name="ResetsAt" /> is an absolute instant (the addon adds the client's
/// seconds-remaining to its observation time). The client gives no instance id, so the name is the identity.
/// </summary>
public record ObservedLockout(string Name, int? DifficultyId, string? Difficulty, bool Locked, bool? Extended, bool? Raid, DateTimeOffset? ResetsAt);

[OwnedBy(EventOwnership.ViaSource)]
[EventType("lockouts-observed")]
public record LockoutsObserved(
    ImportBatchId ImportBatchId,
    SourceName Source,
    SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    IEnumerable<ObservedLockout> Instances);
