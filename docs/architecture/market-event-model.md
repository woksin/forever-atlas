# Market event model (M2)

All market code is in `ForeverAtlas/Market/`. The shared pricing contract is in `ForeverAtlas/Economy/Pricing/`. See ADR 0010–0012.

## Identity

| Concept | Built from | Stream |
|---|---|---|
| `MarketKey` | `region/ruleset/house` | none: a value on events and read models |
| `MarketItemId` | market key + item id | snapshot observations of one item in one market scope |
| `MarketSourceId` | provider id + market key | refresh outcomes of one feed |
| `WatchlistEntryId` | workspace + market key + item id | watch, unwatch and alert threshold |
| `PositionId` | workspace + market key + item id | manual trades |

## Events

| Event | Stream | Meaning |
|---|---|---|
| `MarketSnapshotsObserved` | item | One provider retrieval with one or more timestamped snapshots. |
| `MarketBatchIngested` | source | A market was retrieved: counts, latest data time, rejected rows. |
| `MarketRefreshFailed` | source | A provider call failed, with a failure class. |
| `ItemAddedToWatchlist`, `ItemRemovedFromWatchlist`, `WatchlistAlertThresholdSet` | watchlist entry | Watchlist changes. |
| `ManualTradeRecorded` | position | A purchase or sale the user entered. |

## Commands

| Command | Slice |
|---|---|
| `RefreshMarketData(ProviderId)` | `Market/Sources/Refreshing` |
| `AddWatchlistItem`, `RemoveWatchlistItem`, `SetWatchlistAlertThreshold` | `Market/Watchlist/Adding`, `Removing`, `AlertThreshold` |
| `RecordManualTrade` | `Market/Portfolio/Trading` |

## Read models and queries

| Read model | Queries | Slice |
|---|---|---|
| `ItemPrice` | `PricesInMarket(marketKey)`, `PriceForItem(marketKey, itemId)` (live) | `Market/Prices/Current` |
| `ItemPriceHistory` | `HistoryForItem(marketKey, itemId)` | `Market/Prices/History` |
| `SourceHealth` | `AllSourceHealth()` (live) | `Market/Sources/Health` |
| `MarketSource` | `RegisteredSources()` (from the registry, not from events) | `Market/Sources/Registry` |
| `WatchlistEntry` | `WatchlistInMarket(workspaceId, marketKey)` (live) | `Market/Watchlist/Listing` |
| `Position` | `PositionsInMarket(workspaceId, marketKey)` (live) | `Market/Portfolio/Positions` |
