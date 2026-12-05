using ForeverAtlas.Accounts.Import;

namespace ForeverAtlas.Progression.Gear.GoalClosing;

/// <summary>
/// Closes the open goal of a slot. Closing as acquired is the user's statement; observed ownership is shown separately.
/// </summary>
[Command]
public record CloseGearUpgradeGoal(CharacterId CharacterId, int Slot, GearGoalCloseReason Reason)
{
    public GearUpgradeGoalClosed Handle() => new(Slot, Reason);
}

public class CloseGearUpgradeGoalValidator : CommandValidator<CloseGearUpgradeGoal>
{
    public CloseGearUpgradeGoalValidator()
    {
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Slot).InclusiveBetween(1, 19);
        RuleFor(command => command.Reason).IsInEnum().NotEqual(GearGoalCloseReason.Superseded);
    }
}

[EventType("gear-upgrade-goal-closed")]
public record GearUpgradeGoalClosed(int Slot, GearGoalCloseReason Reason);
