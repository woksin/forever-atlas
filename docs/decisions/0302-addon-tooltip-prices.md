# ADR 0302: Export scoped market asks for item tooltips

Status: Accepted, unverified (B-497).

## Decision

Inventory's **Observation state** offers a private `tooltip-prices.json` download for one character imported from Forever Atlas. Derive one market from that character's known region, ruleset and house. Consider at most 1,000 distinct item IDs, in order of watchlist entries for that market, item-holding goals, effective restock targets, then bag, bank and equipped holdings across the workspace's active alts (ascending item ID within each group). The cap applies before price lookup. Do not export ownership, quantities, item text or untracked market rows.

Use the latest eligible per-source minimum unit ask, retaining the scan timestamp rather than the export time. Only dated own scans imported into this workspace are eligible. Do not copy other workspaces’ scans from the shared market view, or third-party observations without an export grant. Fixtures, inferred dates, future observations and unknown prices are excluded. Never blend markets or label an ask a typical price. Export scan count, inclusive span in days and the existing B-454 `warming up` flag as structured label data.

Schema 2 adds only an optional `bestUse` to existing rows for available stock, not a list of alternatives. It uses the same ranking as Market Best Use, but auction evidence is limited to eligible scans owned by the exporting workspace, including the output and other reagents. Craft carries a recipe name and extra copper per held unit over selling, and is omitted when that comparison is unknown. This can differ from the web verdict. The addon still shows prices from schema 1 and dates a verdict by `generatedAt`, not the observation timestamp.

Schema 3 adds an optional JSON row field `trend`: `-1` below, `0` within, `1` above the inclusive 5% band around the median. The app uses dated minimum unit asks from the selected row's own source and market in the seven days ending at export, including today's scans, and omits the field unless at least three distinct UTC dates have an ask.

The Connector accepts schemas 1–3. In schema 3 Lua it writes valid trends into an optional second literal table, `ForeverAtlasTooltipPriceTrends`, keyed by item ID. The old addon accepts later schema numbers but rejects unknown fields inside `ForeverAtlasTooltipPrices`; keeping that table's keys unchanged lets it show prices and ignore the second binding. The new addon shows prices without arrows for schema 1/2 caches and ignores missing or invalid trend values.

## Local handoff

The Connector validates the schema, timestamps, numeric ranges, source codes and exact workspace/account/character/market/build scope. It atomically writes literal data to the TOC-listed `Generated/TooltipPrices.lua` only. Workspace erasure removes the matching installed cache and clears its scope settings. The release includes only an empty fallback. See [Connector setup](../integrations/connector.md#cached-market-price-tooltips).

The cache lasts at most seven days and is not live. On each supported tooltip render the addon compares the observation timestamp with the current clock. Above the exported B-391 freshness threshold (four hours by default), the ask is still dated but is greyed and labelled **stale**. Invalid, wrong-login, expired or unpriced rows do not show. The read-only line can be turned off, defers to loaded Auctionator, and does not trigger a reload or an auction action.

## Verification

App and Connector builds, addon packaging and tooltip hooks on WoW Forever remain unverified.
