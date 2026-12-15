using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using FluentValidation;
using ForeverAtlas.Characters.PlannedAlts.Shelf;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.PlannedAlts.Removing;

[Command]
public record RemovePlannedAlt(WorkspaceId WorkspaceId, PlannedAltId PlanId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public PlannedAltRemoved Handle() => new(WorkspaceId, PlanId);
}

public class RemovePlannedAltValidator : CommandValidator<RemovePlannedAlt>
{
    public RemovePlannedAltValidator(WorkspaceContents? workspace, PlannedAltBook? plans)
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => AltPlanRules.Active(workspace, id)).WithMessage("Choose an active workspace.");
        RuleFor<PlannedAltId?>(c => c.PlanId).Must(id => AltPlanRules.Exists(plans, id)).WithMessage("Choose an existing alt plan.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("planned-alt-removed")]
public record PlannedAltRemoved(WorkspaceId WorkspaceId, PlannedAltId PlanId);
