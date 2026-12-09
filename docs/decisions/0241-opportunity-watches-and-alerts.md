# ADR 0241 — Opportunity watches, source expiry, Today and desktop alerts

**Status:** Implemented for integration; verification pending.

## Decision

Reuse Watchlist copper thresholds and their dismissal/snooze state. In the Opportunities category, an inclusive threshold match is a prompt to review the latest ask from the workspace's own real scan. It is not a claim about depth, profit, or an exit. Use observed data permitted for local summary retention; require a dated, positive ask and reject fixture, inferred, future-dated, or expired evidence. These manual-import sources have no guaranteed cadence, so a review expires 15 minutes after observation, irrespective of how long research can retain the scan. The live query drops results at expiry without waiting for another import; queued and quiet-time desktop delivery do not revive expired evidence.

Today lists up to three recent matches as verify-first reviews without allocating capital or scheduling buys. Desktop delivery is opt-in, deduplicated across tabs, capped at three per workspace market per UTC day, and applies a 15-minute per-item cooldown. Scans still in the same threshold band don't repeat an alert while that band remains active. Historical firings remain distinct from live conditions.

The initial source supports price bands only. No event schema changed. Size, refills, owned-auction windows and exit-plan breaches are not inferred from a price threshold.
