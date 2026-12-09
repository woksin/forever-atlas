using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.Targets.Clearing;

[Command]
public record ClearGearTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, GearSlot Slot, ItemKey ItemId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<GearTargetCleared, ValidationResult> Handle(WorkspaceContents? workspace, GearTargetList? list)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        var itemId = ItemId?.Value ?? 0;
        var slot = Slot.Value;
        return list?.Targets.Contains(new GearTarget(CharacterId, slot, itemId)) == true
            ? new GearTargetCleared(CharacterId, slot, itemId)
            : ValidationResult.Error("That gear target is no longer in this workspace.", [nameof(ItemId)]);
    }
}

public class ClearGearTargetValidator : CommandValidator<ClearGearTarget>
{
    public ClearGearTargetValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Slot == null ? 0 : command.Slot.Value)
            .Must(GearTarget.IsEquipmentSlot)
            .OverridePropertyName(nameof(ClearGearTarget.Slot));
        RuleFor(command => (command.ItemId == null ? (int?)null : command.ItemId.Value) ?? 0)
            .GreaterThan(0)
            .OverridePropertyName(nameof(ClearGearTarget.ItemId));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gear-target-cleared")]
public record GearTargetCleared(CharacterId CharacterId, int Slot, int ItemId);
