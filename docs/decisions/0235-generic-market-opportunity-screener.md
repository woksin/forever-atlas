# 0235 — Generic market opportunity screener

- Status: Accepted
- Related: B-461 (MR-M2c), ADRs 0232–0234; Market Reset Intelligence §§5.1, 11.2, 12.2–12.4, 13.1–13.2

## Context

MR-M2a owns the workspace-scoped analytics schema and source rights. MR-M2b supplies the comparable historical reference and reset/refill features. Imported own scans still supply only summary evidence. The existing Deals screen supplies vendor, typical-price and recipe-spread research; it is not a depth source and remains unchanged.

## Decision

- `GenericOpportunitiesInMarket` serves the local UI for an existing workspace and market, with strategy filtering, explicit sort and 25-row pages. A candidate URL addresses the item/strategy within the selected scope. An expected evidence version never silently resolves to a changed candidate.
- Refresh from `IMarketFeatures` and `IBookHistory`; store permitted real rows in the pre-registered `OpportunityTables.Candidate` table via `MarketAnalyticsStore.Open`. Replace the scope atomically (the item only for detail refreshes). Rows expire with the observation. Scope deletion and late-write protection remain with ADR 0233. No Chronicle events, workspace export sections or merge handlers are added for this rebuildable projection.
- Persist only evidence with `DerivedPersistence` rights for every source. Publish no candidate rows to MCP or the advisor; the local evidence drawer displays `CanShowToAi` status from the full lineage. Keep synthetic replay in demo only and out of the real cache. No source rights were broadened.
- Incomplete coverage yields research only: cost, depth and next ask remain unknown. For a permitted, complete book, a generic gap example considers at most 20 prefixes and exposes the largest bounded gap of at least 15%; the MR-M1 walker validates the fill. An independent small discounted buyout can qualify at 15% below reference. Neither publishes a post-fee return or an inferred sale. Reset/own-relist regimes are evidence signals, not trades.
- Append an Opportunities tab and a scoped evidence drawer route. Leave personal risk, scenarios and ranking to later milestones; retain the existing Price Gap Lab route.

## Consequences

The real-data screener is a dated summary research view until a permitted depth source is connected. The bundled fixture exercises the gap UI without overriding the rights model or mixing with real observations. Refresh computes features for the selected scope on demand; this introduces no continuous scanner or background job.
