using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Tree.Linking;

/// <summary>
/// Places a goal in the tree: the goal it sits under (none makes it a root) and the goals it waits on.
/// The stated links replace the goal's earlier links.
/// </summary>
[Command]
public record LinkAccountGoal(
    WorkspaceId WorkspaceId,
    AccountGoalId GoalId,
    AccountGoalId? ParentId,
    IEnumerable<AccountGoalId>? DependsOn) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<AccountGoalLinked, ValidationResult> Handle(GoalTree? tree)
    {
        if (tree?.Find(GoalId) is null) return ValidationResult.Error("Choose a goal in this workspace.", [nameof(GoalId)]);

        var parent = ParentId is null || ParentId == AccountGoalId.NotSet ? null : ParentId;
        AccountGoalId[] dependsOn = [.. DependsOn ?? []];
        return tree.LinkProblem(GoalId, parent, dependsOn) is { } problem
            ? ValidationResult.Error(problem, [nameof(ParentId)])
            : new AccountGoalLinked(GoalId, parent, dependsOn);
    }
}

public class LinkAccountGoalValidator : CommandValidator<LinkAccountGoal>
{
    public LinkAccountGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GoalId).NotNull().NotEqual(AccountGoalId.NotSet);
    }
}

/// <summary>
/// A goal was given its place in the tree. A null parent makes it a root; the dependency list is complete, not a delta.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("account-goal-linked")]
public record AccountGoalLinked(AccountGoalId GoalId, AccountGoalId? ParentId, AccountGoalId[] DependsOn);
