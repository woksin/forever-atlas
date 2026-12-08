using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Recap.WeeklyReview.Reflection.History;

/// <summary>
/// The weekly reflection's contribution to Recent changes: the changes its own history keeps, and their undo. They
/// follow the workspace journal, which listed them before.
/// </summary>
public sealed class WeeklyReflectionChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Changed = "weekly-reflection-changed";

    /// <inheritdoc/>
    public string Name => "weekly-reflection";

    /// <inheritdoc/>
    public RecentChangeLane Lane => RecentChangeLane.Workspace;

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.WeeklyReflectionChanged };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<WeeklyReflectionHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new WeeklyReflectionUndoPlan(context));
}
