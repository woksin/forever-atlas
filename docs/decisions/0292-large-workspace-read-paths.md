# ADR 0292: Large workspace read paths

**Status:** Accepted; implementation not yet measured

## Context

B-405 originally required a measured [budget](../architecture/performance-budget.md) miss from B-404 before changing a path. B-404 measurements cannot run yet. The product owner decided to implement the unbounded paths identified by inspection: Inventory returned every holding, several screens rebuilt the same account snapshot, and the market screener received each item's entire retained rolling price window. This is not a decision that any latency or size budget has already been met.

## Decision

- Inventory returns a deterministic offset page (100 rows in the UI, at most 200 on the server) and the exact count for the current filters. Apply character, location, observation state, search and item filters before slicing. Item and account totals still use all matching evidence, reserves and the existing completeness rules, never the holdings page. Sources and currency are separate from holdings paging. The item panel pages its own locations; the character hub asks for its five largest rows; Restock pages observed item options and still accepts an item ID. The inventory MCP tool keeps its grant-selected, character-level disclosure boundary and adds the workspace character count to its existing page; it does not return holdings.
- Share one in-flight or completed account snapshot per workspace, for the four most recently used workspaces in this process. Invalidate on changes to roster/character observations, reserves, availability policy, mail or workspace existence. Removals without an owner invalidate all entries; a 30-second maximum age bounds reuse after missed notifications, shortened at the next holding-staleness boundary. Reuse the snapshot in Today, workspace search, Inventory, Professions and Workshop reads; Today passes the same value to its nested calculations. Commands still perform their own reads. Debounce Inventory search and Today refresh signals; retain the existing global search debounce.
- Share an in-memory screener projection, keyed by market and item. Seed it from current price state when the live view connects and on reconnect; after that, project changed items and keep only scalar values, scan depth and the ask range needed by event prep. The list never serves a window. Charts and per-item reads still use price history. The seed still reads retained windows; if B-404 identifies it as a miss, revisit persisting the scalar projection. The screener uses the selected active workspace and does not return fixture prices to real workspaces. Market prices remain global observations, not workspace-owned scan records.

No new events, schema migration or replay policy. Workspace-owned lookups follow [ADR 0276](0276-selected-workspace-integrity.md); missing and foreign IDs are both absent. Both new Arc proxy contracts are hand-updated in generated style.

## Verification still due

Run B-404 measurements and the affected server and React checks when builds are available. Include late pages and filtered totals, foreign IDs, invalidation after import/update/deletion/reconnect, and cold versus warm screener reads. No performance claim is based on inspection alone.
