# ADR 0165 — Recurring custom reminders

Status: Accepted

## Context

Agenda already has player-entered one-off reminders, snooze, browser alerts and portable workspace snapshots. B-360 adds repeating chores without implying that the game observed or performed an action. The regional reset schedule in Agenda is an unverified fixture, not a source of actual reset times.

## Decision

- A recurrence is a start date (`yyyy-MM-dd`), local wall time (`HH:mm`), IANA time zone and interval of 1–365 calendar days. Daily and weekly mean 1 and 7 days respectively; the start date anchors the weekday and every-N-days phase. The server resolves each occurrence in the chosen zone, not the browser zone. In a DST gap use the first valid wall minute after the requested time; in an overlap use the earlier instant once. The next occurrence again uses the original wall time. The first occurrence is the first scheduled instant in the future. A player can enter their own reset time; Atlas does not offer fixture times as a reset rule. A verified regional rule source is needed before offering a regional reset preset.
- Keep one pending occurrence per series. It stays due until the player marks it done or skips it; either advances to the first scheduled instant strictly after both the pending occurrence and the current time. Missed dates do not build a backlog. Snooze postpones only this occurrence, without moving the schedule; advancing clears its snooze. Stop repeating closes the series. Agenda, week, login checklist, existing browser notifications (including quiet hours) and the addon agenda snapshot continue to consume the effective due instant. No background or in-game action was added.
- Resolved UTC instants are recorded with the creation and advancement decisions so replay doesn't reinterpret past choices if time-zone data changes. Advance and recurring snooze address the pending occurrence by its scheduled UTC instant; stale requests cannot act on its replacement. Completion remains a manual action, not a game observation.
- Account-wide reminders remain workspace-wide. A character-bound reminder stays with its original entry, is hidden while the entry is archived or linked away (`RetiredAt`, ADR 0160), and returns on restore or unlink. Active-workspace and active-character checks apply when creating; archived, linked-away and missing owners cannot be acted on. An alias's reminders never transfer to the kept entry.
- Workspace snapshot v2 adds optional `reminders[].recurrence` holding the rule. The existing `dueAt` and `snoozedUntil` fields preserve the pending occurrence and its snooze; import validates the rule but does not recalculate the saved instant from the local clock or the import date. The owner is remapped as before. Open reminders for retired characters are portable but hidden on read after restore of the identity decisions. Closed series are omitted. Recurring reminder IDs are also indexed on the workspace stream so deletion can remove them without waiting for the Reminder projection.

## Consequences

Agenda and exports show only the current occurrence, not a full calendar series. Older workspace files continue to import as one-off reminders. A saved rule whose zone is no longer available cannot advance until the zone is available again; it can still be stopped. No demo or game data is added.
