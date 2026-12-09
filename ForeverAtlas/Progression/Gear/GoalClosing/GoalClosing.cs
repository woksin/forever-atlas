using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.GoalClosing;

/// <summary>
/// Closes the open goal of a slot. Closing as acquired is the user's statement; observed ownership is shown separately.
/// </summary>
[Command]
public record CloseGearUpgradeGoal(WorkspaceId WorkspaceId, CharacterId CharacterId, GearSlot Slot, GearGoalCloseReason Reason) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<GearUpgradeGoalClosed, ValidationResult> Handle(
        CharacterDetail? character, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        character is { RetiredAt: null } && character.WorkspaceId == WorkspaceId && WorkspaceContents.OwnsCharacter(workspace, CharacterId)
            ? Event()
            : ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);

    internal GearUpgradeGoalClosed Event() => new(Slot.Value, Reason);
}

public class CloseGearUpgradeGoalValidator : CommandValidator<CloseGearUpgradeGoal>
{
    public CloseGearUpgradeGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Slot == null ? 0 : command.Slot.Value)
            .InclusiveBetween(1, 19)
            .OverridePropertyName(nameof(CloseGearUpgradeGoal.Slot));
        RuleFor(command => command.Reason).IsInEnum().NotEqual(GearGoalCloseReason.Superseded);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gear-upgrade-goal-closed")]
public record GearUpgradeGoalClosed(int Slot, GearGoalCloseReason Reason);
