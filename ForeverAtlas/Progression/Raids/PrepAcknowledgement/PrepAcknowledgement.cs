using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Raids.Plans;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Raids.PrepAcknowledgement;

/// <summary>
/// Records the user's own statement about one prep checklist line for one character of a plan. It never replaces an observation:
/// where the app observed the state, both are shown.
/// </summary>
[Command]
public record AcknowledgePrepItem(RaidPlanId RaidPlanId, CharacterId CharacterId, PrepChecklistItemKey ItemKey, PrepAcknowledgementState State)
{
    public Result<PrepChecklistItemAcknowledged, ValidationResult> Handle(RaidPlan? plan)
    {
        if (plan is null)
        {
            return ValidationResult.Error("The raid plan does not exist.", [nameof(RaidPlanId)]);
        }

        if (!plan.Characters.Contains(CharacterId))
        {
            return ValidationResult.Error("The character is not part of this raid plan.", [nameof(CharacterId)]);
        }

        var itemKey = ItemKey?.Value;
        if (itemKey is null || !FixtureCatalog.PrepTemplates.Any(item => item.Content == plan.Content && item.Key == itemKey))
        {
            return ValidationResult.Error("The checklist line does not belong to the content of this plan.", [nameof(ItemKey)]);
        }

        return new PrepChecklistItemAcknowledged(CharacterId, itemKey, State);
    }
}

public class AcknowledgePrepItemValidator : CommandValidator<AcknowledgePrepItem>
{
    public AcknowledgePrepItemValidator()
    {
        RuleFor(command => command.RaidPlanId).NotNull().NotEqual(RaidPlanId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.ItemKey == null ? null : command.ItemKey.Value)
            .NotEmpty().MaximumLength(80)
            .OverridePropertyName(nameof(AcknowledgePrepItem.ItemKey));
        RuleFor(command => command.State).IsInEnum();
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("prep-checklist-item-acknowledged")]
public record PrepChecklistItemAcknowledged(CharacterId CharacterId, string ItemKey, PrepAcknowledgementState State);
