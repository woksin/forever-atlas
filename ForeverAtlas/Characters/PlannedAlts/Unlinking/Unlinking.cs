using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Characters.PlannedAlts.Shelf;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.PlannedAlts.Unlinking;

[Command]
public record UnlinkPlannedAlt(WorkspaceId WorkspaceId, PlannedAltId PlanId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<PlannedAltUnlinked, ValidationResult> Handle(WorkspaceContents? workspace, PlannedAltBook? plans)
    {
        if (!AltPlanRules.Active(workspace, WorkspaceId))
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (plans?.Find(PlanId)?.CharacterId is null)
            return ValidationResult.Error("Choose a linked alt plan.", [nameof(PlanId)]);

        return new PlannedAltUnlinked(WorkspaceId, PlanId);
    }
}

public class UnlinkPlannedAltValidator : CommandValidator<UnlinkPlannedAlt>
{
    public UnlinkPlannedAltValidator()
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose an active workspace.");
        RuleFor<PlannedAltId?>(c => c.PlanId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose a linked alt plan.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("planned-alt-unlinked")]
public record PlannedAltUnlinked(WorkspaceId WorkspaceId, PlannedAltId PlanId);
