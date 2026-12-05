# ADR 0189: Bulk edit on list screens and one Undo for a group of changes

**Status:** Accepted (B-374); verification pending. Not built, tested or run.

## Decision

- **No bulk events.** A bulk edit runs the existing single-row command once per changed row, one after the other, from the browser. The event log holds the same events as if the player had made each change by hand. Export, import and every read model are unaffected.
- **Preview first.** The player ticks rows, picks an action, and sees a table with each row's value before and after. A row the action would not change is listed with the reason and is not saved. Nothing is saved until the player applies the preview.
- **Stop at the first refusal.** If a command is refused, the run stops. The dialog names the row, shows the refusal and says how many saves went through. Rows saved before it stay changed. The alternative, one server command that takes every row, would need a new command per screen and would duplicate each single-row rule.
- **Only authored rows can be ticked.** A tick box is shown only on a row the player entered. On Agenda that is reminders; timers, mail, repair and goal rows have none. On the restock table the tick selects the saved target; the observed quantities on the same row are never edited.
- **One Undo is a new command, not a new event.** `UndoChanges(WorkspaceId, long[] ChangeIds)` undoes several entries of the recent changes list (ADR 0179) in one append. It appends, per change, the same compensating event and `ChangeUndone` that `UndoChange` appends.
- **All or nothing, same refusals.** `UndoChanges` takes the changes newest first. Each is decided by the same code as `UndoChange` (`UndoChange.Decide`), against the state the earlier compensations in the group would leave. That state is folded with the read models' own reducers (`RecentChanges`, `GoalTree`, `WantedList`), so the simulation follows the same rules as the append. If any change is refused, the command appends nothing and returns that reason.
- **Why newest first.** A change is stale while a later change touches the same goal or wanted item. Inside a group, a later change can touch an earlier one (archiving a goal touches the goals that depended on it). Undoing the later one first clears that, exactly as it does when the player undoes them one by one.
- **Group size.** A group holds at most 25 changes, half the 50-entry list. Each undo adds one entry and can push the oldest one out; with 25 the newest changes can always be undone before any of them is pushed out. If a change would still be pushed out before its turn, the command refuses. The bulk dialog therefore changes at most 25 rows in one step, or 12 where a row takes two saves.
- **The group is named by the browser.** After a bulk edit on goals or wanted items, a toast pairs each saved change with its entry in the recent changes and offers "Undo all" for 15 seconds. There is no batch ID in the log. The alternative was a batch ID on every authored event, which would change existing events and commands. The cost: after the toast closes, the changes can only be undone one by one under Settings → Recent changes.
- **Kinds without undo say so.** Reminders, restock profiles and saved views are not in the recent changes list (ADR 0179). Their preview shows a warning that the bulk change cannot be undone yet. No undo is offered for them.

## v1 scope

| Screen | Rows that can be ticked | Bulk actions | Commands issued | One Undo |
| --- | --- | --- | --- | --- |
| Goals | Every goal | Change owners (chosen characters, or the whole workspace); mark done; archive | `EditAccountGoal` (same target, deadline kept), `MarkAccountGoalCompletion`, `ArchiveAccountGoal` | Yes |
| Market → Wanted items | Every entry | Move to another character; remove | `SetWantedItem` for the new owner then `RemoveWantedItem` for the old one; `RemoveWantedItem` | Yes |
| Inventory → Restock | Every saved target | Copy to characters; move to a character; remove | `SaveRestockProfile`, once per changed character, with that character's whole profile | No |
| Agenda | Reminders only | Close (a repeating reminder stops); snooze one day | `CompleteReminder`, `SnoozeReminder` | No |
| Saved views (navigation) | Every saved view | Delete | None: one write to this browser's storage | No |

The character picker in a bulk action can be narrowed by character role (B-362) and shows each character's roles.

Rows a bulk action leaves alone, with the reason shown in the preview:

- Goal owners: the owners are already the chosen ones; "whole workspace" on a goal measured per character (level, reputation, profession skill).
- Goal done mark: already marked done, or already reached by observation.
- Goal archive: a goal whose selected parent is archived in the same step (it goes with the parent).
- Wanted item move: already with that character; that character already has the item (its target and note would be overwritten); the same item ticked from two characters.
- Restock copy or move: already with that character; the destination profile is full (100 targets). A destination target for the same item is replaced, and the preview shows the quantity it replaces.

## Not in v1

- Changing the character of a reminder: there is no single-row command for it.
- Changing character roles in bulk: roles belong to characters, and the roster is not one of the five list screens. Roles are used here to pick characters.
- Editing the scope or character of a saved view. A saved view can only be renamed or deleted.
- Undo for reminders, restock profiles and saved views. This needs those kinds in the recent changes list first (ADR 0179 follow-on).
- "Select all" and selection across workspaces.
- A group that survives the toast: Settings → Recent changes lists the changes separately.

## Consequences

- A bulk edit is not atomic. A refusal part-way leaves the earlier rows changed. Moves save the destination before they remove the source, so a refusal never loses a wanted item or a restock target; it can leave it in both places.
- A bulk edit of 25 goals fills half the recent changes list, and undoing it fills the other half.
- The "Undo all" toast depends on the recent changes query catching up with the saved commands. If an entry never appears, no toast is shown and the changes remain undoable one by one.
- `UndoChange` and `UndoChanges` share the decision code, so a rule added to one applies to both.
- No fixture, no game data, no new event, no change to export or import.
