# ADR 0288: Complete recent undo and make bulk edits atomic

- **Status:** Accepted
- **Extends:** [ADR 0179](0179-undo-recent-changes.md), [ADR 0189](0189-bulk-edit-and-group-undo.md), [ADR 0202](0202-undo-remaining-authored-kinds.md), [ADR 0276](0276-selected-workspace-integrity.md)

## Context

Recent changes could undo many individual edits, but not changes to the dedicated goal books or farm-session notes. Bulk editing applied a series of individual commands and could leave earlier rows changed when a later command failed. Its one-click undo also depended on a short-lived client toast.

## Decision

- Capture exact prior and resulting goal values in the appropriate workspace or character journal. Restore the authored value (including timestamps) with `GoldGoalRestored`, `CollectionGoalRestored`, `ReputationGoalRestored` or `GearGoalSlotRestored`; do not change any existing event shape or observed progress. A gear compensation restores the whole affected slot, including superseded or closed goals. Refuse stale changes and a removal that would break a goal-tree reference. Farm-session note undo uses `FarmSessionNoteRemoved` and the journalled note position and value. Undo is not redo.
- Apply one server command per bulk preview. Decide and guard the full set of mutations before returning a routed Chronicle append, so a refusal or append conflict writes no subset. A wanted-item move uses two events but one action. A restock preview only edits authored targets, not inherited templates or observed quantities; reject changed source profiles instead of overwriting them. Validate selections and destination IDs against the selected workspace; a foreign ID is not found.
- Record the action with `BulkEditRecorded` in that same append. Per-event tags identify its member entries; the workspace journal exposes only the group. Undo resolves all members and uses the existing newest-first simulation before atomically appending the compensations and `BulkEditUndone`. If any member is stale, expired, missing or illegal to restore, none is undone. The existing 25-change bound and seven-day window remain. Select all selects the rows currently shown and does not silently truncate or split the batch.
- Reminder scope is one active character or the whole workspace (`ReminderCharacterChanged`); recurrence, occurrence and snooze are unchanged. Character roles are replaced as a set; an empty set clears roles.
- Saved views remain browser-local, keyed by workspace. Scope is the existing character filter, or no character filter for workspace-wide; other filters are preserved. A local mutation writes the resulting views and bounded, seven-day undo snapshots together in one storage value. One local Undo reverses a scope change or deletion of any number of selected views (subject to the UI batch limit). Older array values still load. There is no server event, cross-device undo or new saved-view backup contract.

## Consequences

Workspace backups still carry current state, not recent-change journals. Goals and reminders export the projected state after compensation and replay via the current-state import plan. The farm-session export folds removed notes out of its original fact list; surviving facts retain their source times and order and need no new import fact type. A batch appended remotely may take time to appear in the observable journal; its durable Undo lives in Recent changes, not just the toast. Text for the new actions is English and Norwegian Bokmål; server validation refusals are English.
