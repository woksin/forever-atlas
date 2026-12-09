// Frozen legacy oracle (D5, D25): no new members.
using Cratis.Chronicle.Events;
using ForeverAtlas.Market.Watchlist;
using ForeverAtlas.Market.Watchlist.Groups;
using ForeverAtlas.Market.Watchlist.Listing;
using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Market.Watchlist.SettingGroup;

namespace ForeverAtlas.Workspaces.Changes.Journal;

internal partial record StreamChanges
{
    internal static string WatchlistGroupPart(Guid id) => $"watchlist-group/{id:N}";

    internal static StreamChanges? Reduce(WatchlistGroupChanged changed, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, changed.WorkspaceId);
        var groups = state.State.WatchGroups ?? [];
        var before = groups.FirstOrDefault(group => group.Id == changed.GroupId)?.Name;
        if (before == changed.Name) return Unchanged(current, state);
        return state.Record(context, RecentChangeKind.WatchlistGroupChanged, WatchlistGroupPart(changed.GroupId),
            state.State with { WatchGroups = WatchlistGroups.WithGroup(groups, changed.GroupId, changed.Name) }, changed.Name ?? before, null, null);
    }

    internal static StreamChanges? Reduce(WatchlistItemOrganized organized, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, organized.WorkspaceId);
        var before = state.State.WatchedItem;
        var after = WatchlistEntry.Reduce(organized, before, context);
        if (SameWatchlistItem(before, after)) return Unchanged(current, state);
        return state.Record(context, RecentChangeKind.WatchlistItemOrganized, "watchlist-organization",
            state.State with { WatchedItem = after }, null, null, organized.ItemId);
    }

    // Legacy watch edits establish the baseline for undo without adding unrelated change rows.
    internal static StreamChanges Reduce(ItemAddedToWatchlist added, StreamChanges? current, EventContext context)
    {
        var state = Start(current, context, added.WorkspaceId);
        return state.State.WatchedItem is not null ? state : state with
        {
            State = state.State with { WatchedItem = WatchlistEntry.Reduce(added, null, context) },
            LastWatchReset = (long)context.SequenceNumber.Value
        };
    }

    internal static StreamChanges? Reduce(ItemRemovedFromWatchlist removed, StreamChanges? current, EventContext context) => current is null ? null : current with
    {
        State = current.State with { WatchedItem = null },
        LastWatchReset = (long)context.SequenceNumber.Value
    };

    internal static bool SameWatchlistItem(WatchlistEntry? before, WatchlistEntry? after) => before is null || after is null
        ? before is null && after is null
        : before.Id == after.Id && before.AddedAt == after.AddedAt &&
            (before.Organization ?? WatchlistOrganization.Empty).SameAs(after.Organization ?? WatchlistOrganization.Empty);
}
