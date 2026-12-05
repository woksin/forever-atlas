using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;

namespace ForeverAtlas.Progression.Gear.GoalSetting;

/// <summary>
/// Sets the upgrade goal for one equipment slot. A character has at most one open goal per slot; a new one supersedes it.
/// </summary>
[Command]
public record SetGearUpgradeGoal(CharacterId CharacterId, int Slot, ItemKey Item, string? PathKey)
{
    public GearUpgradeGoalSet Handle() => new(Slot, Item, string.IsNullOrWhiteSpace(PathKey) ? null : PathKey);
}

public class SetGearUpgradeGoalValidator : CommandValidator<SetGearUpgradeGoal>
{
    public SetGearUpgradeGoalValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Item).NotNull();
        RuleFor(command => command)
            .Must(command => command.Item is null || (FixtureCatalog.Item(command.Item.Value) is { } item && FixtureCatalog.SlotsFor(item.SlotType).Contains(command.Slot)))
            .WithMessage("The item is not in the active catalog or does not fit that slot.");
        RuleFor(command => command)
            .Must(command => command.Item is null || string.IsNullOrWhiteSpace(command.PathKey) ||
                FixtureCatalog.SourcesFor(command.Item.Value).Any(source => source.PathKey == command.PathKey))
            .WithMessage("The acquisition path does not belong to that item.");
    }
}

[EventType("gear-upgrade-goal-set")]
public record GearUpgradeGoalSet(int Slot, ItemKey Item, string? PathKey);
