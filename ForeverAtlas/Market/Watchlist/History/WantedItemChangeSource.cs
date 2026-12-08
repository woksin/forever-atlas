using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>
/// The wanted list's contribution to Recent changes: the wanted-item changes its own history keeps, and their undo.
/// The facts are on the workspace stream, so the changes follow the workspace journal.
/// </summary>
public sealed class WantedItemChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Added = "wanted-item-added";
    internal static readonly RecentChangeKey Changed = "wanted-item-changed";
    internal static readonly RecentChangeKey Removed = "wanted-item-removed";

    /// <inheritdoc/>
    public string Name => "wanted-items";

    /// <inheritdoc/>
    public RecentChangeLane Lane => RecentChangeLane.Workspace;

    // An undo writes a wanted-item fact back, which the legacy journal folds as one of these same three kinds.
    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind>
    {
        RecentChangeKind.WantedItemAdded, RecentChangeKind.WantedItemChanged, RecentChangeKind.WantedItemRemoved
    };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<WantedItemHistory>(history => history.Id == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new WantedItemUndoPlan(context));

    internal static RecentChangeKey KeyOf(WantedItemChangeKind kind) => kind switch
    {
        WantedItemChangeKind.Added => Added,
        WantedItemChangeKind.Changed => Changed,
        _ => Removed
    };

    internal static RecentChangeKind LegacyKindOf(WantedItemChangeKind kind) => kind switch
    {
        WantedItemChangeKind.Added => RecentChangeKind.WantedItemAdded,
        WantedItemChangeKind.Changed => RecentChangeKind.WantedItemChanged,
        _ => RecentChangeKind.WantedItemRemoved
    };
}
