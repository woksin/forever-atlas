using ForeverAtlas.Workspaces;
using ForeverAtlas.Workspaces.Workspace.Erasure.Ownership;

namespace ForeverAtlas.Market.Watchlist;

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("item-added-to-watchlist")]
public record ItemAddedToWatchlist(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("item-removed-from-watchlist")]
public record ItemRemovedFromWatchlist(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId);

/// <summary>
/// The alert band of a watched item. A null bound means that side has no alert.
/// </summary>
[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("watchlist-alert-threshold-set")]
public record WatchlistAlertThresholdSet(WorkspaceId WorkspaceId, MarketKey MarketKey, int ItemId, long? BelowCopper, long? AboveCopper);

[OwnedBy(EventOwnership.CarriesWorkspace)]
[EventType("watchlist-alert-dismissed")]
public record WatchlistAlertDismissed(WorkspaceId WorkspaceId, MarketKey MarketKey, bool IsFixture, DateTimeOffset ObservedAt, DateTimeOffset? SnoozedUntil);
