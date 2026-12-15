using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Characters.PlannedAlts.Shelf;
using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Professions;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.PlannedAlts.Revising;

[Command]
public record RevisePlannedAlt(
    WorkspaceId WorkspaceId, PlannedAltId PlanId, IntendedClass Class, IntendedRace Race, CharacterFaction Faction, IntendedRealm Realm,
    PlannedAltPurpose Purpose, ProfessionKey? FirstProfession, ProfessionKey? SecondProfession,
    [property: NotAudited] AltNameIdea? NameIdea, [property: NotAudited] AltPlanNote? Note) : ICanProvideEventSourceId, IDescribePlannedAlt
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<PlannedAltRevised, ValidationResult> Handle(WorkspaceContents? workspace, PlannedAltBook? plans)
    {
        if (!AltPlanRules.Active(workspace, WorkspaceId))
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (plans?.Find(PlanId) is null)
            return ValidationResult.Error("Choose an existing alt plan.", [nameof(PlanId)]);

        return new PlannedAltRevised(WorkspaceId, PlanId, this.Intent());
    }
}

public class RevisePlannedAltValidator : CommandValidator<RevisePlannedAlt>
{
    public RevisePlannedAltValidator()
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose an active workspace.");
        RuleFor<PlannedAltId?>(c => c.PlanId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose an existing alt plan.");
        this.RequireIntent();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("planned-alt-revised")]
public record PlannedAltRevised(WorkspaceId WorkspaceId, PlannedAltId PlanId, PlannedAltIntent Intent);
