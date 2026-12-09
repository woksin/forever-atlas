using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Positive evidence visible to the observing character; in-game ownership scope is unknown.</summary>
public record ExportedMountJournal(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt,
    int[] OwnedMountJournalIds)
{
    internal const int MaximumIds = 512;

    internal bool IsPositiveSnapshot() => Completeness == SectionCompleteness.Partial && ObservedAt.HasValue &&
        OwnedMountJournalIds is { Length: > 0 and <= MaximumIds } ids && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Length;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("mount-journal-observed")]
public record MountJournalObserved(ImportBatchId ImportBatchId, ExportedMountJournal Snapshot);
