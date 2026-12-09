using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Collections.Goals.Progress;

/// <summary>Restores the exact authored state of one target, including its original timestamps.</summary>
[OwnedBy(EventOwnership.ViaSource)]
[EventType("collection-goal-restored")]
public record CollectionGoalRestored(CollectionKind Kind, CollectibleId CollectibleId, CollectionTarget? Goal);

public partial record CollectionGoalBook
{
    public static CollectionGoalBook Reduce(CollectionGoalRestored restored, CollectionGoalBook? current, EventContext context)
    {
        var state = current ?? new CollectionGoalBook(new(Guid.Parse(context.EventSourceId.Value)), [], false);
        CollectionTarget[] prior = restored.Goal is { } previous ? [previous] : [];
        return state with { Targets = [.. state.Targets.Where(goal => goal.Kind != restored.Kind || goal.CollectibleId != restored.CollectibleId), .. prior] };
    }
}
