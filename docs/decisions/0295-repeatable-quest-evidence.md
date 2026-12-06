# ADR 0295 — Repeatable quest evidence and editable assumptions

Status: Accepted; implemented in source, not verified in the Forever client

## Context

B-493 needs each alt's daily and weekly quest status in the current reset window. B-108's completion history is not proof of a turn-in this reset. Forever's quest frequency, flag behavior and reset schedule have not been confirmed.

## Decision

- Addon 0.2.4 adds an opt-out, character-local `repeatableQuests` section without changing the root schema. Snapshot at most 32 repeatables from quest log frequency, retained recent turn-ins and user-configured IDs. Guard client calls. Record `QUEST_TURNED_IN` timestamps for identifiable repeatables; a missing or unreadable flag stays unknown. Keep a reported daily reset separately from the schedule.
- There is no shipped list of asserted Forever quests or rewards. Configure up to 16 IDs with `/fatlas repeatable ID daily|weekly COPPER|- REP|- flag|noflag`, or remove one with `/fatlas repeatable remove ID`. `-` means unknown and `0` means zero. Use `noflag` unless the player's assumption is that the completion flag resets each period. Reported quest log cadence takes precedence; conflicting assumption values are not applied to that row. Visit each alt before exporting to refresh its saved observations and assumptions.
- SavedVariables and canonical import record `repeatable-quests-observed` on the character stream. Preserve the newest snapshot, show it through the active linked roster, and carry evidence through the private workspace backup. A missing section does not erase newer evidence. Like the other exact-source quest readings, newly imported observations from an already-routed alias are skipped rather than written to a different source record. Local assumption settings are not synchronized. No separate Connector API, journal entry, public export or in-game action is added.
- Agenda → Repeatable quests uses B-016's unverified regional rules. A timestamped turn-in within the window means Done; a quest still in the log without a current turn-in means Owed. Otherwise only an explicitly opted-in flag can indicate assumed Done or Owed. A stale or future observation, unknown region, or missing unsupported evidence cannot imply Owed. Today counts observed and assumed owed rows separately. Per-quest gold/reputation is informational and not added to balances, projections or the ledger.

## Verification still needed

Use a live Forever client to compare a daily and weekly quest before and after turn-in and reset, including disappearance from the log, the optional raw flag, and the daily countdown. Check two alts plus an unknown-region character. Confirm the SavedVariables preview, Agenda/Today refresh at a reset boundary, and backup round trip. The fictional demo is not evidence that client APIs or reset rules are correct.
