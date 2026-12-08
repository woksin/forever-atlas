using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Agenda.Timers.History;

/// <summary>Timers' contribution to Recent changes: the reconciliation changes each timer's own history keeps, and their undo.</summary>
public sealed class TimerChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Redated = "timer-redated";
    internal static readonly RecentChangeKey Dismissed = "timer-dismissed";

    /// <inheritdoc/>
    public string Name => "timer";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.TimerRedated, RecentChangeKind.TimerDismissed };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<TimerHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new TimerUndoPlan(context));

    internal static RecentChangeKind LegacyKindOf(RecentChangeKey change) =>
        change == Dismissed ? RecentChangeKind.TimerDismissed : RecentChangeKind.TimerRedated;
}
