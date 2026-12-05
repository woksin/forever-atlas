using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Gear.Targets.Listing;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;

namespace ForeverAtlas.Progression.Gear.Targets.Clearing;

[Command]
public record ClearGearTarget(WorkspaceId WorkspaceId, CharacterId CharacterId, int Slot, int ItemId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<GearTargetCleared, ValidationResult> Handle(WorkspaceContents? workspace, GearTargetList? list)
    {
        if (workspace is not { IsDeleted: false })
            return ValidationResult.Error("Choose an active workspace.", [nameof(WorkspaceId)]);

        return list?.Targets.Contains(new GearTarget(CharacterId, Slot, ItemId)) == true
            ? new GearTargetCleared(CharacterId, Slot, ItemId)
            : ValidationResult.Error("That gear target is no longer in this workspace.", [nameof(ItemId)]);
    }
}

public class ClearGearTargetValidator : CommandValidator<ClearGearTarget>
{
    public ClearGearTargetValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Slot).Must(GearTarget.IsEquipmentSlot);
        RuleFor(command => command.ItemId).GreaterThan(0);
    }
}

[EventType("gear-target-cleared")]
public record GearTargetCleared(CharacterId CharacterId, int Slot, int ItemId);
