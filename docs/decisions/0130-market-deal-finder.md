# 0130. Market deal finder from the player's own scans

## Status

Accepted. Not yet built or tested (see STATUS).

## Context

Auctionator, TSM and Auctioneer users rely on an opportunity list. Forever Atlas already retains per-source scan
observations (ADR 0118), observed vendor sell prices (ADR 0111), recorded auction-house fees (Sell advisor) and known
recipes with `CraftCosting`.

## Decision

- `MarketDeals.DealsInMarket(workspaceId, marketKey)` computes deals on read. Nothing is stored.
- Only the player's own imported scan sources count (`OwnScanSources`: Auctionator, Auction House Database, Auctioneer).
  Third-party providers are never read. Synthetic fixture observations are used only in a demo workspace and are labelled.
- A custom source order from ADR 0118 ranks the scans; without one the newest own scan speaks for the item.
- **Below vendor:** cheapest ask below the observed vendor sell price. Gap = vendor price minus ask. No cut applies.
- **Below typical:** cheapest ask below X% (default 60) of the typical price. The typical price is the median of the
  *earlier* snapshot prices of the same source in its retained seven-day window, so the ask judged does not dilute its
  own baseline. Minimum earlier samples (default 6) and minimum `ConfidenceClasses` level (default medium) apply.
- **Craft spread:** `CraftCosting` over recipes a character is recorded as knowing (observed recipes only outside a
  demo workspace), reagents costed at observed asks only, compared with the output's typical price after the recorded
  cut. Without a recorded cut for the market the kind is not computed, and says so.
- **Flip candidates: blocked.** The local scan providers retain one price per item (`Depth` is null; Auctioneer
  listings are reduced to a minimum), so the gap to the next ask is unknown. The kind is reported as not computed.
- Scans older than the threshold (default 24 h), and scans dated by inference, are stale: excluded by default, or
  listed and marked stale.
- Every deal carries source, scan time, sample count, confidence and labelled assumptions (cut, deposit, single
  listing known, asks are not sales). The wording is "Observed in your scans at <time>"; nothing is called guaranteed.
- Preferences are event sourced on `DealPreferencesId.For(workspace)`: `SetDealThresholds` and
  `SetDealItemExclusion`, read model `DealPreferences`. They are in workspace deletion and in the export as the
  trailing optional `DealPreferences`. Workspace import does not read them.
- Today shows at most one `market-deal` hint for the largest fresh deal, with no gold estimate.

## Consequences

- The deposit is shown as an assumption but not subtracted; it is only lost when a listing does not sell.
- The list is capped at 200 deals; the count beyond that is reported.
- Flip candidates need a provider that retains per-listing depth.
