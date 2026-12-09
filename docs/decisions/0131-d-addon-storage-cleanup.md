# ADR 0131 — Keep local observation cleanup separate from export identity

**Status:** Accepted

## Context

SavedVariables can outlive many play sessions and addon upgrades. The app imports complete observations and deduplicates historical records; deleting local rows must not turn an unknown snapshot into a known empty one, reset observation counters, or cause an inbox scan to export the same invoice under a fresh ID.

## Decision

Expose confirmed age pruning and per-section clearing in Settings → Data. Run no age migration at login. Clear only known observation sections in Atlas's active SavedVariables. Leave identity, preferences, active sessions, generated files and imported app data alone. Preserve capture times, stable IDs and counter high-water marks, including when a log becomes empty. Age pruning keeps invoices that can still match a mailbox read. Per-section invoice clearing keeps only a capped set of matching keys and expiry estimates in non-imported settings until they expire.

## Consequences

A later observation can replace a cleared snapshot, and the user must log out or reload to save changes. Retained keys take some space after clearing invoices; no invoice amounts or item names are retained as separate values. There is no claim that a smaller local export deletes data from the app or that the writer's row caps guarantee a particular file size. See the [storage budget](../integrations/addon-storage-budget.md) for writer limits and open verification.
