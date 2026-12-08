using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Routes.SavingAuthored;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Farming.Routes.History;

static class FarmRouteUndo
{
    /// <summary>
    /// Decides the undo of one current version change against the routes as they are: the earlier version becomes
    /// current again when the route's current version is still the one the change left and the earlier version is
    /// still among the route's versions.
    /// </summary>
    /// <param name="change">The change to undo.</param>
    /// <param name="book">The authored routes of the workspace as they are.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal static (object? Compensation, UndoProblem? Problem) Decide(FarmRouteVersionEntry change, AuthoredFarmRouteBook? book)
    {
        var routeId = FarmRouteId.ToAuthoredGuid(change.RouteId);
        return book?.Find(routeId) is { } route && route.CurrentVersionId == change.After?.Value &&
            (change.Before is not { } before || route.Versions.Any(version => version.Id == before.Value))
            ? (new FarmRouteCurrentVersionRestored(routeId, change.Before?.Value), null)
            : (null, UndoProblem.StateChanged);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the authored routes of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoFarmRouteHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<FarmRouteHistory> Handle([LookUpBy(nameof(WorkspaceSource))] FarmRouteHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoFarmRouteBook(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<AuthoredFarmRouteBook> Handle([LookUpBy(nameof(WorkspaceSource))] AuthoredFarmRouteBook? routes) => UndoReadProtection.Snapshot(routes);
}
