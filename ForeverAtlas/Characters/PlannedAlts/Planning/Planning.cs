using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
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

    public AltPlanned Handle() => new(WorkspaceId, new(Guid.NewGuid()), this.Intent());
}

public class PlanAltValidator : CommandValidator<PlanAlt>
{
    public PlanAltValidator(WorkspaceContents? workspace)
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => AltPlanRules.Active(workspace, id)).WithMessage("Choose an active workspace.");
        this.RequireIntent();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("alt-planned")]
public record AltPlanned(WorkspaceId WorkspaceId, PlannedAltId PlanId, PlannedAltIntent Intent);
