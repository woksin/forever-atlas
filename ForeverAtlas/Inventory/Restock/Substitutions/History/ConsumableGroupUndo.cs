using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Inventory.Restock.Substitutions.Removing;
using ForeverAtlas.Inventory.Restock.Substitutions.Saving;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Inventory.Restock.Substitutions.History;

static class ConsumableGroupUndo
{
    /// <summary>
    /// The event that writes the earlier group back: the group as it was, or its removal when the change created it.
    /// Whether the group is still as the change left it is decided before, by the entry's availability.
    /// </summary>
    /// <param name="workspace">The workspace.</param>
    /// <param name="change">The change to undo.</param>
    /// <returns>The compensating event.</returns>
    internal static object Decide(WorkspaceId workspace, ConsumableGroupEntry change) =>
        change.Before is { } before ? new ConsumableGroupSaved(workspace, before) : new ConsumableGroupRemoved(workspace, change.GroupId);
}

// Protocol-only protected read of the undo plan, like those in UndoDependencies: the group history of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoConsumableGroupHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<ConsumableGroupHistory> Handle([LookUpBy(nameof(WorkspaceSource))] ConsumableGroupHistory? history) => UndoReadProtection.Snapshot(history);
}
