using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Characters.RosterPlan.History;

/// <summary>The roster plan's contribution to Recent changes: the plan changes its own history keeps, and their undo.</summary>
public sealed class RosterPlanChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Set = "roster-plan-set";
    internal static readonly RecentChangeKey Cleared = "roster-plan-cleared";

    /// <inheritdoc/>
    public string Name => "roster-plan";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.RosterPlanSet, RecentChangeKind.RosterPlanCleared };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<RosterPlanHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new RosterPlanUndoPlan(context));
}
