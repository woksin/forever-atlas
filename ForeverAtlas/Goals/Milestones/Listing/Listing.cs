using System.Reactive.Linq;
using ForeverAtlas.Goals.Gold.Progress;
using ForeverAtlas.Goals.Milestones.Observing;
using ForeverAtlas.Goals.Tree;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Milestones.Listing;

/// <summary>
/// One goal's dates, as authored and as first seen reached. <see cref="ReachedObservedAt"/> is when the app first
/// noticed the goal reached and is null when it never did; <see cref="MarkedDoneAt"/> is the player's own mark and
/// only exists for account goals. Neither is derived from the other.
/// </summary>
[ReadModel]
public record GoalMilestone(
    GoalKind Kind, Guid GoalId, string Name, DateTimeOffset DefinedAt, DateTimeOffset? Deadline,
    DateTimeOffset? MarkedDoneAt, DateTimeOffset? ReachedObservedAt)
{
    public static ISubject<IEnumerable<GoalMilestone>> GoalMilestonesInWorkspace(WorkspaceId workspaceId, IReadModels rm) =>
        Observable.CombineLatest(
                rm.Observe<GoalTree>(tree => tree.Id == workspaceId && !tree.IsDeleted),
                rm.Observe<GoldGoalBook>(book => book.Id == workspaceId && !book.IsDeleted),
                rm.Observe<GoalReachedLog>(log => log.Id == workspaceId),
                (trees, books, logs) =>
                {
                    var seen = (logs.FirstOrDefault()?.Entries ?? []).ToDictionary(entry => (entry.Kind, entry.GoalId), entry => entry.ObservedAt);
                    DateTimeOffset? SeenAt(GoalKind kind, Guid id) => seen.TryGetValue((kind, id), out var at) ? at : null;
                    return (IEnumerable<GoalMilestone>)
                    [
                        .. (trees.FirstOrDefault()?.Goals ?? []).Select(goal =>
                            new GoalMilestone(GoalKind.Account, goal.Id.Value, goal.Name, goal.DefinedAt, goal.Deadline, goal.MarkedDoneAt, SeenAt(GoalKind.Account, goal.Id.Value))),
                        .. (books.FirstOrDefault()?.Goals ?? []).Select(goal =>
                            new GoalMilestone(GoalKind.Gold, goal.Id.Value, goal.Name, goal.SetAt, goal.Deadline, null, SeenAt(GoalKind.Gold, goal.Id.Value)))
                    ];
                })
            .AsLiveQuery();
}
