using ForeverAtlas.Workspaces;

namespace ForeverAtlas.Market.Watchlist;

[EventType("item-added-to-watchlist")]
public record ItemAddedToWatchlist(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId);

[EventType("item-removed-from-watchlist")]
public record ItemRemovedFromWatchlist(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId);

/// <summary>
/// The alert band of a watched item. A null bound means that side has no alert.
/// </summary>
[EventType("watchlist-alert-threshold-set")]
public record WatchlistAlertThresholdSet(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId, long? BelowCopper, long? AboveCopper);

[EventType("watchlist-alert-dismissed")]
public record WatchlistAlertDismissed(WorkspaceId WorkspaceId, MarketKey MarketKey, bool IsFixture, DateTimeOffset ObservedAt, DateTimeOffset? SnoozedUntil);
