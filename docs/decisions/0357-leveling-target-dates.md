# ADR 0357: Player-stated leveling target dates

**Status:** Accepted (B-550; implemented, unverified)

## Context

The alt leveling queue (B-368) shows ETA ranges derived from consecutive observed level starts (B-341). Those ranges are not dates the player committed to. The rested XP projection (B-543) is conditional on the character still being offline, and the recurring play windows (B-213) describe available local wall-clock time, not tracked play or a reservation.

## Decision

- Store one level and inclusive local date per character, edited from a saved row in the leveling queue. Setting a target requires an active queued character of the workspace, level 1–60, and a date from today through five years (the server allows a day of UTC boundary tolerance). Clear and replace only that character's target; queue reordering and removal do not change the target. Week plan shows targets for active characters, including after restoring a backup without queue ordering, and follows its character filter.
- `SetLevelingTarget` appends `LevelingTargetSet` (`leveling-target-set`, RecentChangeKind 168) and `ClearLevelingTarget` appends `LevelingTargetCleared` (`leveling-target-cleared`, 169). Both are workspace-stream events; no change appends nothing. Recent Changes uses character-specific conflict keys and compensates only while the edit is still current and the character is active. Workspace deletion drops the book and its workspace journal; both event types are registered for source erasure.
- Keep ETA's two-measured-level minimum on each clock. Apply the observed pace ranges only to the remaining number of levels, as of now; do not advance character level from time, hours played or rested XP. A target is reached only when the level is observed. A deadline that has passed is marked even if the pace is unknown. This does not assert when an unobserved level was reached.
- If B-543 can project rested XP for the current bar, only the optimistic played-time end can improve. Assume the eligible XP could be earned at double rate, credit at most half the remaining XP on that bar, and convert the credit using the fast played-time pace for one level. Do not credit future rest or assume any of the bonus on the slow end. The calendar range is unadjusted.
- Compare calendar ETA with remaining local wall-clock time, and played ETA with the stated recurring windows through the same deadline. Clip elapsed time out of today's availability, include the deadline day and divide both played hours needed and stated hours by the remaining fraction of a week. Mark **slipping** if even the fast end of a usable comparison does not fit, **at risk** if only part fits, and **on track** if the slow ends of all usable comparisons fit. Without either ETA, show **not enough data**. An independent calendar range can still help without play windows. Week uses its chosen time zone; the queue uses the browser's. This is a live outlook, not a notification or a history of status changes. No time is assigned to characters, deducted for other activities, or exported to the calendar.
- Backups carry only the character identity, level and date. Older files need no new section; historical dates (2020–2100) are valid for restore and undo. Merge remaps file identities, adds only missing targets, and refuses to overwrite destination targets, including concurrent edits. Neither the estimates nor their evidence are stored with the target.

## Consequences

Changing the date, importing fresh observations, or editing play windows changes the outlook without writing more observations. Several alts can independently fit the same windows; the views explicitly say the time is shared. New demo workspaces include labeled fictional targets with a measurable ETA, limited evidence, and a separate rested projection. No change to the addon.
