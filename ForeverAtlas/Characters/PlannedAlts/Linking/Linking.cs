using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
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

    public Result<PlannedAltLinkedToCharacter, ValidationResult> Handle(WorkspaceContents? workspace, PlannedAltBook? plans,
        [LookUpBy(nameof(CharacterId))] CharacterDetail? character)
    {
        if (!AltPlanRules.Active(workspace, WorkspaceId))
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);
        if (plans?.Find(PlanId) is not { CharacterId: null })
            return ValidationResult.Error("Choose an unlinked alt plan.", [nameof(PlanId)]);
        if (!CanLinkCharacter(character, workspace))
            return ValidationResult.Error("Choose an observed character in this workspace.", [nameof(CharacterId)]);
        if (plans?.Entries.Any(plan => plan.CharacterId == CharacterId) is true)
            return ValidationResult.Error("This character is already linked to a plan.", [nameof(CharacterId)]);

        return new PlannedAltLinkedToCharacter(WorkspaceId, PlanId, CharacterId);
    }

    bool CanLinkCharacter(CharacterDetail? character, WorkspaceContents? workspace) =>
        character?.Id == CharacterId && CharacterRosterIntent.CanEdit(WorkspaceId, CharacterId, character, workspace);
}

public class LinkPlannedAltValidator : CommandValidator<LinkPlannedAlt>
{
    public LinkPlannedAltValidator()
    {
        RuleFor<WorkspaceId?>(c => c.WorkspaceId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose an active workspace.");
        RuleFor<PlannedAltId?>(c => c.PlanId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose an unlinked alt plan.");
        RuleFor<CharacterId?>(c => c.CharacterId).Must(id => id is { Value: var value } && value != Guid.Empty).WithMessage("Choose an observed character in this workspace.");
    }
}

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("planned-alt-linked-to-character")]
public record PlannedAltLinkedToCharacter(WorkspaceId WorkspaceId, PlannedAltId PlanId, CharacterId CharacterId);
