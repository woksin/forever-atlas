using System.Text.Json.Serialization;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Positive client observations scoped to the character that reported them, not an ownership statement.</summary>
public record ExportedCollectionIds(
    [property: JsonConverter(typeof(JsonStringEnumConverter<SectionCompleteness>))] SectionCompleteness Completeness,
    DateTimeOffset? ObservedAt, int[] Ids)
{
    public const int MaximumIds = 512;

    internal bool IsValid() => Completeness == SectionCompleteness.Partial && ObservedAt > DateTimeOffset.UnixEpoch &&
        Ids is { Length: > 0 and <= MaximumIds } ids && ids.All(id => id > 0) && ids.Distinct().Count() == ids.Length;

    internal static bool FromSupportedSource(SourceName source) => source.Value is "forever-atlas-addon" or AccountExport.WorkspaceSnapshotSource;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("character-collections-observed")]
public record CharacterCollectionsObserved(ImportBatchId ImportBatchId, ExportedCollectionIds? Companions, ExportedCollectionIds? Titles, ExportedCollectionIds? Toys);
