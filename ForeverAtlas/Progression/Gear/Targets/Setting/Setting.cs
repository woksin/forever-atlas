using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Chronicle.ReadModels;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Gear.Targets.Setting;

[Command]
public record SetGearTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, int Slot, int ItemId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<GearTargetSet, ValidationResult> Handle(WorkspaceContents? workspace, GearTargetList? list,
        [LookUpBy(nameof(CharacterId))] CharacterDetail? character)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        if (character is not { RetiredAt: null } || character.WorkspaceId != WorkspaceId)
            return ValidationResult.Error("Choose an active character from this workspace.", [nameof(CharacterId)]);

        var target = new GearTarget(CharacterId, Slot, ItemId);
        if (list?.IsFullFor(target) is true)
            return ValidationResult.Error($"Clear a gear target first. The board holds up to {GearTargetList.MaximumTargets} targets.", [nameof(ItemId)]);

        return new GearTargetSet(CharacterId, Slot, ItemId);
    }
}

public class SetGearTargetValidator : CommandValidator<SetGearTarget>
{
    public SetGearTargetValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Slot).Must(GearTarget.IsEquipmentSlot);
        RuleFor(command => command.ItemId).GreaterThan(0);
    }
}

[EventType("gear-target-set")]
public record GearTargetSet(CharacterId CharacterId, int Slot, int ItemId);
