using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Agenda.WeekPlan.History;

/// <summary>The week plan's contribution to Recent changes: the changes each block's own history keeps, and their undo.</summary>
public sealed class WeekBlockChangeSource : IRecentChangeSource, IWorkspaceStreamHistory
{
    internal static readonly RecentChangeKey Placed = "week-block-placed";
    internal static readonly RecentChangeKey Moved = "week-block-moved";
    internal static readonly RecentChangeKey Removed = "week-block-removed";
    internal static readonly RecentChangeKey Restored = "week-block-restored";

    // The kind each key keeps on the wire. The entry an undo of a removal creates (restored) has no inverse.
    static readonly Dictionary<RecentChangeKey, RecentChangeKind> _kinds = new()
    {
        [Placed] = RecentChangeKind.WeekBlockPlaced,
        [Moved] = RecentChangeKind.WeekBlockMoved,
        [Removed] = RecentChangeKind.WeekBlockRemoved,
        [Restored] = RecentChangeKind.WeekBlockRestored
    };

    /// <inheritdoc/>
    public string Name => "week-block";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = _kinds.Values.ToHashSet();

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<WeekBlockHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public async Task<IEnumerable<RemovedStream>> GetStreams(WorkspaceId workspace, IReadModels models) =>
        (await models.Current<WeekBlockHistory>(history => history.WorkspaceId == workspace))
            .Select(history => new RemovedStream(history.Id.Value, new WeekBlockRemovedWithWorkspace()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new WeekBlockUndoPlan(context));

    internal static RecentChangeKind? LegacyKindOf(RecentChangeKey change) => _kinds.TryGetValue(change, out var kind) ? kind : null;

    internal static bool HasInverse(RecentChangeKey change) => change == Placed || change == Moved || change == Removed;
}
