# ADR 0323: Derive the Market change feed when the page opens

**Status:** Implemented, unverified (B-521)

## Decision

Market keeps one opening timestamp per workspace in this browser's local storage. Opening the page captures a fixed comparison window; changing the market or tab does not advance it. A first opening or unavailable storage supplies no prior window. This is not a synchronized seen marker, alert acknowledgement or journal entry.

The local Arc query reads the current watchlist and observed available stock of characters scoped to the selected market. It compares dated evidence by source, never a blended quote. The latest supported minimum unit ask outside the earlier observed range is shown with the last ask before the prior opening. At least two dated asks in the configured market feature baseline window are required. Money remains whole copper; missing, fractional or partial-book unit asks do not establish a minimum.

Complete consecutive books of the same source, build and execution mode can show a drop in total buyout units. The existing B-461 detector is replayed from retained book history to show the start of a possible reset, with units in its reference band before and after. This is not evidence of a sale, a particular seller or a cause. A summary scan cannot establish depth or a reset. Sources that cross the workspace's staleness limit and are still stale at the opening use the time of the latest known observation; a retrieval after the staleness limit was already crossed does not establish a fresh-to-stale transition. Local scan staleness uses that workspace's imports, not shared source health.

The feed is bounded to 30 days, 200 tracked items (watched first) and 50 displayed changes. Rows are historical comparisons, not live quotes. No adequate evidence means no supported change, not proof that the market stayed unchanged. Demo asks are explicitly synthetic and cannot demonstrate real depth; no new dataset, events, persisted server state, integration, or addon behavior are introduced.

## Verification

Build, generated Arc proxy, and browser behavior are unverified. Real depth and reset rows remain conditional on comparable retained books from a permitted source; normal own imports currently supply summaries.
