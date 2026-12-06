# 0283 — One proposed layout for the Agenda week

**Status:** Accepted. Extends [ADR 0158](../decisions/0158-week-planner-player-placed-blocks.md) and [ADR 0262](../decisions/0262-multi-day-scheduling.md); closes [B-349](../product/BACKLOG.md).

## Decision

Use the player's saved weekday play windows as the available hours. Keep fixed dates on the calendar; schedule the work they make available or due, not the reset or expiry itself. Feed open goals, the latest saved Today steps in their existing order, remaining Workshop checklists, actionable timers, observed mailbox expiry, raid/event preparation and still-valid adopted opportunities into one allocator. For an observed raid lockout with unknown readiness, reuse the regional weekly reset fallback of ADR 0262 and flag it for verification. Otherwise skip unknown or stale agenda times rather than invent a date. A timer's effective readiness and a prep window's lead time are lower bounds. Do not use expired evidence; a goal deadline remains a target whose overrun is explained.

Honor dependencies and inherited deadlines first. Break equal deadlines by goal-tree order, saved Today step order, then stable plan/source IDs. Take the earliest free five-minute intervals across all characters, excluding existing blocks and quiet hours including overnight carry. Show the source, duration basis, rank, time constraints and any shortfall. The player can change a duration, accept one or all blocks, then move or remove accepted blocks.

Workshop checklist ticks and observed reagent holdings do not measure active task time. Do not treat gaps between snapshots, mail transit times or cooldown lengths as observed work. Use estimates of five minutes per open shopping or transfer/mail line and ten minutes per open recipe line. Completed lines cost zero. Keep the saved duration of a Today step and existing observed farm-session estimates where available. For standalone tasks without timings, allow five minutes for mailbox work, ten for a profession cooldown, thirty for a lockout and fifteen for preparation or an adopted opportunity. These are editable allowances, not predictions.

## Consequences

No new events or proxy contracts. Accepting a proposal uses the existing week-block placement and workspace indexing events. A closed source code and the existing source ID link the accepted block to its evidence. Recomputing the proposal neither writes a plan nor moves any accepted block. No execution, notification or guarantee of in-game availability follows from a proposal.
