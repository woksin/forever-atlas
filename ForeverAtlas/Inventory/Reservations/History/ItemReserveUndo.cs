using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Inventory.Reservations.Reserve;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Inventory.Reservations.History;

static class ItemReserveUndo
{
    internal const string CannotBeUndone = "That change cannot be undone.";

    /// <summary>
    /// Decides the undo of a reserve change against the reserve the history holds: the earlier quantity and earmark are
    /// set again. A reserve that was never set is the same as a cleared one: no quantity and no earmark.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="before">The reserve before the change.</param>
    /// <param name="current">The reserve as the history's entries left it.</param>
    /// <returns>The compensating event, or the reason the undo is refused.</returns>
    internal static (ItemReserveSet? Compensation, string? Problem) Decide(WorkspaceId workspace, ReserveLevel? before, ReserveLevel? current) =>
        current is null
            ? (null, CannotBeUndone)
            : (new ItemReserveSet(workspace, current.ItemId.Value, before?.Quantity.Value ?? 0, before?.Earmark.Value ?? string.Empty), null);
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the history of one reserve's stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoItemReserveHistory(ItemReserveId ChangeSource)
{
    public UndoSnapshot<ItemReserveHistory> Handle([LookUpBy(nameof(ChangeSource))] ItemReserveHistory? history) => UndoReadProtection.Snapshot(history);
}
