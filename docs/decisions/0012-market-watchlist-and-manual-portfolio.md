# ADR 0012: Watchlist and manual portfolio scoped to workspace and market

**Status:** Accepted for M2. The portfolio is a first slice of §11.6.

## Decision

- A watchlist entry is one event source per workspace, market scope and item. An alert threshold is a price, so it belongs to one market. Adding an already watched item and removing an unwatched one are accepted no-ops. Setting a threshold on an unwatched item is refused.
- Alerts are evaluated when shown, by comparing the current ask with the band. There is no background evaluation and no notification.
- A position is one event source per workspace, market scope and item, built only from `ManualTradeRecorded`. Cost basis is weighted average, in integer copper with checked arithmetic. Fees are the user's own figure: a purchase fee adds to the basis and a sale fee reduces net proceeds. No auction-house cut is assumed (§12.1). A sale above the holding is refused.
- Realized profit is stored and is a fact about the user's entries. The unrealized mark is **not** stored: the screen derives it per position against the 7-day reference median, labels it as an estimate, shows the reference age, and shows it as unknown when there is no reference. Realized and unrealized have separate columns and totals and are never added together.

## Consequences

There is no FIFO option, no correction or reversal of a mistaken entry, no trade journal, no fee model and no link to imported inventory. The application records what the user did and never buys, posts or cancels anything.
