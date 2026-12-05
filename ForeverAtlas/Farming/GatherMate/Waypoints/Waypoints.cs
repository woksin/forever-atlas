using ForeverAtlas.Farming.GatherMate.Importing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Farming.GatherMate.Waypoints;

[ReadModel]
public record GatherMateWaypoints
{
    public required WorkspaceId Id { get; init; }

    public required string Fingerprint { get; init; }

    public required DateTimeOffset ImportedAt { get; init; }

    public required GatherMateNode[] Nodes { get; init; }

    public static ISubject<IEnumerable<GatherMateWaypoints>> GatherMateWaypointsForWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<GatherMateWaypoints>(waypoints => waypoints.Id == workspaceId);

    public static GatherMateWaypoints Reduce(GatherMateNodesImported imported, GatherMateWaypoints? current, EventContext context) => new()
    {
        Id = new(Guid.Parse(context.EventSourceId.Value)),
        Fingerprint = imported.Fingerprint,
        ImportedAt = context.Occurred,
        Nodes = imported.Nodes
    };

    public static GatherMateWaypoints? Reduce(WorkspaceDeleted deleted, GatherMateWaypoints? current) => null;
}
