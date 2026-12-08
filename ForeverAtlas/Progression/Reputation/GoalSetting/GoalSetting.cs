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

namespace ForeverAtlas.Progression.Reputation.GoalSetting;

[Command]
public record SetReputationGoal(WorkspaceId WorkspaceId, CharacterId CharacterId, FactionKey Faction, ReputationStanding Target) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<ReputationGoalSet, ValidationResult> Handle(
        CharacterDetail? character, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        character is { RetiredAt: null } && character.WorkspaceId == WorkspaceId && WorkspaceContents.OwnsCharacter(workspace, CharacterId)
            ? Event()
            : ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);

    internal ReputationGoalSet Event() => new(Faction, Target);
}

public class SetReputationGoalValidator : CommandValidator<SetReputationGoal>
{
    public SetReputationGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor<FactionKey>(command => command.Faction).NotNull().Must(faction => faction is null || faction.Value > 0).WithMessage("A faction id is a positive number.");
        RuleFor(command => command.Target).IsInEnum().NotEqual(ReputationStanding.Unknown);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("reputation-goal-set")]
public record ReputationGoalSet(FactionKey Faction, ReputationStanding Target);
