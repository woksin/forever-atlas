using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Farming.Routes;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Farming.Sessions.Starting;

[Command]
public record StartFarmSession(WorkspaceId WorkspaceId, CharacterId? CharacterId, FarmRouteId? RouteId)
{
    public Result<WorkspaceSelection, ValidationResult> Provide([LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        CharacterId is null || WorkspaceContents.OwnsCharacter(workspace, CharacterId)
            ? new WorkspaceSelection()
            : ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);

    // The events are addressed explicitly: the command also names a workspace and a character identity.
    public (FarmSessionId, IEnumerable<EventForEventSourceId>) Handle(WorkspaceSelection selection, [GeneratedValue] FarmSessionId id) =>
        (id, [new(id, new FarmSessionStarted(WorkspaceId, CharacterId, RouteId, FarmSessionSource.Manual, null))]);

    public sealed record WorkspaceSelection;
}

public class StartFarmSessionValidator : CommandValidator<StartFarmSession>
{
    public StartFarmSessionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor<FarmRouteId?>(command => command.RouteId)
            .Must(routeId => routeId is null || FarmRouteCatalog.Find(routeId) is not null)
            .WithMessage("The route is not in the catalog.");
    }
}

/// <summary>
/// A session began. When it began is the event's occurred time, which an import sets to the reported start.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("farm-session-started")]
public record FarmSessionStarted(
    WorkspaceId WorkspaceId,
    CharacterId? CharacterId,
    FarmRouteId? RouteId,
    FarmSessionSource Source,
    string? SourceSessionKey,
    bool IsSample = false);
