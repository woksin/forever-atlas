using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Tree.Archiving;

/// <summary>
/// Takes a goal and its sub-goals out of the tree. It says nothing about whether the goal was reached.
/// </summary>
[Command]
public record ArchiveAccountGoal(WorkspaceId WorkspaceId, AccountGoalId GoalId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<AccountGoalArchived, ValidationResult> Handle(GoalTree? tree) =>
        tree?.Find(GoalId) is null
            ? ValidationResult.Error("Choose a goal in this workspace.", [nameof(GoalId)])
            : new AccountGoalArchived(GoalId);
}

public class ArchiveAccountGoalValidator : CommandValidator<ArchiveAccountGoal>
{
    public ArchiveAccountGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GoalId).NotNull().NotEqual(AccountGoalId.NotSet);
    }
}

/// <summary>
/// A goal was archived. Its sub-goals leave the tree with it, and other goals stop waiting on them.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("account-goal-archived")]
public record AccountGoalArchived(AccountGoalId GoalId);
