# Market event model (M2)

All market code is in `ForeverAtlas/Market/`. The shared pricing contract is in `ForeverAtlas/Economy/Pricing/`. See ADR 0010–0012.

## Identity

| Concept | Built from | Stream |
|---|---|---|
| `MarketKey` | `region/ruleset/house` | none: a value on events and read models |
| `MarketItemId` | market key + item id | snapshot observations of one item in one market scope |
| `MarketSourceId` | provider id + market key | refresh outcomes of one feed |
| `WatchlistEntryId` | workspace + market key + item id | watch, unwatch, alert threshold and alert dismissals |
| `PositionId` | workspace + market key + item id | manual trades |

## Events

| Event | Stream | Meaning |
|---|---|---|
| `MarketSnapshotsObserved` | item | One provider retrieval with one or more timestamped snapshots. Its fact type is the source's, except for an Auctionator scan entry dated only by file time, which is `inferred`. |
| `MarketBatchIngested` | source | A market was retrieved: counts, latest data time, rejected rows. |
| `MarketRefreshFailed` | source | A provider call failed, with a failure class. |
| `ItemAddedToWatchlist`, `ItemRemovedFromWatchlist`, `WatchlistAlertThresholdSet` | watchlist entry | Watchlist changes. |
| `WatchlistAlertDismissed` | watchlist entry | Acknowledged a specific observation, optionally snoozing that item for 24 hours. |
| `ManualTradeRecorded` | position | A purchase or sale the user entered. |
| `MarketRetentionChanged` | installation retention (one fixed stream) | Retention of analytical market data per source was set, or the default restored. Removes nothing. |
| `MarketAnalyticsPruned` | installation retention | A confirmed prune of `market.db` ran: rows removed and buckets written per source. No event or read model was removed. |

## Commands

| Command | Slice |
|---|---|
| `RefreshMarketData(ProviderId)` | `Market/Sources/Refreshing` |
| `PreviewAuctionatorScan(Content, FileModifiedAt)` (appends nothing) | `Market/Sources/ScanPreviewing` |
| `ImportAuctionatorScan(Content, FileModifiedAt, Mappings)` | `Market/Sources/ScanImporting` |
| `AddWatchlistItem`, `RemoveWatchlistItem`, `SetWatchlistAlertThreshold` | `Market/Watchlist/Adding`, `Removing`, `AlertThreshold` |
| `DismissWatchlistAlert` | `Market/Watchlist/DismissingAlert` |
| `RecordManualTrade` | `Market/Portfolio/Trading` |
| `SetMarketRetention(UseDefault, Sources)` | `Settings/Storage/Retention` |
| `PruneMarketAnalytics(Confirmation, PreviewToken)` (the token of `PreviewMarketPrune`, verified inside the prune transaction) | `Settings/Storage/Pruning` |

## Local scan import

`ImportAuctionatorScan` is the second way market data enters, beside `RefreshMarketData`. It appends the same two events through the same validation and translation, to the same item and source streams, with provider id `auctionator-scan`. The market scope of each batch comes only from the user's mapping in the command. File content is not audited or stored. An `inferred` observation time is an upper bound: the screener, item page and scenario panel never show it as fresh and the alert inbox treats it as too old to alert. See [Auctionator scan import](../integrations/auctionator-scan.md).

## Read models and queries

| Read model | Queries | Slice |
|---|---|---|
| `ItemPrice` | `PricesInMarket(marketKey)`, `PriceForItem(marketKey, itemId)` (live) | `Market/Prices/Current` |
| `ItemPriceHistory` | `HistoryForItem(marketKey, itemId)` (the 1,500 newest points per item) | `Market/Prices/History` |
| `MarketRetention` | `MarketRetentionForInstallation()` (live) | `Settings/Storage/Retention` |
| `MarketRetentionOption` | `MarketRetentionOptions()` (registered sources with the rule that applies) | `Settings/Storage/Retention` |
| `MarketPrunePreview` | `PreviewMarketPrune()` (dry run, computed from `market.db`) | `Settings/Storage/Pruning` |
| `SourceHealth` | `AllSourceHealth()` (live) | `Market/Sources/Health` |
| `MarketSource` | `RegisteredSources()` (from the registry, not from events) | `Market/Sources/Registry` |
| `WatchlistEntry` | `WatchlistInMarket(workspaceId, marketKey)` (live) | `Market/Watchlist/Listing` |
| `AlertDismissals` | Internal per-item watermark, updated by `WatchlistAlertDismissed`. | `Market/Watchlist` |
| `WatchlistAlert` | `AlertsInMarket(workspaceId, marketKey)` (live) | `Market/Watchlist/AlertInbox` |
| `Position` | `PositionsInMarket(workspaceId, marketKey)` (live) | `Market/Portfolio/Positions` |

## Analytical store

`market.db` is not a read model and not an event store. The reactor `project-market-analytics` derives it from `MarketSnapshotsObserved`: raw observations, and after a prune hourly and daily buckets (minimum, median, maximum, count). It also keeps the last event sequence number stored per item stream, so a replay changes nothing, and how far each source was pruned. Forecasts, backtests and price bands read it. Retention and pruning apply to it only; events are never removed. See ADR 0201.

## Local alert inbox

One row per watched item with a threshold, scoped to the selected workspace and exact market. The inbox compares the latest observed unit ask with inclusive bounds, not the reference price or a sale. Only an ask observed in the last four hours (and not in the future) can alert. Missing, old and within-band prices are status rows, not triggers. While the inbox is open, status is reevaluated on read-model updates and once per minute. This is a view of current observations, not a threshold-crossing or delivery history.

Within the watchlist entry, the current-price observation identity uses the item's market, UTC observation instant and real/fixture class. Retrieval, source corrections at the same instant, and threshold edits do not create new observations. Dismissal persists independently of watch/unwatch: acknowledgement suppresses that observation and older ones; snooze also suppresses observations before the snooze deadline, even after expiry. Fixture and real dismissals are independent. A newer eligible observation can alert again. The inbox neither refreshes data nor sends notifications.
