using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Goals.History;

/// <summary>
/// The goals' contribution to Recent changes: the changes to the goal tree, the gold goals and the collection goals
/// that their own history keeps on the workspace stream, and their undo. The changes are in the workspace journal's
/// lane, as the legacy rows they replace were.
/// </summary>
public sealed class GoalChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Defined = "goal-defined";
    internal static readonly RecentChangeKey Renamed = "goal-renamed";
    internal static readonly RecentChangeKey Edited = "goal-edited";
    internal static readonly RecentChangeKey Linked = "goal-linked";
    internal static readonly RecentChangeKey MarkedDone = "goal-marked-done";
    internal static readonly RecentChangeKey MarkCleared = "goal-mark-cleared";
    internal static readonly RecentChangeKey Archived = "goal-archived";
    internal static readonly RecentChangeKey Restored = "goal-restored";
    internal static readonly RecentChangeKey DeadlineChanged = "goal-deadline-changed";
    internal static readonly RecentChangeKey GoldGoalChanged = "gold-goal-changed";
    internal static readonly RecentChangeKey CollectionGoalChanged = "collection-goal-changed";

    /// <inheritdoc/>
    public string Name => "goal";

    /// <inheritdoc/>
    public RecentChangeLane Lane => RecentChangeLane.Workspace;

    // An undo appends an archive, a rename, an edit, a link change, a cleared mark or a restore, which the legacy journal
    // records as kinds of this same set.
    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>
    {
        RecentChangeKind.GoalDefined, RecentChangeKind.GoalRenamed, RecentChangeKind.GoalEdited, RecentChangeKind.GoalLinked,
        RecentChangeKind.GoalMarkedDone, RecentChangeKind.GoalMarkCleared, RecentChangeKind.GoalArchived, RecentChangeKind.GoalRestored,
        RecentChangeKind.GoalDeadlineChanged, RecentChangeKind.GoldGoalChanged, RecentChangeKind.CollectionGoalChanged
    };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<GoalHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new GoalUndoPlan(context));

    internal static RecentChangeKey KeyOf(GoalChangeKind kind) => kind switch
    {
        GoalChangeKind.Defined => Defined,
        GoalChangeKind.Renamed => Renamed,
        GoalChangeKind.Edited => Edited,
        GoalChangeKind.Linked => Linked,
        GoalChangeKind.MarkedDone => MarkedDone,
        GoalChangeKind.MarkCleared => MarkCleared,
        GoalChangeKind.Archived => Archived,
        GoalChangeKind.Restored => Restored,
        GoalChangeKind.DeadlineChanged => DeadlineChanged,
        GoalChangeKind.GoldGoalChanged => GoldGoalChanged,
        GoalChangeKind.CollectionGoalChanged => CollectionGoalChanged,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown goal change kind.")
    };

    internal static RecentChangeKind LegacyKindOf(GoalChangeKind kind) => kind switch
    {
        GoalChangeKind.Defined => RecentChangeKind.GoalDefined,
        GoalChangeKind.Renamed => RecentChangeKind.GoalRenamed,
        GoalChangeKind.Edited => RecentChangeKind.GoalEdited,
        GoalChangeKind.Linked => RecentChangeKind.GoalLinked,
        GoalChangeKind.MarkedDone => RecentChangeKind.GoalMarkedDone,
        GoalChangeKind.MarkCleared => RecentChangeKind.GoalMarkCleared,
        GoalChangeKind.Archived => RecentChangeKind.GoalArchived,
        GoalChangeKind.Restored => RecentChangeKind.GoalRestored,
        GoalChangeKind.DeadlineChanged => RecentChangeKind.GoalDeadlineChanged,
        GoalChangeKind.GoldGoalChanged => RecentChangeKind.GoldGoalChanged,
        GoalChangeKind.CollectionGoalChanged => RecentChangeKind.CollectionGoalChanged,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown goal change kind.")
    };
}
