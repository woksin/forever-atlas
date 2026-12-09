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

namespace ForeverAtlas.Progression.Reputation.GoalClosing;

[Command]
public record CloseReputationGoal(WorkspaceId WorkspaceId, CharacterId CharacterId, FactionKey Faction) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => CharacterId is null ? EventSourceId.Unspecified : CharacterId;

    public Result<ReputationGoalClosed, ValidationResult> Handle(
        CharacterDetail? character, [LookUpBy(nameof(WorkspaceId))] WorkspaceContents? workspace) =>
        character is { RetiredAt: null } && character.WorkspaceId == WorkspaceId && WorkspaceContents.OwnsCharacter(workspace, CharacterId)
            ? Event()
            : ValidationResult.Error("Character not found in this workspace.", [nameof(CharacterId)]);

    internal ReputationGoalClosed Event() => new(Faction);
}

public class CloseReputationGoalValidator : CommandValidator<CloseReputationGoal>
{
    public CloseReputationGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.CharacterId).NotNull().NotEqual(CharacterId.NotSet);
        RuleFor(command => command.Faction).NotNull();
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("reputation-goal-closed")]
public record ReputationGoalClosed(FactionKey Faction);
