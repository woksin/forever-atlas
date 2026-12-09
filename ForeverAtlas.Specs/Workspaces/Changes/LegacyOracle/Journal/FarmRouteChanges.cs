// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Farming.Routes.LinkingSession;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Workspaces.Changes.Journal;

public record FarmRouteVersionChange(Guid RouteId, Guid? Before, Guid? After);

public record FarmSessionRouteChange(Guid? Before, Guid? After);

internal partial record StreamChanges
{
    const string FarmSessionRoutePart = "farm-session-route";

    public Guid? LinkedFarmRouteVersion { get; init; }

    internal static StreamChanges? Reduce(WorkspaceDeleted deleted, StreamChanges? current) => null;

    internal static StreamChanges Reduce(FarmRouteVersionSaved saved, StreamChanges? current, EventContext context) =>
        FarmRouteChanged(Start(current, context, new WorkspaceId(Guid.Parse(context.EventSourceId.Value))), context,
            new(saved.RouteId, saved.PreviousVersionId, saved.Version.Id), saved.Version.Definition.Name);

    internal static StreamChanges? Reduce(FarmRouteCurrentVersionRestored restored, StreamChanges? current, EventContext context) =>
        current is null ? null : FarmRouteChanged(current, context, new(restored.RouteId, null, restored.VersionId), null);

    internal static StreamChanges? Reduce(FarmSessionRouteVersionLinked linked, StreamChanges? current, EventContext context)
    {
        if (current?.WorkspaceId is null || current.FarmOwner is null || current.LinkedFarmRouteVersion == linked.RouteVersionId) return current;
        return (current with { LinkedFarmRouteVersion = linked.RouteVersionId }).Record(context,
            RecentChangeKind.FarmSessionRouteChanged, FarmSessionRoutePart, current.State, null, current.FarmOwner, null,
            farmSessionRoute: new(current.LinkedFarmRouteVersion, linked.RouteVersionId));
    }

    static StreamChanges FarmRouteChanged(StreamChanges current, EventContext context, FarmRouteVersionChange route, string? name) =>
        current.Record(context, RecentChangeKind.FarmRouteVersionChanged, $"farm-route:{route.RouteId:N}", current.State, name, null, null, farmRoute: route);
}
