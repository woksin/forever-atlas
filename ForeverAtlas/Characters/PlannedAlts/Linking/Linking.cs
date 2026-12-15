using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using FluentValidation;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.PlannedAlts.Shelf;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;
using CharacterRosterIntent = ForeverAtlas.Characters.RosterPlan.RosterPlan;

namespace ForeverAtlas.Characters.PlannedAlts.Linking;

[Command]
public record LinkPlannedAlt(WorkspaceId WorkspaceId, PlannedAltId PlanId, CharacterId CharacterId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public PlannedAltLinkedToCharacter Handle() => new(WorkspaceId, PlanId, CharacterId);
}

public class LinkPlannedAltValidator : CommandValidator<LinkPlannedAlt>
{
    public LinkPlannedAltValidator(WorkspaceContents? workspace, PlannedAltBook? plans,
        [LookUpBy(nameof(LinkPlannedAlt.CharacterId))] CharacterDetail? character)
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => AltPlanRules.Active(workspace, id)).WithMessage("Choose an active workspace.");
        RuleFor<PlannedAltId?>(c => c.PlanId).Must(id => plans?.Find(id) is { CharacterId: null }).WithMessage("Choose an unlinked alt plan.");
        RuleFor<CharacterId?>(c => c.CharacterId).Cascade(CascadeMode.Stop)
            .Must((command, id) => id is not null && character?.Id == id &&
                CharacterRosterIntent.CanEdit(command.WorkspaceId, id, character, workspace))
            .WithMessage("Choose an observed character in this workspace.")
            .Must(id => plans?.Entries.All(plan => plan.CharacterId != id) == true)
            .WithMessage("This character is already linked to a plan.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("planned-alt-linked-to-character")]
public record PlannedAltLinkedToCharacter(WorkspaceId WorkspaceId, PlannedAltId PlanId, CharacterId CharacterId);
