# 0176 — Build the weekly lockout matrix from existing observations

**Status:** Implemented for B-379. Build, proxy generation and live Forever behavior are unverified.

## Context

The addon already guards `GetNumSavedInstances` and `GetSavedInstanceInfo` and captures the refreshed list on `UPDATE_INSTANCE_INFO`; it does not treat logging in as proof of an empty list. The existing [`lockouts` and `instanceEntries` sections](../integrations/addon-savedvariables-v1.md) are already imported. Third-party adapters can supply incomplete or undated saved lists. Neither the regional reset fixtures ([ADR 0032](0032-agenda-timers-status-on-read-and-unverified-resets.md)) nor Forever's account entry cap ([ADR 0103](0103-instance-entry-import-and-estimates.md)) are verified.

## Decision

- The Agenda matrix reads the active roster and roles, saved-instance snapshots, manually recorded Agenda raid/dungeon timers and per-character entry histories. Archived and linked-away characters do not contribute columns, instance names or counts. There are no new events, stored projections, fixtures, addon APIs, or SavedVariables changes.
- Instance rows use only names in the existing lockout evidence. Match trimmed names without regard to case, preserving raid/dungeon and known difficulty distinctions. An unqualified manual timer is not joined to a specific difficulty; entry logs do not establish a lockout.
- Evaluate against reported reset instants, never the regional fixture. A dated complete snapshot reporting a lock or extension, or a dated manual lockout timer, supports **Saved** until its reset, with **Resetting soon** in the final 24 hours. A record older than seven days, a missing or passed reset, or a partial observation whose retained rows have no individual timestamps cannot support a current saved state. Keep available evidence visible with its age and source; an undated retained row is not assigned the section's timestamp.
- **Unsaved** means a complete observation from the past 24 hours explicitly showed the lockout unlocked (not extended and without an elapsed reset), or lacked the instance name entirely. For absence to count, there must be another dated saved observation for that instance in the same known region and source, with matching reported ruleset and demo status, and the empty or nonmatching list must be at least as recent. Otherwise the state is **Unknown**. The addon reports ruleset as unknown; matching unknown values does not establish a shared ruleset or realm. The age windows are display policies, not game rules, and the alt list is not confirmation of eligibility or available account slots.
- Show the number of observed entry records in the past hour per imported account and source, and the latest available capture time. Sources are not summed; logs may miss entries or count re-entry. Show **Account entry cap: unverified**, with no cap, remaining slots, or next-slot prediction in the matrix. The separate B-314 user-configurable estimator is unchanged.

The live query reevaluates once a minute so evidence ages without a new event. Missing capture stays unknown; no automatic in-game action is added.
