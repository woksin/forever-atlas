using System.Reactive.Linq;
using Cratis.Chronicle.ReadModels;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes;
using ForeverAtlas.Workspaces.Changes.History;

namespace ForeverAtlas.Inventory.Reservations.History;

/// <summary>Reservations' contribution to Recent changes: the changes each item reserve's own history keeps, and their undo.</summary>
public sealed class ItemReserveChangeSource : IRecentChangeSource
{
    internal static readonly RecentChangeKey Set = "item-reserve-set";

    /// <inheritdoc/>
    public string Name => "item-reserve";

    /// <inheritdoc/>
    public IReadOnlySet<RecentChangeKind> ReplacesLegacyKinds { get; } = new HashSet<RecentChangeKind> { RecentChangeKind.ItemReserveSet };

    /// <inheritdoc/>
    public IObservable<IEnumerable<ContributedChange>> Observe(WorkspaceId workspace, IReadModels models) =>
        models.Observe<ItemReserveHistory>(history => history.WorkspaceId == workspace)
            .Select(histories => histories.SelectMany(history => history.ToChanges()));

    /// <inheritdoc/>
    public Task<IRecentChangeUndo?> PlanUndo(RecentChangeUndoContext context) =>
        Task.FromResult<IRecentChangeUndo?>(new ItemReserveUndoPlan(context));
}
