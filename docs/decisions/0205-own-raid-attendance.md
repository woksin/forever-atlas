# ADR 0205: Derive own raid attendance from dated addon observations

Status: Accepted

## Context

B-419 asks for a character's own raid entries and lockouts by reset week, with capture gaps counted rather than treated as missed raids. The latest lockout list used by the weekly matrix (ADR 0176) does not retain earlier lists. The version 1 entry log (ADR 0103) originally recorded both party and raid entries without identifying which was which.

## Decision

- Project the existing character, lockout and instance-entry events. Accept only the Forever Atlas addon's observations on the originating character's stream, never demo data, manual timers, third-party imports or another character's observations routed there by an identity link. Keep dated captures across imports; delete the projection with the character's observation stream.
- Add an optional `raid` Boolean to the existing version 1 entry row. The addon already knows the instance type when an entry is recorded. Older entries with no classification can date a capture but cannot name a raid. Lockout evidence requires an explicit raid flag and a saved or extended lockout active at capture time. Do not infer a raid from the name or difficulty. No new event types or event IDs are needed.
- A dated lockout capture, even an empty one, establishes that a capture occurred. A rolling entry log dates only its individual entries, not its export week. A raid is shown in the week it was seen, not inferred in any other week from a lockout expiry. None of these facts establish full-week coverage, a boss kill or someone else's attendance. Weeks without dated evidence are **not observed**; the count covers the displayed period.
- Bucket by the character's current region using the existing unverified weekly reset rules and local wall-clock recurrence. Show no calendar for an unsupported region. The character detail and the workspace-scoped `get_raid_attendance` tool use the same query, in 12-week periods starting with the current week and extending back to evidence (at most 100 periods).

## Consequences

Legacy raid entries without a raid flag are not backfilled. Names and difficulties are grouped as captured; unavailable labels or labels in different game languages may keep entry and lockout evidence separate. The existing portable workspace snapshot does not carry the underlying entry and lockout history; extending that export is deferred. No third-party or raid-wide history is included.
