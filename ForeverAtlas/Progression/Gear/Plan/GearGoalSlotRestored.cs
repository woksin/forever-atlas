using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Progression.Gear.Plan;

/// <summary>Restores the exact authored state of one target, including its original timestamps.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("gear-goal-slot-restored")]
public record GearGoalSlotRestored(int Slot, GearGoal[] Goals);

public partial record CharacterGearPlan
{
    public static CharacterGearPlan Reduce(GearGoalSlotRestored restored, CharacterGearPlan? current, EventContext context)
    {
        var state = current ?? Empty(context);
        GearGoal[] prior = restored.Goals;
        return state with { Goals = [.. state.Goals.Where(goal => goal.Slot != restored.Slot), .. prior] };
    }
}
