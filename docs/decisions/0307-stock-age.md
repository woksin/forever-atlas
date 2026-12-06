# ADR 0307: Derive stock age from comparable inventory observations

- **Status:** Implemented, unverified
- **Scope:** B-506, Inventory → Storage → Stock age

## Decision

Use the existing `CharacterObserved` and `InventorySectionObserved` streams to project the current unchanged quantity spans. Sum positive counts by item ID, bag or bank, source and character. A span ends at the last observation, not at the wall clock. One dated count is not a span; a later complete empty observation or changed count starts over. A dated partial observation interrupts comparable evidence. A late observation does not extend a span backwards and may invalidate it. Undated or unknown sections cannot establish age. Retain the latest span state for up to 16 sources per container rather than the full inventory history. Apply character source preference and identity links from the Inventory read view; never splice spans from separate streams, and leave ambiguous age unknown. Reuse observed outgoing mail deductions before showing bag counts; a changed count after deduction has no unchanged span.

Rank by estimated value, then observed age, with unknown values last. Value only a known unbound and suffix-free quantity from recently observed complete stock, using the supported recent non-fixture reference price in the character's market. Show the quantity priced, unit price, provider, market and price time. No buyout, profit or sell-through is implied by that estimate. The workspace list is paged; market observations are scoped to the held items and markets. Opening a row shows up to ten retained auction listings with a known buyout for that character and item, plus the existing workspace-wide B-104 price-band view. First seen is not the posting time, and last seen is not a sale. Demo stock has no real prices or listing history.

## Limitations and verification

Equal observed counts do not prove continuous ownership or identify individual stacks, and counts may change between imports. Listing history is limited by the existing observation log; this is not a full record of posts. No command, event, backup contract, addon change, or navigation route. The Chronicle projection is derived from existing events and follows character removal. The two workspace-scoped Arc queries use generated proxies. No build, proxy generation, tests, or app run was performed on this track.
