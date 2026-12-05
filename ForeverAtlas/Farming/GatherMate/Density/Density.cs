using ForeverAtlas.Farming.GatherMate.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.GatherMate.Density;

[ReadModel]
public record GatherMateDensity
{
    public required WorkspaceId Id { get; init; }

    public required GatherMateZoneSnapshot Snapshot { get; init; }

    public static ISubject<IEnumerable<GatherMateDensity>> GatherMateDensityForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<GatherMateDensity>(density => density.Id == workspaceId);

    public static GatherMateDensity Reduce(GatherMateNodesImported imported, GatherMateDensity? current, EventContext context) => new()
    {
        Id = new(Guid.Parse(context.EventSourceId.Value)),
        Snapshot = new(imported.Fingerprint, context.Occurred,
            [.. imported.Nodes.GroupBy(node => node.MapId).OrderBy(zone => zone.Key).Select(CountNodes)])
    };

    public static GatherMateDensity? Reduce(WorkspaceDeleted deleted, GatherMateDensity? current) => null;

    static GatherMateZone CountNodes(IGrouping<int, GatherMateNode> zone) => new(zone.Key, zone.Count(),
        [.. zone.GroupBy(node => (node.Category, node.NodeTypeId))
            .OrderBy(type => type.Key.Category, StringComparer.Ordinal).ThenBy(type => type.Key.NodeTypeId)
            .Select(type => new GatherMateNodeCount(type.Key.Category, type.Key.NodeTypeId, type.Count()))]);
}

public record GatherMateZoneSnapshot(string Fingerprint, DateTimeOffset ImportedAt, GatherMateZone[] Zones);

public record GatherMateZone(int MapId, int Count, GatherMateNodeCount[] NodeTypes);

public record GatherMateNodeCount(string Category, int NodeTypeId, int Count);
