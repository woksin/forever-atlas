using Cratis.Arc.Chronicle.ReadModels;
using Cratis.Arc.Commands;
using Cratis.Arc.Commands.ModelBound;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Market.Watchlist.SettingGroup;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Changes.Undoing;

namespace ForeverAtlas.Market.Watchlist.History;

/// <summary>
/// Decides the undo of one watchlist change: the single event that writes the earlier group name, or the earlier groups
/// and tags of the item, back to the stream, or the reason it is refused. The earlier state is put back exactly or
/// nothing is written.
/// </summary>
static class WatchlistUndo
{
    internal static readonly UndoProblem GroupNoLongerFits =
        new("The earlier group no longer fits within the group limit or its name is now in use.");

    internal static (object? Compensation, UndoProblem? Problem) Decide(
        WorkspaceId workspace, WatchlistGroupEntry change, WatchlistGroupHistory history, WatchlistGroups? current)
    {
        if (current is null || current.WorkspaceId != workspace) return (null, UndoProblem.StateChanged);

        // Both names missing means the group never stood on either side of the change, so there is nothing to compare.
        var after = history.NameOf(change.GroupId);
        if ((change.Before ?? after) is null || current.Groups.FirstOrDefault(group => group.Id == change.GroupId)?.Name != after)
            return (null, UndoProblem.StateChanged);
        if (change.Before is { } before && !WatchlistGroups.CanSet(current.Groups, change.GroupId, before))
            return (null, GroupNoLongerFits);
        return (new WatchlistGroupChanged(workspace, change.GroupId, change.Before), null);
    }

    internal static (object? Compensation, UndoProblem? Problem) Decide(
        WorkspaceId workspace, WatchlistItemEntry change, WatchlistItemHistory history, WatchlistEntry? current)
    {
        // An item that was not watched before goes back to unwatched, which would drop alert thresholds set since.
        if (current is null || current.WorkspaceId != workspace || !WatchlistItemHistory.Same(current, history.Watched) ||
            (change.Before is null && (current.AlertAboveCopper is not null || current.AlertBelowCopper is not null)))
            return (null, UndoProblem.StateChanged);
        return (new WatchlistItemOrganized(workspace, current.MarketKey, current.ItemId,
            change.Before is null ? null : change.Before.Organization ?? WatchlistOrganization.Empty), null);
    }
}

// Protocol-only protected reads of the undo plan, like those in UndoDependencies: the histories of the group stream and of one watchlist entry.
[Command, ProtocolOnly]
internal sealed record ReadUndoWatchlistGroupHistory(Guid ChangeSource)
{
    public UndoSnapshot<WatchlistGroupHistory> Handle([LookUpBy(nameof(ChangeSource))] WatchlistGroupHistory? history) => UndoReadProtection.Snapshot(history);
}

[Command, ProtocolOnly]
internal sealed record ReadUndoWatchlistItemHistory(Guid ChangeSource)
{
    public UndoSnapshot<WatchlistItemHistory> Handle([LookUpBy(nameof(ChangeSource))] WatchlistItemHistory? history) => UndoReadProtection.Snapshot(history);
}
