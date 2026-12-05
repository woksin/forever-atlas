# 0261 — Reuse raid prep evidence and export observed lockout resets

**Status:** Implemented for B-107; build and calendar-client import unverified.

## Audit against §11.13

- **Journal and plan readiness:** Progression → Raids already has a catalog journal, raid plans, per-character readiness, attunement observations and prep acknowledgements. The journal and built-in prep rows use the labeled synthetic catalog; its optional frost-resistance row does not establish a real mechanic, requirement or resistance value. Live catalog, release, quest and attunement coverage remain separate work (including B-108).
- **Per-character prep:** Raid Prep already has role- and character-specific item targets and user checklists. It compares targets with stored holdings and builds a shopping list from confirmed shortfalls. Group Run Prep shows lockout, repair and durability evidence and any saved Restock targets, including user-entered reagents. None of these infer a required item or amount. With no evidence, a requirement or readiness status is unknown, not satisfied.
- **Lockouts and scheduling:** Agenda's Matrix and Attendance already show lockout evidence and the attendance comparison. Neither is a reset export. The Raids calendar exported selected plans and cancellations, but not resets. The placeholder in plan readiness still said lockouts had not been observed.

## Decision

Link from the character's plan readiness to Raid Prep with that character and plan preselected when available in the active workspace. Reuse the evidence card and checklist workflow there instead of adding a second editable checklist or inferring future lockout eligibility. Keep unknown and stale evidence labeled at its source.

Add a reset calendar to Raids using only future raid and dungeon reset instants in dated observed Matrix cells evaluated as saved or resetting soon. Do not promote manual timers, undated/partial/expired observations, unknown states or regional fixtures to observed reset events. Group matching instants in UTC to iCalendar's one-second precision, so alts do not duplicate an event. Show instance labels locally; export only a generic reset title. Users select reset instants and raid plans separately; both selections clear on workspace change.

Write a browser-local RFC 5545 snapshot using the existing escaping, CRLF and UTF-8 line folding utility. Display reset times in the browser zone and plan times in their recorded planning zone where available. Export the actual instants as UTC `DTSTART` values, so calendar clients can display them in their own zone without applying the planning offset a second time. Preserve plan UIDs, reschedule sequence and cancellation status. Use a stable workspace-and-instant UID and transparent event for a reset. Export no character names, attendees, imported lockout labels or account details. Do not infer durations or recurrence, post externally or subscribe to calendar updates.

No new events, commands or queries are needed. Workspace export, import/merge and deletion do not gain new data or obligations from a local download. After build, verify reset-only and mixed exports, import into calendars in different zones (including a DST boundary), and confirm stale, manual and other-workspace resets cannot be selected.
