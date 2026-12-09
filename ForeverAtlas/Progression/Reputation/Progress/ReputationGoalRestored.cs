using ForeverAtlas.Progression.Catalog;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Reputation.Progress;

/// <summary>Restores the exact authored state of one target, including its original timestamps.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("reputation-goal-restored")]
public record ReputationGoalRestored(FactionKey Faction, ReputationGoal? Goal);

public partial record ReputationState
{
    public static ReputationState Reduce(ReputationGoalRestored restored, ReputationState? current, EventContext context)
    {
        var state = current ?? Empty(context);
        ReputationGoal[] prior = restored.Goal is { } previous ? [previous] : [];
        return state with { Goals = [.. state.Goals.Where(goal => goal.Faction != restored.Faction), .. prior] };
    }
}
