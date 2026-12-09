# 0130. Market deal finder from the player's own scans

## Status

Accepted. Not yet built or tested (see STATUS).

## Context

Auctionator, TSM and Auctioneer users rely on an opportunity list. Forever Atlas already retains per-source scan
observations (ADR 0118), observed vendor sell prices (ADR 0111), recorded auction-house fees (Sell advisor) and recipes recorded as known.

## Decision

- `MarketDeals.DealsInMarket(workspaceId, marketKey)` computes deals on read. Nothing is stored.
- Only the player's own imported scan sources count (`OwnScanSources`: Auctionator, Auction House Database, Auctioneer).
  Third-party prices are never used for comparison. Synthetic fixture observations are used only in a demo workspace and are labelled.
- A custom source order from ADR 0118 ranks eligible scans. Fresh eligible scans take precedence over stale ones;
  within each group, the custom order applies, or by default real scans take precedence over fixtures and the newest wins.
- **Below vendor:** cheapest ask below the observed vendor sell price. Gap = vendor price minus ask. No cut applies.
- **Below typical:** cheapest ask below X% (default 60) of the typical price. The typical price is the median of the
  *earlier* snapshot prices of the same source in its retained seven-day window, so the ask judged does not dilute its
  own baseline. The gap compares two asks before fees, not estimated resale proceeds. Minimum earlier samples
  (default 6) and minimum `ConfidenceClasses` level (default medium) apply.
- **Craft spread:** for recipes a character is recorded as knowing (observed recipes only outside a demo workspace),
  compare the cost of buying the full recipe's direct reagents at observed unit asks with the output's typical ask
  value after the recorded cut. Without a recorded cut for the market the kind is not computed, and says so.
- **Flip candidates: blocked.** The local scan providers retain one price per item (`Depth` is null; Auctioneer
  listings are reduced to a minimum), so the gap to the next ask is unknown. The kind is reported as not computed.
- Scans older than the threshold (default 24 h), and scans dated by inference, are stale: excluded by default, or
  listed and marked stale.
- Every deal carries source, scan time, sample count, confidence and labelled assumptions (cut, deposit, unknown
  quantity at the cheapest ask, asks are not sales). For crafts the main quote and its history describe the output;
  each reagent's quote has its own provenance and can make the deal stale. Comparison gaps are not profit estimates.
- Preferences are event sourced on `DealPreferencesId.For(workspace)`: `SetDealThresholds` and
  `SetDealItemExclusion`, read model `DealPreferences`. They are in workspace deletion and in the export as the
  trailing optional `DealPreferences`. Workspace import does not read them.
- Today shows at most one `market-deal` hint for the largest fresh deal, with no gold estimate.

## Consequences

- The deposit is shown as an assumption but not subtracted; it is only lost when a listing does not sell.
- The list is capped at 200 deals; the count beyond that is reported.
- Flip candidates need a provider that retains per-listing depth.

## Review notes

- Fixed the recipe and quote contracts, guarded copper totals and freshness, and separated output from reagent evidence.
  Crafting no longer assumes fractional intermediate crafts, synthetic vendor substitutions, or an unknown reagent cost.
  Today uses only fresh deals and leaves gold unknown. Verified the existing preference reducers, deletion/export wiring
  and expected Arc proxy names by inspection.
- Moved deal-screen copy and assumptions into the English-default / opt-in Norwegian Bokmål catalog. Item names remain as
  observed. Flip candidates stay explicitly unavailable, not a resale recommendation.
- A scan cannot confirm current listings, full stacks at the cheapest unit ask, sales at the typical ask, or cooldown
  readiness. Flip candidates need listing depth. Imported scan observations are market-scoped, not workspace-scoped,
  and workspace import still does not restore deal preferences. Generated proxies and runtime behavior remain to be
  verified in the integration build.
