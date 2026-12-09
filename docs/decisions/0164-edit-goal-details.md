# ADR 0164: Edit account goals without redefining them

**Status:** Accepted (B-343); build and runtime verification pending. Amends [ADR 0143](0143-goal-tree.md).

## Decision

- Append `AccountGoalEdited` to the workspace stream instead of archiving and defining again. The goal keeps its ID, name, origin date, tree links and explicit manual completion mark. Current observed progress, shortfall and waiting state are still composed on read against the edited measure and scope. The goal shows its last details edit; the earlier edits remain in the event stream. Saving unchanged details does not append an event.
- `GoalReachedObserved` means the first time Atlas saw this goal reached, against the target at that time. An edit neither erases that milestone nor creates one. A past reach can coexist with an open goal now; a goal that has never had a reach recorded remains eligible for its first observed milestone under the edited measure.
- A changed deadline starts a new alert occurrence for the account goal, including when a previously used date is restored. Unchanged dates retain their deduplication keys, and old alert history is not rewritten. Standalone gold goals already have an edit form and are unchanged.
- Workspace export is a snapshot, not an event backup ([ADR 0136](0136-workspace-import.md)). The existing account-goal export takes the latest target, owners and deadline from `GoalTree`. Import restores those fields as the new workspace's definition, with its usual ID and owner remapping, not the edit trail, alert revisions or reached log.
