using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Inventory.Holdings;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>
/// The watchlist's contribution to Recent changes: the group changes and the item organization changes its own
/// histories keep, and their undo.
/// </summary>
public sealed class WatchlistChangeSource : IRecentChangeSource, IWorkspaceStreamHistory
{
    internal static readonly RecentChangeKey GroupChanged = "watchlist-group-changed";
    internal static readonly RecentChangeKey ItemOrganized = "watchlist-item-organized";

    /// <inheritdoc/>
    public string Name => "market-watchlist";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } =
        new HashSet<RecentChangeKind> { RecentChangeKind.WatchlistGroupChanged, RecentChangeKind.WatchlistItemOrganized };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<WatchlistGroupHistory>(history => history.WorkspaceId == workspace)
            .CombineLatest(
                models.Observe<WatchlistItemHistory>(history => history.WorkspaceId == workspace),
                (groups, items) => groups.SelectMany(history => history.ToChanges())
                    .Concat(items.SelectMany(history => history.ToChanges())));

    /// <inheritdoc/>
    public async Task<IEnumerable<RemovedStream>> GetStreams(WorkspaceId workspace, IReadModels models)
    {
        var groups = await models.Current<WatchlistGroupHistory>(history => history.WorkspaceId == workspace);
        var items = await models.Current<WatchlistItemHistory>(history => history.WorkspaceId == workspace);
        return groups.Select(history => new RemovedStream(history.Id.Value, new WatchlistGroupsRemovedWithWorkspace()))
            .Concat(items.Select(history => new RemovedStream(history.Id.Value, new WatchlistEntryRemovedWithWorkspace())));
    }

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new WatchlistUndoPlan(context));
}
