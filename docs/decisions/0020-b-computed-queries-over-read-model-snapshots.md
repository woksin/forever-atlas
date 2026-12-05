# ADR 0020: Compute inventory, profession and workshop answers from read-model snapshots

**Status:** Accepted for M3. Not built or run yet; see `docs/STATUS.md`.

## Context

Inventory totals, the profession matrix, the skill path and the production plan all combine several characters, manual records, reserves and a catalog. A Chronicle reducer is keyed by one event source and cannot join across them. Staleness depends on the current time, which a reducer must not read.

## Decision

Store only facts as read models: `CharacterDetail` (imported observations), `CharacterProfessionRecords` (manual profession entries, recipes marked known, recorded cooldowns) and `ItemReserve`. Compute everything else in query methods that read those models once through `IReadModels` (`AccountSnapshot`, `ProfessionState`) and take `TimeProvider` for staleness. The screens watch the three live fact queries and ask for the computed query again when any of them changes (`useAccountRevision`, `useRefreshOn`), the same way the Today summary follows the character directory (ADR 0004).

## Consequences

No derived number is stored, so a rule change needs no replay. Each computed query reads all characters of the workspace; that suits a local account and is not a paging strategy. A computed screen updates one round trip after the live query emits, not in the same message.
