# ADR 0004: Serve live queries through Chronicle read models

**Status:** Accepted for M1.

## Context

Arc's EF SQLite notifier only observes in-process writes. Chronicle runs in a separate process and projects into SQLite directly. An EF observable would show the initial value but not update after an import.

## Decision

Use `IReadModels.Observe<T>` over stored projections and reducers for live queries. Compute summary totals and staleness on the server whenever the workspace directory emits. Use Chronicle's `GetInstanceById<T>` for nested character detail to avoid depending on EF JSON casing. Upload preview uses an `IReadModels` session read to fold the workspace-scoped batch from events, and takes the first workspace directory observation for known characters. Preview is advisory; confirmation still uses the protected import decision in ADR 0003.

## Consequences

`Observe<T>` filters on the client and does not page. This suits the local M1 roster but is not a paging strategy for market data. EF-only observables cannot see Chronicle writes; polling would add work and latency without using the supported Chronicle read path. Verify live updates against the separate Chronicle container, not just in isolated reducer tests.
