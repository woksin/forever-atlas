# ADR 0032: Agenda status is decided on read; reset schedules are unverified fixtures

**Status:** Accepted for M4. Not yet verified by a build or a run.

## Context

Spec §11.14 requires ready / not ready / inferred / unknown / stale states and forbids presenting an inferred ready state as observed. Spec §8.3 requires resets to be UTC instants computed from a time zone rule. Whether a timer is ready changes with the clock, not with a new event. The game's real reset times are not confirmed.

## Decision

- Events store absolute instants. `CharacterTimerSet` carries the ready time (nullable for unknown) and its source; the recorded time is the event's occurred time. One timer per character, kind and name: the identity is derived, so setting it again updates it.
- Status is computed when the list is read (`TimerRules.Classify`): no ready time → unknown; ready time ahead → not ready; ready time already passed when recorded → ready; passed after the record → inferred ready; passed more than seven days without a new record → stale.
- The live timer query re-emits every minute so states move without a new event.
- Timers of one character that share a group name cool down together: the latest known ready time in the group governs all of them.
- Reset schedules are wall-clock rules in an IANA time zone (`ResetScheduleFixture`), evaluated per occurrence so daylight saving moves the UTC instant correctly. The fixture is a placeholder: every row is returned with `IsVerified = false` and the screen shows a "verify in game" warning. A missing time zone yields an unknown reset, not a guess.
- Reminders are separate event sources with create, snooze and complete. "Completed" is the player's word, not an observed in-game completion. Due state is decided in the browser against its clock.
- Removal sets a flag instead of deleting the read model, so setting the same timer again restores it.

## Consequences

Only manual entry exists; `TimerSource.Observed` is reserved for an import. Timers do not roll forward by themselves: a recurring cooldown must be set again after use, which is why a passed timer becomes inferred and then stale rather than staying "ready" forever. The reset fixture covers US and EU only and must be replaced by verified configuration before anyone plans around it. Reminders do not notify outside the open page.
