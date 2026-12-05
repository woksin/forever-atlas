# ADR 0163: Own-auction relist worklist

## Status

Accepted. Not built, tested or run; proxy generation and live behavior are unverified.

## Decision

Add one read-only list across characters in **Market → My auctions**. Reuse the workspace’s retained auction section, the same per-house minimum ask as My auctions, and the existing undercut rule. Include stacks past their scheduled end, observed undercuts, and stacks due within four hours. The four hours are a worklist review horizon, not an auction duration. A passed end time is a prompt to check in game, not evidence that a stack went unsold. Imported outcomes do not identify which retained stack to relist; a disappeared stack does not become a worklist entry.

Rank by latest comparable unit ask × observed stack quantity, highest first. This is a gross reference for triage, not a sale price, proceeds or a loss estimate. The lowest ask may include the player’s own auction and does not establish depth for their stack. Use My auctions’ four-hour observation freshness rule and its exclusion of inferred and fixture asks. Stale or undated listings, demo stacks and rows without a comparable ask have unknown value and are unranked. Show the retained ask’s provider, fact type and age when available, including for quotes shown for context only.

When the stack has a usable buyout and comparable ask, show its current pricing band. Reuse the existing 30-day price-band outcome selection and sample floor from [ADR 0146](0146-price-band-sell-through.md); the rate describes past workspace outcomes for that item and band. Do not substitute an overall rate or a default probability.

## Consequences

The list only shows retained listings and changes as snapshots arrive or evidence ages. Keep checking the auction house and mailbox; this view cannot tell whether a relist is possible or still needed. Existing price readers and My auctions behavior are unchanged. No new events, replay changes, commands or automated game actions.
