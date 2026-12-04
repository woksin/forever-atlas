# ADR 0003: Guard import batches and merge sections during replay

**Status:** Accepted for M1.

## Context

A device may resend a batch, and multiple devices may observe the same character at different times. An import must not duplicate a batch or let missing or older observations erase known, newer state. The event history must retain the source observations.

## Decision

Derive `ImportBatchId` from workspace and batch ID. `ImportAccountExport` reads the nullable `ImportBatch` decision state by key and succeeds without appending when it already exists. Keep `CratisReadProtection` enabled for concurrent imports. Preview is a non-appending command because the upload can be too large for GET; confirm uses the same canonical import command.

Emit one event per observed section. Missing sections emit no event; an explicit unknown is recorded but cannot erase a known section. Append older observations for provenance and apply `SectionMerge` in both character reducers: when both sections are known, take the newer observation; on equal times prefer complete over partial, otherwise keep the current observation. Exact duplicate sections do not update a view. Keep totals and staleness in a query, not in events, and use the same import events for demo data, flagged `IsDemo`.

## Alternatives and consequences

Chronicle's append `IdempotencyKey` is not supported inside Arc's unit of work. A hash-only dedupe reactor runs outside the import decision and must not append on its behalf. Rejecting old sections in the command would lose provenance and require cross-character decision reads. A static projection cannot express the stateful section comparison; use pure reducers so the decision can be verified with replay and out-of-order specs.
