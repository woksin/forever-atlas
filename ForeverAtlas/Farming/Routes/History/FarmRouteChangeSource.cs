using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Farming.Routes.History;

/// <summary>
/// Authored farm routes' contribution to Recent changes: the current version changes their own history keeps, and
/// their undo.
/// </summary>
public sealed class FarmRouteChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey VersionChanged = "farm-route-version-changed";

    /// <inheritdoc/>
    public string Name => "farm-route";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.FarmRouteVersionChanged };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<FarmRouteHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new FarmRouteUndoPlan(context));
}
