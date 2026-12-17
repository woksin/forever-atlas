using System.Reactive.Linq;
using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Goals.Tree.Pace;

/// <summary>An advisory calendar-time estimate for an open, measurable goal. Gold rates are in copper.</summary>
[ReadModel]
public record GoalPace(
    AccountGoalId GoalId,
    GoalPaceState State,
    double? NeededPerDay,
    double? ObservedPerDay,
    DateTimeOffset? ProjectedFrom,
    DateTimeOffset? ProjectedTo,
    GoalPaceReason Reason)
{
    /// <summary>Evaluate pace separately from the tree's observed progress.</summary>
    public static ISubject<IEnumerable<GoalPace>> GoalPaceInWorkspace(WorkspaceId workspaceId, IReadModels rm, TimeProvider clock) =>
        rm.Observe<GoalTree>(tree => tree.Id == workspaceId && !tree.IsDeleted)
            .Select(trees => trees.SelectMany(tree => tree.Goals).Where(GoalPaceCalculation.Supports).ToArray())
            .Select(goals => goals.Length == 0
                ? Observable.Return(Enumerable.Empty<GoalPace>())
                : GoalPaceEvidence.Observe(workspaceId, rm, goals.Any(goal => goal.Target.Measure == GoalMeasure.Gold))
                    .CombineLatest(Observable.Timer(TimeSpan.Zero, TimeSpan.FromMinutes(5)),
                        (evidence, _) => GoalPaceCalculation.Evaluate(goals, evidence, clock.GetUtcNow())))
            .Switch()
            .AsLiveQuery();
}

public enum GoalPaceState
{
    Unknown,
    OnTrack,
    Behind,
    Projected
}

public enum GoalPaceReason
{
    None,
    MissingObservation,
    InsufficientHistory,
    MixedProfessionSources,
    MissingStandingSpans,
    DeadlinePassed,
    RangeCrossesDeadline
}
