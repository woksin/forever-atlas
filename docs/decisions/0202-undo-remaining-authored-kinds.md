# ADR 0202: Undo for the remaining player-entered kinds

**Status:** Accepted (B-407); verification pending. Not built, tested or run.

Extends [ADR 0179](0179-undo-recent-changes.md) (undo and Recent changes) and [ADR 0189](0189-bulk-edit-and-group-undo.md) (group undo). The rules of both stand: an undo appends compensating events, removes no history, is exact or refused, and never touches an observation.

## Decision

- **One list, same two commands.** Settings → Recent changes also lists reminders, restock profiles, mail routing rules, item reserves, week blocks, character roles, character archiving, character links and sell keep rules. `UndoChange` and `UndoChanges` undo them. There is no new screen and no new command.
- **A journal per stream.** These kinds are not on the workspace stream; each lives on a stream of its own (a reminder, a block, a rule, a reserve, a restock profile, a character, the sell preferences). A new read model, `StreamChanges`, is reduced on each such stream. Like `RecentChanges` it keeps its own copy of the authored state, advanced with the reducers of the real read models, and records for each change the state before it. It keeps the last 10 entries of its stream.
- **Character links stay on the workspace stream.** `CharacterIdentitiesLinked` and `CharacterIdentitiesUnlinked` are workspace events, so `RecentChanges` lists them.
- **The row names its stream.** `RecentChangeRow` gains `StreamId`, `Label` and `OtherCharacterId`. `UndoChange` gains an optional `StreamId` and `UndoChanges` an optional `StreamIds`; the screen passes what the row carries. The commands are still keyed by the workspace, and a journal is used only when it belongs to that workspace.
- **Entry IDs are still event sequence numbers.** They are unique across streams, so the merged list sorts by ID and a group undoes newest first across streams.
- **Compensating events go to the stream of the change**, followed by `StreamChangeUndone` on that stream, which marks the entry as `ChangeUndone` does on the workspace stream.
- **Group undo is unchanged in shape.** `UndoChanges` decides each change with the same code as the single undo, against the state the earlier compensations would leave, folded with the `StreamChanges` reducers. One refusal means nothing is appended. A group may mix workspace and stream changes.
- **No authorization attribute or policy**, as in ADR 0189.

## What each undo appends

| Change | Undo appends | Notes |
| --- | --- | --- |
| Reminder created (one-off or repeating) | `ReminderCreationUndone` (new) | The reminder leaves Agenda. |
| Reminder snoozed, closed or stopped, occurrence done or skipped | `ReminderChangeUndone` (new) | Carries the earlier due time and snooze; the reminder is open again. |
| Week block placed | `WeekBlockRemoved` | |
| Week block moved or resized | `WeekBlockMoved` | With the earlier day, start and length. |
| Week block removed | `WeekBlockRestored` (new) | Carries the block and the time it was placed. Refused when its character is no longer in the workspace. |
| Mail routing rule added | `MailRoutingRuleRemoved` | |
| Mail routing rule changed | `MailRoutingRuleUpdated` | With the earlier values. |
| Mail routing rule removed | `MailRoutingRuleRestored` (new) | Carries the rule and the time it was first added, which orders rules of equal priority. Refused at the rule limit. |
| Item reserve set, changed or cleared | `ItemReserveSet` | With the earlier quantity and earmark. A reserve that was never set comes back as a cleared one, which is how the app stores "no reserve". |
| Restock profile saved (also a save of the same targets, which moves the save time) | `RestockProfileSaveUndone` (new) | Carries the earlier targets and their save time, so the shown age of the targets is exact. No earlier profile means the profile is removed. |
| Character roles set | `CharacterRolesSet` | With the earlier roles. Refused when the character is archived or linked away, as setting roles is. |
| Character archived | `CharacterRestored` | |
| Character linked | `CharacterIdentitiesUnlinked` and `CharacterIdentityReleased` | The same two events as unlinking by hand. Refused when the link no longer stands. |
| Sell keep rule added or removed | `SellKeepItemChanged` | With the opposite value. |

New events exist only where an existing event would stamp a new time on something the player sees or that orders rows.

## Listed but not undoable

- **Restoring an archived character.** Archiving again would give a new archive time.
- **Removing a character link.** Linking again would give a new link time, and imports made in between were recorded on the alias.
- **Any entry an undo created** (no redo), as in ADR 0179.

## Refusals

The ADR 0179 reasons apply: already undone, older than 7 days, a later change to the same thing, or no longer in the list. A later change to the same reminder, block, rule, reserve, profile, roles, archive state, link or keep rule makes an entry stale; undo the later one first. Roles and archive state of one character do not block each other.

## Bulk edit

Bulk close and snooze on Agenda and bulk copy, move and remove on Inventory → Restock now end with the "Undo all" toast of ADR 0189. A saved change that records no entry (for example snoozing an occurrence that has already passed on) means no "Undo all"; the notice points to Recent changes.

## Not in scope

Gold, collection, reputation and gear goals, saved views and notes are still neither listed nor undoable.

## Concurrency

- Read protection is on for the project (`CratisReadProtection` is `On` in `ForeverAtlas.csproj`). The undo commands take `RecentChanges`, `GoalTree`, `WantedList`, the goal books and `WorkspaceContents` as handler parameters, and read each journal and each `CharacterDetail` through `IDecisionReads`. Those are the reads the framework guards through the commit, on the workspace stream and on every stream a journal or character was read from. No concurrency scope is built by hand; no other command in the app does.
- **Not guarded:** the mail routing rule count used when a removed rule is restored. It is a query over many rule streams, which a key-based decision read cannot express. Two restores at the same moment at the limit could leave one rule too many. Accepted for a single local player.
- Whether the guard refuses a concurrent second undo has not been proven against Chronicle; nothing here was run.

## Group undo and dependent state

Inside one group, each decided event is also folded into what later decisions read: `CharacterRestored`, `CharacterIdentityReleased` and `CharacterRolesSet` with the reducers of `CharacterDetail`, and a removed or restored mail routing rule into the rule count. So undoing an archive or a link and then a role change or wanted item of that character works in one group, and undoing a new rule frees a slot for a restore later in the same group.

## Deleted workspaces

A journal is reduced on its own stream and cannot see that its workspace was deleted. Deleting a workspace now removes every journal that names it. A stream that got no removal when its workspace was deleted before this change (a rule removed earlier, for example) can still get a journal when the read model is first built. Such a journal is never used: the list and both commands accept a journal only for an active workspace it belongs to. The rows stay stored and unreachable; nothing purges them.

## Consequences and limits

- Undoing a link leaves what imports recorded on the kept character while the link stood. This is what unlinking by hand does.
- An undone item reserve gets a new internal set time. That time is not shown, exported or used.
- The list shows at most 100 rows. The workspace stream keeps 50 entries and each other stream 10.
- Role and keep rule events do not name the workspace. Their journals are placed by ID: a character of the workspace, or the workspace's sell preferences. The list query therefore also observes journals without a workspace from other workspaces and filters them out.
- Changes written by workspace import, merge, the demo workspace and the raid prep "add to restock" action appear in the list, as goals written by import already do.
- A reminder whose creation was undone, and a removed block or rule, keep their stream. Workspace deletion removes the journals with the rest.
- Events appended before this change are folded when the new read model is first built, so earlier changes inside the 7 days appear without a correlation ID.
- `StreamChanges` is one more reducer on every stream of these kinds. Its cost on a large workspace is not measured.
- No fixtures, no game data, no export or import change.
- Not built, tested or run. No specs were added. The Arc proxies for the changed commands and query are not regenerated.
