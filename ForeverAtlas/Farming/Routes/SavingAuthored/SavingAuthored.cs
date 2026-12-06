using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Farming.Routes.ListingAuthored;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Farming.Routes.SavingAuthored;

[Command]
public record SaveFarmRouteVersion(WorkspaceId WorkspaceId, Guid RouteId, Guid VersionId, Guid? ExpectedCurrentVersionId,
    [property: NotAudited] FarmRouteDefinition Definition) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<FarmRouteVersionSaved, ValidationResult> Provide(WorkspaceContents? workspace, AuthoredFarmRouteBook? book) =>
        Decide(workspace, book);

    public FarmRouteVersionSaved Handle(FarmRouteVersionSaved saved) => saved;

    internal Result<FarmRouteVersionSaved, ValidationResult> Decide(WorkspaceContents? workspace, AuthoredFarmRouteBook? book)
    {
        if (workspace is not { IsDeleted: false, IsDemo: false } || workspace.Id != WorkspaceId)
            return ValidationResult.Error("Choose an active non-demo workspace.", [nameof(WorkspaceId)]);
        if (RouteId == Guid.Empty || VersionId == Guid.Empty || Definition?.IsValid() != true)
            return ValidationResult.Error("Enter bounded route details, including a build, start, end and at least one zone or waypoint.", [nameof(Definition)]);
        var route = book?.Find(RouteId);
        if (route?.CurrentVersionId != ExpectedCurrentVersionId || book?.HasVersion(VersionId) == true)
            return ValidationResult.Error("This route changed. Reopen it before saving a version.", [nameof(RouteId)]);
        if (route is null && book?.Routes.Length >= AuthoredFarmRouteBook.MaximumRoutes)
            return ValidationResult.Error("This workspace has reached its farm route limit.", [nameof(RouteId)]);
        if (book?.Routes.Sum(existing => existing.Versions.Length) >= AuthoredFarmRouteBook.MaximumTotalVersions)
            return ValidationResult.Error("This workspace has reached its farm route version limit.", [nameof(RouteId)]);
        if (route?.Versions.Length >= AuthoredFarmRoute.MaximumVersions)
            return ValidationResult.Error("This route has reached its version limit. Save a new route instead.", [nameof(RouteId)]);
        return new FarmRouteVersionSaved(RouteId, new(VersionId, Definition.Normalized()), ExpectedCurrentVersionId);
    }
}

[EventType("farm-route-version-saved")]
public record FarmRouteVersionSaved(Guid RouteId, FarmRouteVersion Version, Guid? PreviousVersionId);

[EventType("farm-route-current-version-restored")]
public record FarmRouteCurrentVersionRestored(Guid RouteId, Guid? VersionId);

[EventType("farm-route-history-restored")]
public record FarmRouteHistoryRestored(AuthoredFarmRoute Route);
