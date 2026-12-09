using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.Targets.Setting;

[Command]
public record SetGearTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, GearSlot Slot, ItemKey ItemId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<GearTargetSet, ValidationResult> Handle(WorkspaceContents? workspace, GearTargetList? list,
        [LookUpBy(nameof(CharacterId))] CharacterDetail? character)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        if (character is not { RetiredAt: null } || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character from this workspace.", [nameof(CharacterId)]);

        var itemId = ItemId?.Value ?? 0;
        var slot = Slot.Value;
        var target = new GearTarget(CharacterId, slot, itemId);
        if (list?.IsFullFor(target) is true)
            return ValidationResult.Error($"Clear a gear target first. The board holds up to {GearTargetList.MaximumTargets} targets.", [nameof(ItemId)]);

        return new GearTargetSet(CharacterId, slot, itemId);
    }
}

public class SetGearTargetValidator : CommandValidator<SetGearTarget>
{
    public SetGearTargetValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Slot == null ? 0 : command.Slot.Value)
            .Must(GearTarget.IsEquipmentSlot)
            .OverridePropertyName(nameof(SetGearTarget.Slot));
        RuleFor(command => (command.ItemId == null ? (int?)null : command.ItemId.Value) ?? 0)
            .GreaterThan(0)
            .OverridePropertyName(nameof(SetGearTarget.ItemId));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gear-target-set")]
public record GearTargetSet(CharacterId CharacterId, int Slot, int ItemId);
