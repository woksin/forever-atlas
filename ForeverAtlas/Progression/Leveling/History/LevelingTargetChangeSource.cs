using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Progression.Leveling.History;

/// <summary>Leveling's contribution to Recent changes: the target changes its own history keeps, and their undo.</summary>
public sealed class LevelingTargetChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Set = "leveling-target-set";
    internal static readonly RecentChangeKey Cleared = "leveling-target-cleared";

    /// <inheritdoc/>
    public string Name => "leveling-target";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.LevelingTargetSet, RecentChangeKind.LevelingTargetCleared };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<LevelingTargetHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new LevelingTargetUndoPlan(context));
}
