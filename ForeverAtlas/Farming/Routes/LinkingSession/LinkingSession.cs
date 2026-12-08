using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Farming.Sessions.Journal;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Routes.LinkingSession;

[Command]
public record LinkFarmSessionToRoute(WorkspaceId WorkspaceId, FarmSessionId SessionId, FarmRouteVersionId? RouteVersionId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => SessionId is null ? EventSourceId.Unspecified : SessionId;

    public Result<IEnumerable<FarmSessionRouteVersionLinked>, ValidationResult> Provide(FarmSession? session,
        [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace, [LookUpBy(nameof(WorkspaceId))] AuthoredFarmRouteBook? routes)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId ||
            session is not { IsSample: false, CharacterId: { } owner } || session.Id != SessionId || session.WorkspaceId != WorkspaceId || !workspace.CharacterIds.Contains(owner.Value))
            return ValidationResult.Error("Choose a non-sample session for a character in this workspace.", [nameof(SessionId)]);
        var routeVersionId = RouteVersionId?.Value;
        if (routeVersionId is { } id && session.AuthoredRouteVersionId != id && routes?.Routes.Any(route => route.CurrentVersionId is not null &&
            route.Versions.Any(version => version.Id == id)) != true)
            return ValidationResult.Error("Choose a saved route version in this workspace.", [nameof(RouteVersionId)]);
        return Result<IEnumerable<FarmSessionRouteVersionLinked>, ValidationResult>.Success(
            session.AuthoredRouteVersionId == routeVersionId ? [] : [new FarmSessionRouteVersionLinked(routeVersionId)]);
    }

    public IEnumerable<FarmSessionRouteVersionLinked> Handle(IEnumerable<FarmSessionRouteVersionLinked> links) => links;
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("farm-session-route-version-linked")]
public record FarmSessionRouteVersionLinked(Guid? RouteVersionId);
