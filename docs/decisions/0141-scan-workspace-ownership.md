# ADR 0141: Record auction scan ownership

**Status:** Accepted for this slice. Build and replay validation pending.

## Context

A market key identifies a region, ruleset and auction house, not a workspace. Several workspaces can use the same market; one workspace can map different scan keys to different markets. `MarketSnapshotsObserved` is keyed by market and item. It feeds current prices, price history and per-source observations; `MarketBatchIngested` records shared source health and market discovery. Before this change the deal finder used the shared per-source observations, applying only its preferences, catalog, fees and recipes by workspace.

- Market → Sources previews manual Auctionator uploads and then sends the selected workspace and explicit market mappings to `ImportAuctionatorScan`.
- The Connector's Auctionator watcher ([ADR 0138](0138-connector-auctionator-watch.md)) posts to the same command with its configured `connectorWorkspaceId`. The command still records `AuctionatorScanImportedByConnector` on the workspace stream when it receives usable asks. Settings → Data coverage reads that workspace's last successful Connector import, not the market's scan age. This receipt does not identify the individual observations in older imports.
- Settings previews and imports Auction House Database and Auctioneer files through `ImportSavedPrices`; these are also deal-finder scan sources. Provider refreshes, including fixture data, do not import for a workspace.

## Decision

Keep publishing the existing market facts unchanged. For each accepted imported item, append `AuctionScanImportedIntoWorkspace` alongside the shared observation, with the importing workspace and that same validated observation payload. The new event is keyed by workspace, market and item and feeds `WorkspaceItemScan`. It retains the same per-provider latest ask and rolling window logic as the shared view, but starts with no shared data. Manual writes require an existing, active workspace. The Connector uses its configured workspace and retains its existing non-demo validation and dry-run behavior. A preview or dry run records no ownership.

`MarketDeals.DealsForWorkspace` is an internal server query for Today's deal hint and a future advisor tool. It filters the scan projection by workspace and market before computing anything. Asks, previous samples, and both sides of a craft spread come only from those rows. Labels use the workspace's catalog or the item ID, not the shared price view. A future advisor tool must supply its server-authorized workspace, never a workspace chosen by model arguments. No advisor tool is exposed here.

The existing Market → Deals UI continues to call the shared-market compatibility query `DealsInMarket`, using workspace preferences with market-wide scan evidence, including legacy scans and the demo fixture as before. It is not a workspace-owned data source. Old observations are unowned: do not infer ownership from a receipt, date, provider, current workspace, or shared price history. They never feed the strict query or Today's deal hint; re-import an available scan into the workspace to use it there.

## Consequences

Shared current prices, price history, source comparisons and source health remain market-wide, including contributions from new scans. Workspace deletion removes the owned scan read-model rows, not the shared market facts; the strict query also refuses a deleted workspace. Owned scans are not included in portable workspace export/import; the reasoning is in the completeness audit of [ADR 0136](0136-workspace-import.md). The dual write adds one event per accepted item; the existing item limits remain in place.
