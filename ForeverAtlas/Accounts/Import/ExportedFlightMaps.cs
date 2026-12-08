using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Accounts.Import;

/// <summary>Positive node-name evidence from the map opened at a flight master in this zone.</summary>
public record ExportedFlightMap(string Zone, DateTimeOffset ObservedAt, string[] Nodes)
{
    internal const int MaximumZones = 64;
    internal const int MaximumNodes = 128;

    internal bool IsValid() => ExportedHearth.ValidClientText(Zone) && ObservedAt > DateTimeOffset.UnixEpoch &&
        Nodes is { Length: <= MaximumNodes } && Nodes.All(ExportedHearth.ValidClientText) &&
        Nodes.Distinct(StringComparer.Ordinal).Count() == Nodes.Length;

    internal static bool ValidCollection(ExportedFlightMap[]? maps) => maps is null ||
        (maps.Length <= MaximumZones && maps.All(map => map is not null && map.IsValid()) &&
            maps.Select(map => map.Zone).Distinct(StringComparer.Ordinal).Count() == maps.Length);
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("character-flight-map-observed")]
public record CharacterFlightMapObserved(WorkspaceId WorkspaceId, ImportBatchId ImportBatchId, ExportedFlightMap Reading);
