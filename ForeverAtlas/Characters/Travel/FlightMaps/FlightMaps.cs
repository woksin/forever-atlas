using System.Reactive.Linq;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Characters.Roster.Directory;
using ForeverAtlas.Farming.Places;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Characters.Travel.FlightMaps;

[ReadModel]
public record CharacterFlightMaps(CharacterId Id, WorkspaceId WorkspaceId, ExportedFlightMap[] Maps)
{
    public static CharacterFlightMaps? Reduce(WorkspaceItemRemoved removed, CharacterFlightMaps? current) => null;
    public static CharacterFlightMaps? Reduce(CharacterRemovedWithWorkspace removed, CharacterFlightMaps? current) => null;

    public static CharacterFlightMaps Reduce(CharacterFlightMapObserved observed, CharacterFlightMaps? current, EventContext context)
    {
        var row = observed.Reading;
        var maps = current?.Maps ?? [];
        if (maps.Any(map => map.Zone == row.Zone && map.ObservedAt >= row.ObservedAt)) return current!;

        var latest = maps.Where(map => map.Zone != row.Zone).Append(row)
            .OrderByDescending(map => map.ObservedAt).ThenBy(map => map.Zone, StringComparer.Ordinal).Take(ExportedFlightMap.MaximumZones);
        return new(new(Guid.Parse(context.EventSourceId.Value)), observed.WorkspaceId, [.. latest]);
    }
}

public record FlightMapAlt(CharacterId CharacterId, string Name, ExportedFlightMap? Reading);

[ReadModel]
public record FlightMapCoverage(string[] Zones, PlaceZone? Zone, FlightMapAlt[] Alts)
{
    public static ISubject<FlightMapCoverage> FlightMapsInWorkspace(WorkspaceId workspaceId, PlaceZone? zone, IReadModels models) =>
        models.Observe<CharacterDirectoryEntry>(row => row.WorkspaceId == workspaceId && row.RetiredAt == null)
            .CombineLatest(LinkedObservations.ObserveInWorkspace(workspaceId, models,
                models.Observe<CharacterFlightMaps>(row => row.WorkspaceId == workspaceId), row => row.Id, Combine),
                (roster, evidence) => Present(roster, evidence, zone?.Value))
            .AsLiveQuery();

    static CharacterFlightMaps? Combine(CharacterId id, CharacterFlightMaps[] rows) => rows.FirstOrDefault() is { } first ? first with
    {
        Id = id,
        Maps = [.. rows.SelectMany(row => row.Maps).OrderByDescending(map => map.ObservedAt).DistinctBy(map => map.Zone, StringComparer.Ordinal)]
    } : null;

    static FlightMapCoverage Present(IEnumerable<CharacterDirectoryEntry> roster, IEnumerable<CharacterFlightMaps> evidence, string? zone)
    {
        var active = roster.OrderBy(character => character.Name.Value, StringComparer.OrdinalIgnoreCase).ThenBy(character => character.Id.Value).ToArray();
        var activeIds = active.Select(character => character.Id).ToHashSet();
        var maps = evidence.Where(row => activeIds.Contains(row.Id)).ToArray();
        var zones = maps.SelectMany(row => row.Maps.Select(map => map.Zone)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();
        var selected = zone is not null && zones.Contains(zone, StringComparer.Ordinal) ? zone : zones.FirstOrDefault();
        if (selected is null) return new(zones, null, []);

        var readings = maps.ToDictionary(row => row.Id, row => row.Maps.FirstOrDefault(map => map.Zone == selected));
        return new(zones, new PlaceZone(selected), [.. active.Select(character => new FlightMapAlt(character.Id, character.Name.Value, readings.GetValueOrDefault(character.Id)))]);
    }
}
