using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Goals.Gold.Progress;

/// <summary>Restores the exact authored state of one target, including its original timestamps.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("gold-goal-restored")]
public record GoldGoalRestored(GoldGoalId GoalId, GoldGoal? Goal);

public partial record GoldGoalBook
{
    public static GoldGoalBook Reduce(GoldGoalRestored restored, GoldGoalBook? current, EventContext context)
    {
        var state = current ?? Empty(context);
        GoldGoal[] prior = restored.Goal is { } previous ? [previous] : [];
        return state with { Goals = [.. state.Goals.Where(goal => goal.Id != restored.GoalId), .. prior] };
    }
}
