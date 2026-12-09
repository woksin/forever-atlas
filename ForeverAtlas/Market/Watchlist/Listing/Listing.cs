using ForeverAtlas.Market.Watchlist.OrganizingItem;
using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Deletion;

namespace ForeverAtlas.Market.Watchlist.Listing;

/// <summary>
/// One watched item of a workspace in one market scope, with its optional alert band. The entry exists only while the item is watched.
/// </summary>
[ReadModel]
public record WatchlistEntry(
    WatchlistEntryId Id,
    WorkspaceId WorkspaceId,
    MarketKey MarketKey,
    int ItemId,
    long? AlertBelowCopper,
    long? AlertAboveCopper,
    DateTimeOffset AddedAt)
{
    public WatchlistOrganization? Organization { get; init; }

    public static WatchlistEntry? Reduce(WorkspaceItemRemoved removed, WatchlistEntry? current) => null;
    public static WatchlistEntry? Reduce(WatchlistEntryRemovedWithWorkspace removed, WatchlistEntry? current) => null;

    public static ISubject<IEnumerable<WatchlistEntry>> WatchlistInMarket(WorkspaceId workspaceId, MarketKey marketKey, IReadModels rm) =>
        rm.Observe<WatchlistEntry>(entry => entry.WorkspaceId == workspaceId && entry.MarketKey == marketKey);

    public static WatchlistEntry Reduce(ItemAddedToWatchlist added, WatchlistEntry? current, EventContext context) =>
        current ?? new(new(Guid.Parse(context.EventSourceId.Value)), added.WorkspaceId, added.MarketKey, added.ItemId, null, null, context.Occurred);

    public static WatchlistEntry? Reduce(ItemRemovedFromWatchlist removed, WatchlistEntry? current) => null;

    public static WatchlistEntry? Reduce(WatchlistItemOrganized organized, WatchlistEntry? current, EventContext context) =>
        organized.Organization is null ? null :
        (current ?? new(new(Guid.Parse(context.EventSourceId.Value)), organized.WorkspaceId, organized.MarketKey,
            organized.ItemId, null, null, context.Occurred)) with { Organization = organized.Organization };

    public static WatchlistEntry? Reduce(WatchlistAlertThresholdSet set, WatchlistEntry? current) =>
        current is null ? null : current with { AlertBelowCopper = set.BelowCopper, AlertAboveCopper = set.AboveCopper };
}
