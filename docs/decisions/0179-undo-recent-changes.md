# ADR 0179: Undo for player-entered changes and the Recent changes list

**Status:** Accepted (B-373); verification pending. Not built, tested or run.

## Decision

- Undo never deletes or rewrites events. `UndoChange` appends the event that writes the earlier authored state back, followed by `ChangeUndone`. Both go on the workspace stream in one append.
- `RecentChanges` is a reducer on the workspace stream. It folds the existing goal tree and wanted item events and keeps the last 50 changes. Each entry has the sequence number of its event as ID, the time, the kind, the authored state before the change, and the keys of everything it touches.
- A reducer sees only the event and its own state, so `RecentChanges` keeps its own copy of the current goals and wanted items to know the state before each change. The goal copy is advanced with `GoalTree.Reduce`, so both follow the same rules. This costs a second copy of the goals (at most 200) and wanted items (at most 500) per workspace. The alternative was a "before" payload on every authored event, which would change existing events and commands.
- **Exact or refused.** An undo either puts the earlier authored state back exactly or is refused with the reason. v1 never reconstructs part of a state.
- **What an entry touches.** A rename, edit or done mark touches its goal. A link change touches the goal and every goal at the other end of a dependency before or after the change. An archive touches every archived goal and every remaining goal that lost a dependency. A wanted item change touches its owner/item pair.
- **Staleness.** An entry is stale when a later entry touches anything it touches. Because the later entry is always newer, the 50-entry cut can never hide it. An undone entry and the entry its undo created cancel out exactly, so neither counts as a later change; after undoing the newest change to a goal, the one before it can be undone.
- **Other conditions.** The entry must be at most 7 days old, not already undone, and its target must be as the change left it. A defined goal must have no sub-goals and no goal depending on it.
- **No redo.** The entry an undo creates is listed (marked as an undo) but is never undoable. `ChangeUndone` tags the newest entry as undo-created even when adding it pushed the undone entry out of the 50. This removes the cases where an undo of an undo could not be exact, such as re-archiving a restored subtree that was changed since, or re-marking a goal done with a new time. The player repeats the change by hand instead.
- The list length (50) and the window (7 days) are constants in v1. B-373 asks for settings; that is follow-on work.

## v1 scope

| Change | Undo appends |
| --- | --- |
| Goal defined | `AccountGoalArchived`. Refused once the goal has sub-goals or another goal depends on it. |
| Goal renamed | `AccountGoalRenamed` with the earlier name |
| Goal edited (target or owners, deadline unchanged) | `AccountGoalEditUndone` (new) with the earlier target, owners and edit time |
| Goal moved or dependencies changed | `AccountGoalLinked` with the earlier links, if they still fit the tree |
| Goal marked done | `AccountGoalCompletionMarked` (not done) |
| Goal archived | `AccountGoalsRestored` (new) |
| Wanted item added | `WantedItemRemoved` |
| Wanted item changed | `WantedItemSet` with the earlier target and note |
| Wanted item removed | `WantedItemSet` with the earlier target and note |

Listed but not undoable:

- Clearing a goal's done mark. The reducer stamps the mark with the event time, so the earlier time cannot be written back.
- An edit that changed the deadline (`GoalDeadlineChanged`). See below.
- A restored goal and every other entry created by an undo.

## Undoing an edit

`AccountGoalEdited` stamps `LastEditedAt` and advances `DeadlineRevision` whenever the deadline differs. Alert keys are built on that revision. Using it as the compensating event would report the undo as a fresh edit and would give a returning deadline a new revision. Writing the old revision back instead would let a later deadline reuse a revision number that an alert was already keyed on.

So an edit that changed the deadline is not undoable in v1; the player edits the goal to set the deadline back, which is an ordinary deadline change. Any other edit is undone with `AccountGoalEditUndone`, which writes the earlier target, owners and `LastEditedAt` and never touches the deadline or its revision. Before appending, the command always checks the earlier target, even when the edit changed only the owners, with the same gold goal and collection target read that `EditAccountGoal` uses, and refuses when the linked gold goal or collection target is closed or gone.

Not in the list and not undoable in v1: reminders, restock profiles, mail routing rules, item reserves, week blocks, character roles, character links and archive, sell keep rules, gold, collection, reputation and gear goals, saved views and notes. Their events live on other streams (character, rule, block or composite IDs). A workspace-keyed reducer cannot fold them, so each needs its own before-state capture. The Settings panel names these as not covered.

Imported observations are never in the list. Only the authored events above are folded.

## Restoring an archived goal

Archiving removes the goal and its sub-goals from `GoalTree` and trims dependencies on them from the goals that remain. No existing event reverses this, so `AccountGoalsRestored` carries the archived goals as authored (including defined, edited and done-mark times and the deadline revision) and the dependencies that remaining goals get back.

A restore is all or nothing. It is refused, with the reason shown, when:

- the parent goal is archived (restore the parent first);
- a restored goal depended on a goal that is still archived (restore that goal first). Example: archive A, which depends on B, then archive B. Undoing A's archive is refused until B is back, so the A→B link is not lost;
- a goal that depended on it is no longer in the tree, has a dependency list other than the one the archive left, or would form a cycle. `AccountGoalsRestored` carries each such goal's full dependency list in its earlier order, and the reducer replaces the list, so `[A, B]` returns as `[A, B]`;
- the tree would exceed 200 goals or 6 levels, or a goal with that ID is already in the tree;
- any restored goal measures a gold goal or collection target that is closed or no longer in the workspace. `UndoChange` reads `GoldGoalBook` and `CollectionGoalBook` as guarded decision state for this. Without the check the next workspace export would hold a goal whose gold goal is not in the file, and import refuses such a file.

Owners are restored as authored without a new roster check, matching how the tree already tolerates a later-retired owner.

## Consequences and limits

- Undoing an edit writes the earlier owners back without a new roster check. They were valid when authored, and the tree already tolerates a later-retired owner.
- The rules refuse more than strictly needed. For example, renaming a goal that lost a dependency in an archive makes that archive stale until the rename is undone.
- Undoing a removed wanted item applies the same owner rule as saving one: the owner must be an active character of the workspace. The catalog check is not repeated; the item was in the catalog when the entry was first saved.
- Workspace import, merge and the demo workspace append the same authored events, so those goals and wanted items appear in the list like hand-entered ones. A large merge can push earlier entries out of the 50.
- The reducer replays history when first registered. Entries older than 7 days are kept in the model but hidden by the query.
- `RecentChanges` is removed on `WorkspaceDeleted`. There are no new streams, so workspace deletion needs no new index entry. The list is not part of workspace export or import.
- The Undo toast appears after archiving a goal and after removing a wanted item. It finds the new entry through the live query. Other saves use the Settings panel.
- Refusal messages from the command are English only, as for other commands.
