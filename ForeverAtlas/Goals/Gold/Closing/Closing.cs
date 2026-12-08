using Cratis.Arc.Chronicle.Commands;
using Cratis.Arc.Validation;
using Cratis.Monads;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Gold.Closing;

/// <summary>
/// Stops tracking a gold goal. It says nothing about whether the goal was reached.
/// </summary>
[Command]
public record CloseGoldGoal(WorkspaceId WorkspaceId, GoldGoalId GoalId) : ICanProvideEventSourceId
{
    public EventSourceId GetEventSourceId() => WorkspaceId is null ? EventSourceId.Unspecified : WorkspaceId;

    public Result<GoldGoalClosed, ValidationResult> Handle(GoldGoalBook? book) =>
        book?.Find(GoalId) is null
            ? ValidationResult.Error("Choose an open gold goal.", [nameof(GoalId)])
            : new GoldGoalClosed(GoalId);
}

public class CloseGoldGoalValidator : CommandValidator<CloseGoldGoal>
{
    public CloseGoldGoalValidator()
    {
        RuleFor(command => command.WorkspaceId).NotNull().NotEqual(WorkspaceId.NotSet);
        RuleFor(command => command.GoalId).NotNull().NotEqual(GoldGoalId.NotSet);
    }
}

[OwnedBy(EventOwnership.ViaSource)]
[EventType("gold-goal-closed")]
public record GoldGoalClosed(GoldGoalId GoalId);
