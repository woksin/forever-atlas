using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Tree.Renaming;

/// <summary>
/// Gives a goal another name. Nothing else about the goal changes.
/// </summary>
[Command]
public record RenameAccountGoal(WorkspaceId WorkspaceId, AccountGoalId GoalId, AccountGoalName Name) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<AccountGoalRenamed>, ValidationResult> Handle(GoalTree? tree)
    {
        if (tree?.Find(GoalId) is not { } goal) return ValidationResult.Error("Choose a goal in this workspace.", [nameof(GoalId)]);

        // Repeating the current name is accepted and records nothing.
        var name = Name.Value.Trim();
        return Result<IEnumerable<AccountGoalRenamed>, ValidationResult>.Success(goal.Name == name ? [] : [new(GoalId, name)]);
    }
}

public class RenameAccountGoalValidator : CommandValidator<RenameAccountGoal>
{
    public RenameAccountGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GoalId).NotNull().NotEqual(AccountGoalId.NotSet);
        RuleFor(command => command.Name == null ? null : command.Name.Value)
            .NotEmpty().MaximumLength(GoalTree.MaximumNameLength)
            .OverridePropertyName(nameof(RenameAccountGoal.Name));
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("account-goal-renamed")]
public record AccountGoalRenamed(AccountGoalId GoalId, string Name);
