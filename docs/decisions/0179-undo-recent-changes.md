# ADR 0179: Undo for player-entered changes and the Recent changes list

**Status:** Accepted (B-373); verification pending. Not built, tested or run.

## Decision

- Undo never deletes or rewrites events. `UndoChange` appends the event that writes the earlier authored state back, followed by `ChangeUndone`. Both go on the workspace stream in one append.
- `RecentChanges` is a reducer on the workspace stream. It folds the existing goal tree and wanted item events and keeps the last 50 changes. Each entry has the sequence number of its event as ID, the time, the kind, a target key (one goal or one owner/item pair) and the authored state before the change.
- A reducer sees only the event and its own state, so `RecentChanges` keeps its own copy of the current goals and wanted items to know the state before each change. The goal copy is advanced with `GoalTree.Reduce`, so both follow the same rules. This costs a second copy of the goals (at most 200) and wanted items (at most 500) per workspace. The alternative was a "before" payload on every authored event, which would change existing events and commands.
- An entry can be undone only while it is the latest entry for its target, is at most 7 days old, has not been undone, and its target is still where the change left it. Otherwise the command refuses with the reason. This is what stops an undo from overwriting something the player entered later. Because a later change to a target is always newer than an earlier one, the 50-entry cut can never hide a superseding change.
- The compensating event is an ordinary change. It gets its own entry (marked as an undo), and undoing that entry redoes the original change.
- The list length (50) and the window (7 days) are constants in v1. B-373 asks for settings; that is follow-on work.

## v1 scope

| Change | Undo appends |
| --- | --- |
| Goal defined | `AccountGoalArchived`. Refused once the goal has sub-goals. |
| Goal renamed | `AccountGoalRenamed` with the earlier name |
| Goal edited (target, owners, deadline) | `AccountGoalEdited` with the earlier values |
| Goal moved or dependencies changed | `AccountGoalLinked` with the earlier links, if they still fit the tree |
| Goal marked done | `AccountGoalCompletionMarked` (not done) |
| Goal archived | `AccountGoalsRestored` (new) |
| Goal restored | `AccountGoalArchived` |
| Wanted item added | `WantedItemRemoved` |
| Wanted item changed | `WantedItemSet` with the earlier target and note |
| Wanted item removed | `WantedItemSet` with the earlier target and note |

Listed but not undoable: clearing a goal's done mark. The reducer stamps the mark with the event time, so the earlier time cannot be written back; the player marks the goal done again instead.

Not in the list and not undoable in v1: reminders, restock profiles, mail routing rules, item reserves, week blocks, character roles, character links and archive, sell keep rules, gold, collection, reputation and gear goals, saved views and notes. Their events live on other streams (character, rule, block or composite IDs). A workspace-keyed reducer cannot fold them, so each needs its own before-state capture. The Settings panel names these as not covered.

Imported observations are never in the list. Only the authored events above are folded.

## Restoring an archived goal

Archiving removes the goal and its sub-goals from `GoalTree` and trims dependencies on them from the goals that remain. No existing event reverses this, so `AccountGoalsRestored` carries the archived goals as authored (including defined, edited and done-mark times and the deadline revision) and the dependencies that remaining goals get back.

`GoalRestoration.Decide` refuses when the parent goal is archived (restore the parent first), when the tree would exceed 200 goals or 6 levels, or when a goal with that ID is already in the tree. It leaves out links from restored goals to goals that no longer exist, and a returned dependency that would now create a cycle or exceed 10 dependencies. Owners and linked targets are restored as authored without a new roster check, matching how the tree already tolerates a later-retired owner.

## Consequences and limits

- Undoing an edit writes the earlier target and owners back without re-validating them against the current roster or linked gold and collection goals. They were valid when authored.
- Undoing a removed wanted item applies the same owner rule as saving one: the owner must be an active character of the workspace. The catalog check is not repeated; the item was in the catalog when the entry was first saved.
- Workspace import, merge and the demo workspace append the same authored events, so those goals and wanted items appear in the list like hand-entered ones. A large merge can push earlier entries out of the 50.
- The reducer replays history when first registered. Entries older than 7 days are kept in the model but hidden by the query.
- `RecentChanges` is removed on `WorkspaceDeleted`. There are no new streams, so workspace deletion needs no new index entry. The list is not part of workspace export or import.
- The Undo toast appears after archiving a goal and after removing a wanted item. It finds the new entry through the live query. Other saves use the Settings panel.
- Refusal messages from the command are English only, as for other commands.
