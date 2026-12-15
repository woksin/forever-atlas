using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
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

    public PlannedAltUnlinked Handle() => new(WorkspaceId, PlanId);
}

public class UnlinkPlannedAltValidator : CommandValidator<UnlinkPlannedAlt>
{
    public UnlinkPlannedAltValidator(WorkspaceContents? workspace, PlannedAltBook? plans)
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => AltPlanRules.Active(workspace, id)).WithMessage("Choose an active workspace.");
        RuleFor<PlannedAltId?>(c => c.PlanId).Must(id => plans?.Find(id)?.CharacterId is not null).WithMessage("Choose a linked alt plan.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("planned-alt-unlinked")]
public record PlannedAltUnlinked(WorkspaceId WorkspaceId, PlannedAltId PlanId);
