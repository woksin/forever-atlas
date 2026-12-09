using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Tree.Completing;

/// <summary>
/// Marks a goal done, or open again, on the player's word. It is the only way a manual goal completes, and it is
/// kept apart from what observations show: a marked goal reads "marked done", not "observed reached".
/// </summary>
[Command]
public record MarkAccountGoalCompletion(WorkspaceId WorkspaceId, AccountGoalId GoalId, bool Completed) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<IEnumerable<AccountGoalCompletionMarked>, ValidationResult> Handle(GoalTree? tree)
    {
        if (tree?.Find(GoalId) is not { } goal) return ValidationResult.Error("Choose a goal in this workspace.", [nameof(GoalId)]);

        // Repeating the current mark is accepted and records nothing.
        return Result<IEnumerable<AccountGoalCompletionMarked>, ValidationResult>.Success(
            (goal.MarkedDoneAt is not null) == Completed ? [] : [new(GoalId, Completed)]);
    }
}

public class MarkAccountGoalCompletionValidator : CommandValidator<MarkAccountGoalCompletion>
{
    public MarkAccountGoalCompletionValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GoalId).NotNull().NotEqual(AccountGoalId.NotSet);
    }
}

/// <summary>
/// The player marked a goal done (true) or took the mark back (false). It is a statement, not an observation.
/// </summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("account-goal-completion-marked")]
public record AccountGoalCompletionMarked(AccountGoalId GoalId, bool Completed);
