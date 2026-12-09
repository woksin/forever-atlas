# 0281 — Linked observations and workspace log merge

**Status:** Implemented; not built or tested. B-348 and B-388.

## Context

[ADR 0160](../decisions/0160-character-identity-links-and-archive.md) records later observations on a confirmed link's kept character, but earlier observations remain on their original streams. Active screens also need to distinguish retired rows from history. [ADR 0161](../decisions/0161-workspace-merge-import.md) and ADR 0191 left world buff timers and the loot log out of workspace merge.

## Decision

Active rosters omit both archived characters and linked-away aliases. A confirmed link makes retained alias observations visible under the kept character at read time. The newest dated observation wins for snapshot sections; on a tie prefer the kept character, then order aliases by ID. An explicit source pin on the kept character still applies. Historical views can combine retained rows, deduplicating by their observation keys. A link does not transfer player-authored settings. The ledger shows the alias name on any line attributed to the kept character and uses the kept character for totals and filtering. Archived history, identity management and backups still use the underlying records.

An unlink removes the read-time association. It does not undo entries already written to the kept character by a later import. Account import and workspace merge continue to use `IdentityRoutes` for write routing. Backups read original rows rather than these combined views; no historical event is copied, moved or rewritten when a link changes.

Workspace merge offers **add new** for world buff timers and loot windows. Timers deduplicate by account, original source and record ID; loot windows deduplicate by record ID within the workspace. A conflicting record keeps the workspace's version. Refuse a timer section that would exceed the per-account retention limit instead of letting the reducer evict a stored timer. Export loot in pages bounded by the existing loot row and workspace snapshot limits, retaining the source, addon version and game build. The existing account translator records both logs using the existing event types.

## Consequences

There are no new or changed Chronicle event schemas and no migration. The combined views can show only observations still retained on each original read model. View-only attribution preserves ledger line keys and does not alter realized cash. Backup files without a loot log remain valid; a merge still respects the existing file, page and event limits.
