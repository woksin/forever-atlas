# 0244 — Opportunity calibration and chronological replay

- Status: Accepted
- Related: B-465 (MR-M6b), B-007, ADRs 0232–0235 and 0267, Market Reset Intelligence §7.2 and §14

## Context

Existing own-scan imports are summary-only. They cannot demonstrate executable depth, refill, or how much a position would have sold. Journalator reports when a row happened, which is not when it first became available to Atlas. Treating an outcome timestamp as ingestion time would leak later imports into earlier replay windows.

## Decision

- Ship a fixture-only backtest from the bundled, stored synthetic sequence in `market-reset-fixtures.json`. Use the M1 fixed-quantity walker at each two-hour cutoff, including its ownership, validity and whole-fill requirements. Admit only books retrieved by the cutoff into the predictor. The synthetic position labels are supplied separately; disappearance is never treated as a sale. Skips are counted separately from hard outcomes, and a missing outcome is never zero.
- Compare the M2b mean net competing additions and V1 scenario sellable-unit calculation with two transparent alternatives: the median of the last ten measured refill intervals, and the median of the last ten labeled sell-through outcomes for the same fixed 40-unit position. Require at least **ten** known intervals and **ten** known position labels at each scored cutoff. Score both models on the same **at least 20** paired cutoffs; both mean absolute errors (units per horizon) must strictly decrease. This is a synthetic check, not evidence that calibration generalizes or a reason to enable ML.
- Keep the real calibration gate closed. Real estimates remain V1 until B-007 supplies the addon AH browse-scan observer and there are complete, ownership-verified books explicitly permitted by `SourceRights`; a future real run must meet the history threshold and demonstrate paired walk-forward improvement before switching estimates. Never replay transient sources. Scope a real score to the same workspace, item, market and ruleset with comparable outcome coverage; current roster membership alone is not point-in-time roster evidence.
- Capture first-seen ingestion prospectively for Journalator rows and Atlas sale/expiry/cancellation evidence. Store only the workspace/source/key and Chronicle append time, in UTC ticks, in `market.db`. The observer starts at the tail and does not replay; a reimport cannot stamp old mail or overwrite an existing key. Historical rows without a stamp are excluded; never infer ingestion from the outcome timestamp. Filter evidence by both ingestion and observation time before applying selling-outcome selection. This does not alter Ledger or current selling summaries.
- Register `model_run`, `backtest_outcome` and selling ingestion timestamps via `OpportunityTables`. A fixture evidence detail request stores a run and its per-cutoff outcomes in a single SQLite transaction keyed by workspace/market/item/fixture version/model version. Duplicate claims do nothing, and workspace erasure removes the run, outcomes and timestamps. Bump the fixture or model version when its corresponding inputs or algorithm change. No new Chronicle event or MCP catalog change.

## Consequences

The local evidence drawer shows V1 or synthetic-only status and, where available, the paired scorecard. The analytics tables are optional when the separate store is unavailable. An intentionally skipped capture or lost analytics file cannot make old evidence eligible for a later backtest.
