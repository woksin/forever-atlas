# Raids

`RaidsTab` owns the calendar selection. It starts empty and resets when the active workspace changes. The tab keeps IDs, not copies of the plans, and resolves them against the active workspace's live raid read model when downloading.

`ExportCalendar/downloadRaidCalendar.ts` writes a local `.ics` snapshot. Each event uses the plan's current UTC start and a stable workspace-plus-plan UID. Reschedules and cancellations advance the event sequence; selected cancelled plans carry `STATUS:CANCELLED`. Demo workspace exports are labeled in both the filename and event titles. No end time or reset is inferred. The download creates no server-side export record and does not publish, subscribe, or guarantee how a calendar app handles re-imports.
