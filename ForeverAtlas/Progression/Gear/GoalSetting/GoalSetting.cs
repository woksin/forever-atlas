using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace;
using ForeverAtlas.Accounts.Import;
using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.GoalSetting;

/// <summary>
/// Sets the upgrade goal for one equipment slot. A character has at most one open goal per slot; a new one supersedes it.
/// </summary>
[Command]
public record SetGearUpgradeGoal(WorkspaceId WorkspaceId, CharacterId CharacterId, GearSlot Slot, ItemKey Item, AcquisitionPathKey? PathKey) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<GearUpgradeGoalSet, ValidationResult> Handle(
        CharacterDetail? character, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        character is { RetiredAt: null } && character.WorkspaceId == WorkspaceId && WorkspaceContents.OwnsCharacter(workspace, CharacterId)
            ? Event()
            : ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);

    internal GearUpgradeGoalSet Event() => new(Slot.Value, Item, string.IsNullOrWhiteSpace(PathKey?.Value) ? null : PathKey?.Value);
}

public class SetGearUpgradeGoalValidator : CommandValidator<SetGearUpgradeGoal>
{
    public SetGearUpgradeGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Item).NotNull();
        RuleFor(command => command)
            .Must(command => command.Item is null || (FixtureCatalog.Item(command.Item.Value) is { } item && FixtureCatalog.SlotsFor(item.SlotType).Contains(command.Slot?.Value ?? 0)))
            .WithMessage("The item is not in the active catalog or does not fit that slot.");
        RuleFor(command => command)
            .Must(command => command.Item is null || string.IsNullOrWhiteSpace(command.PathKey?.Value) ||
                FixtureCatalog.SourcesFor(command.Item.Value).Any(source => source.PathKey == command.PathKey?.Value))
            .WithMessage("The acquisition path does not belong to that item.");
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gear-upgrade-goal-set")]
public record GearUpgradeGoalSet(int Slot, ItemKey Item, string? PathKey);
