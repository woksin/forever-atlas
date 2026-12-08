using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Characters.Roster.Detail;
using ForeverAtlas.Market.Watchlist.ListingWantedItems;
using ForeverAtlas.Market.Watchlist.RemovingWantedItem;
using ForeverAtlas.Market.Watchlist.SettingWantedItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Market.Watchlist.History;

static class WantedItemUndo
{
    /// <summary>The refusal of a change that has no earlier entry to write back.</summary>
    internal const string CannotBeUndone = "That change cannot be undone.";

    const string NoLongerWanted = "That wanted item is no longer in this workspace.";

    /// <summary>
    /// The fact that writes the list back as it was before the change, or the reason it is refused. An added item is
    /// taken off again; a changed or removed one gets its earlier entry back, for an owner who is still active here.
    /// </summary>
    /// <param name="workspace">The workspace of the command.</param>
    /// <param name="change">The change to undo.</param>
    /// <param name="wanted">The wanted list as it is now.</param>
    /// <param name="character">A character as the command leaves it.</param>
    /// <returns>The compensation, or the refusal.</returns>
    internal static async Task<(object? Compensation, string? Problem)> Decide(
        WorkspaceId workspace, WantedItemEntry change, WantedList? wanted, Func<Guid, Task<CharacterDetail?>> character)
    {
        var (ownerId, itemId) = (change.OwnerId, change.ItemId);
        var present = wanted?.Items.Any(item => item.Matches(ownerId, itemId)) == true;
        if (change.Kind == WantedItemChangeKind.Added)
            return present ? (new WantedItemRemoved(ownerId, itemId), null) : (null, NoLongerWanted);

        if (change.Prior is not { } prior) return (null, CannotBeUndone);
        if (change.Kind == WantedItemChangeKind.Changed && !present) return (null, NoLongerWanted);
        if (wanted?.IsFullFor(ownerId, itemId) is true)
            return (null, $"Remove a wanted item first. The list holds up to {WantedList.MaximumItems} entries.");

        // The same owner rule as saving a wanted item: entries are only written for an active character of this workspace.
        var owner = await character(ownerId.Value);
        if (owner is not { RetiredAt: null } || owner.WorkspaceId != workspace)
            return (null, "The owner is no longer an active character in this workspace.");
        return (new WantedItemSet(ownerId, itemId, prior.TargetCopper, prior.Note), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the history and the wanted list of the workspace stream.
[Command, ProtocolOnly]
internal sealed record ReadUndoWantedItemHistory(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<WantedItemHistory> Handle([LookUpBy(nameof(WorkspaceSource))] WantedItemHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoWantedList(WorkspaceId WorkspaceSource)
{
    public UndoSnapshot<WantedList> Handle([LookUpBy(nameof(WorkspaceSource))] WantedList? wanted) => UndoReadProtection.Snapshot(wanted);
}
