# ADR 0218: Undo for GDKP entries, place notes and the PvP bonus-week note

**Status:** Accepted; implemented, verification pending. No build, specs or runtime checks were run.

Extends [ADR 0179](0179-undo-recent-changes.md), [ADR 0189](0189-bulk-edit-and-group-undo.md) and [ADR 0202](0202-undo-remaining-authored-kinds.md) to cover the authored changes from [ADR 0208](0208-manual-gdkp-ledger.md), [ADR 0209](0209-place-notes-and-waypoint-text.md) and [ADR 0214](0214-pvp-progress-observations.md). The Settings list, seven-day window, history bounds and two undo commands stay in place. There is no redo, history erasure, new bulk-edit action or change to MCP.

## Compensations

| Listed change | Original stream | Undo appends |
| --- | --- | --- |
| GDKP entry recorded | `LedgerEntryId` | Existing `LedgerEntryVoided`. |
| GDKP entry revised | `LedgerEntryId` | Existing `GdkpCashRevised` with the earlier character, raid name and date, direction and amount. |
| GDKP entry voided | `LedgerEntryId` | New `GdkpCashUnvoided` (`gdkp-cash-unvoided`, no payload); only a voided GDKP entry can be reactivated. The entry ID, raid date and all other authored fields remain unchanged. |
| Place note added | `WorkspaceId` | Existing `PlaceNoteRemoved` with the same note ID. |
| Place note edited or removed | `WorkspaceId` | New `PlaceNoteRestored` (`place-note-restored`) with the earlier ID, details and exact save time. A normal save would stamp a new time and could change the displayed order. |
| PvP bonus-week note set or cleared | `WorkspaceId` | Existing `PvpBonusWeekNoteSet` with the earlier date and text, or both null if there was no note. |

Each compensation is followed by `StreamChangeUndone` or `ChangeUndone` on its own stream. A compensation is listed as an undo and cannot itself be undone. The workspace journal keys place notes separately and the bonus-week note as a singleton. The GDKP journal shares the ledger's void fact, but does not list voids on other categories. Events that leave the authored record unchanged do not add an entry. Workspace imports that emit these authored events can appear in Recent changes, as with earlier kinds; observation imports are not undoable here. Place rows show the zone and PvP rows do not repeat the free-text note.

## Exactness and refusal

The journal records the state before and after. A later outstanding change on the same target blocks undo even if it returned to identical values. The handler also compares the recorded after-state with the keyed authoritative read model (including absence, the void flag or the save time as applicable). Both the journal and decision reads are protected through append as in B-407. The group handler decides newest first across streams, folding each compensation into journal and decision state before it considers the next entry. A refusal appends nothing for the group. Group lookup still has the existing journal limits and may refuse if an entry would be evicted before its turn.

An undo that would restore active GDKP cash for a named character refuses if that character has left the workspace, been archived or been linked away. The original ID must be usable on restore; the command does not detach or substitute a character. Voiding an entry does not need an active character. A place note cannot be restored over the note limit or newly reattached to a missing goal; an unchanged attachment may remain, as on normal saves. PvP note undo is limited to an active, non-demo workspace, as on normal set/clear. Existing refusal and observation policies are unchanged. The new list text and undo-specific refusals are localized in English and Bokmål.

## Backups and rollout

Portable backups remain snapshots. A reactivated GDKP entry, restored place note (including its save time), and restored PvP note are exported through the existing read models; voided entries and removed/cleared notes stay absent. Restore and merge still write the original creation/save/set events with existing ID remapping and merge rules; neither new fact nor the undo journals are serialized in backup files.

Integrators should verify that upgraded journal projections rebuild from retained history before relying on entries already present at upgrade, and that Arc regenerates the enum proxy. Replay of both compensations, snapshot round trips, simultaneous mutations and mixed-stream group undo were not exercised on this track.
