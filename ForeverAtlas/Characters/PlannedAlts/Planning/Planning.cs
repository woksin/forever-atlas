using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using FluentValidation;
using ForeverAtlas.Onboarding.Setup.Mapping;
using ForeverAtlas.Professions;
using ForeverAtlas.Security;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Characters.PlannedAlts.Planning;

[Command]
public record PlanAlt(
    WorkspaceId WorkspaceId, IntendedClass Class, IntendedRace Race, CharacterFaction Faction, IntendedRealm Realm,
    PlannedAltPurpose Purpose, ProfessionKey? FirstProfession, ProfessionKey? SecondProfession,
    [property: NotAudited] AltNameIdea? NameIdea, [property: NotAudited] AltPlanNote? Note) : ICanProvideEventSourceId, IDescribePlannedAlt
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<AltPlanned, ValidationResult> Handle(WorkspaceContents? workspace) =>
        !AltPlanRules.Active(workspace, WorkspaceId)
            ? ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)])
            : new AltPlanned(WorkspaceId, new(Guid.NewGuid()), this.Intent());
}

public class PlanAltValidator : CommandValidator<PlanAlt>
{
    public PlanAltValidator()
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose an active workspace.");
        this.RequireIntent();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("alt-planned")]
public record AltPlanned(WorkspaceId WorkspaceId, PlannedAltId PlanId, PlannedAltIntent Intent);
