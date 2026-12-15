using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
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

    public PlannedAltRevised Handle() => new(WorkspaceId, PlanId, this.Intent());
}

public class RevisePlannedAltValidator : CommandValidator<RevisePlannedAlt>
{
    public RevisePlannedAltValidator(WorkspaceContents? workspace, PlannedAltBook? plans)
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => AltPlanRules.Active(workspace, id)).WithMessage("Choose an active workspace.");
        RuleFor<PlannedAltId?>(c => c.PlanId).Must(id => AltPlanRules.Exists(plans, id)).WithMessage("Choose an existing alt plan.");
        this.RequireIntent();
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("planned-alt-revised")]
public record PlannedAltRevised(WorkspaceId WorkspaceId, PlannedAltId PlanId, PlannedAltIntent Intent);
