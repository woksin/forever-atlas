using ForeverAtlas.Collections.Goals.Closing;
using ForeverAtlas.Collections.Goals.Marking;
using ForeverAtlas.Collections.Goals.Setting;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Creation;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Collections.Goals.Progress;

public record CollectionTarget(CollectionKind Kind, CollectibleId CollectibleId, int BlockMinutes, int? SharedRun, DateTimeOffset? ManuallyAcquiredAt);

[ReadModel]
public partial record CollectionGoalBook(WorkspaceId Id, CollectionTarget[] Targets, bool IsDeleted)
{
    public static ISubject<IEnumerable<CollectionGoalBook>> CollectionGoalsInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        rm.Observe<CollectionGoalBook>(book => book.Id == workspaceId && !book.IsDeleted);

    public static CollectionGoalBook Reduce(WorkspaceCreated created, CollectionGoalBook? current, EventContext context) =>
        current ?? Empty(context);

    public static CollectionGoalBook Reduce(CollectionGoalSet goal, CollectionGoalBook? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state with { Targets = [.. state.Targets, new(goal.Kind, goal.CollectibleId, goal.BlockMinutes, goal.SharedRun, null)] };
    }

    public static CollectionGoalBook Reduce(CollectionProgressMarked mark, CollectionGoalBook? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state with { Targets = [.. state.Targets.Select(target => target.Kind == mark.Kind && target.CollectibleId == mark.CollectibleId
            ? target with { ManuallyAcquiredAt = mark.Acquired ? context.Occurred : null } : target)] };
    }

    public static CollectionGoalBook Reduce(CollectionGoalClosed goal, CollectionGoalBook? current, EventContext context)
    {
        var state = current ?? Empty(context);
        return state with { Targets = [.. state.Targets.Where(target => target.Kind != goal.Kind || target.CollectibleId != goal.CollectibleId)] };
    }

    public static CollectionGoalBook Reduce(WorkspaceDeleted deleted, CollectionGoalBook? current, EventContext context) =>
        (current ?? Empty(context)) with { Targets = [], IsDeleted = true };

    internal CollectionTarget? Find(CollectionKind kind, CollectibleId id) =>
        Targets.FirstOrDefault(target => target.Kind == kind && target.CollectibleId == id);

    static CollectionGoalBook Empty(EventContext context) => new(new(Guid.Parse(context.EventSourceId.Value)), [], false);
}
