using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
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

    public Result<PlannedAltRemoved, ValidationResult> Handle(WorkspaceContents? workspace, PlannedAltBook? plans)
    {
        if (!AltPlanRules.Active(workspace, WorkspaceId))
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (plans?.Find(PlanId) is null)
            return ValidationResult.Error("Choose an existing alt plan.", [nameof(PlanId)]);

        return new PlannedAltRemoved(WorkspaceId, PlanId);
    }
}

public class RemovePlannedAltValidator : CommandValidator<RemovePlannedAlt>
{
    public RemovePlannedAltValidator()
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose an active workspace.");
        RuleFor<PlannedAltId?>(c => c.PlanId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose an existing alt plan.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("planned-alt-removed")]
public record PlannedAltRemoved(WorkspaceId WorkspaceId, PlannedAltId PlanId);
