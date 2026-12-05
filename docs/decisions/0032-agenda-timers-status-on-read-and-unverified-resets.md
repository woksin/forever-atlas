# ADR 0032: Agenda status is decided on read; reset schedules are unverified fixtures

**Status:** Accepted for M4. Not yet verified by a build or a run.

## Context

Spec §11.14 requires ready / not ready / inferred / unknown / stale states and forbids presenting an inferred ready state as observed. Spec §8.3 requires resets to be UTC instants computed from a time zone rule. Whether a timer is ready changes with the clock, not with a new event. The game's real reset times are not confirmed.

## Decision

- Events store absolute instants. `CharacterTimerSet` carries the ready time (nullable for unknown) and its source; the recorded time is the event's occurred time. One timer per character, kind and name: the identity is derived, so setting it again updates it.
- Status is computed when the list is read (`TimerRules.Classify`): no ready time → unknown; ready time ahead → not ready; ready time already reached when recorded → ready; reached after the record → inferred ready. More than seven days after both the ready time and the recorded time, readiness is stale.
- The live timer query re-emits every minute so states move without a new event.
- Agenda-entered timers of one character that share a group name cool down together: the latest known ready time in the group governs all of them.
- Agenda also reads the existing Professions cooldown records for characters on the selected workspace roster. It shows one row per recorded character and group, with the record's exact ready time, recorded time and manual provenance. It uses the same Agenda status rule. A recipe or known group without a cooldown record does not produce a row.
- The Professions record takes precedence over an Agenda-entered profession timer only when the workspace, character and explicit shared group match (ignoring case and outer spaces on the group). Matching Agenda timers are hidden, not deleted, even if their ready times differ. A matching label alone does not link timers; the separate rows retain their provenance.
- Reset schedules are wall-clock rules in an IANA time zone (`ResetScheduleFixture`), evaluated per occurrence so daylight saving moves the UTC instant correctly. The fixture is a placeholder: every row is returned with `IsVerified = false` and the screen shows a "verify in game" warning. A missing time zone yields an unknown reset, not a guess.
- Reminders are separate event sources with create, snooze and complete. "Completed" is the player's word, not an observed in-game completion. Due state is decided in the browser against its clock.
- Removal sets a flag instead of deleting the read model, so setting the same timer again restores it.

## Consequences

Only manual entry exists; `TimerSource.Observed` is reserved for an import. Professions records are read-only in Agenda; record a new ready time in Professions after using the cooldown. A hidden Agenda duplicate cannot be removed from the timeline while it is matched. Timers do not roll forward by themselves, which is why a passed timer becomes inferred and then stale rather than staying "ready" forever. The reset fixture covers US and EU only and must be replaced by verified configuration before anyone plans around it. Reminders do not notify outside the open page.
