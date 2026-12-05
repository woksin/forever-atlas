# ADR 0209: Place notes and waypoint text

**Status:** Accepted for the B-425 app slice; build, generated proxies, specs and live client behavior are unverified. Addon capture is a design only.

## App decision

Farming → Place notes lists notes by zone in the selected workspace. Create, edit and remove are manual; the note is the player's record, not a discovered source or a verified map location. A zone and note are required. X and Y are independently nullable percentages in the inclusive range 0–100; zero is a real coordinate and a missing axis stays blank. There is no shipped map data. Screens and copy controls are in English and Norwegian Bokmål.

A note may link to an account goal by its workspace goal ID, or an item by its positive numeric item ID (which need not be observed). These notes appear on the existing goal and item cards. Rares, vendors and farm spots have no trusted Atlas entity directory or card IDs; they use a player-entered label within their kind, and the linked entity page filters to that kind and label. Labels do not imply canonical identities. Archiving a goal leaves its notes visible under their zone and editable or detachable; it does not move or delete any note.

A note with both axes has a **Copy as /way line** action. The app formats `/way <zone> <x> <y> <note>` using invariant decimals, collapses whitespace, and removes control and format characters, chat markup pipes and command separators from the copied label (not from the saved note). The copied line is capped at 240 UTF-8 bytes by trimming the label without cutting a Unicode code point. Zone input cannot contain those characters. No chat message or waypoint is sent by Atlas. The player supplies the zone name their TomTom client recognizes and pastes the text themselves.

## State, portability and parity

`PlaceNoteSaved` and `PlaceNoteRemoved` use the `WorkspaceId` stream with a note UUID in the payload. `PlaceNoteBook` folds them, keeps up to 500 active notes and is cleared with the workspace. Commands read the workspace, book and (for a changed goal attachment) the goal tree, using the project's model-bound read protection. No command authorization policies are added. Command audit details exclude the authored payload.

The optional schema-2 workspace section `placeNotes` carries a note ID, its details and its last-save time. Restore assigns new workspace-scoped IDs, preserves the last-save time and remaps goal references. A note whose goal was already archived at export is exported detached rather than with a dangling link. A file reference to a goal absent from the file is invalid; if a goal is not recorded during restore or selected/resolved on merge, the dependent note is left out with a warning. Item IDs and player labels carry over unchanged. There is no transfer of deleted notes, clipboard text or journal history.

Merge follows ADRs [0161](0161-workspace-merge-import.md) and [0200](0200-export-saved-plans-and-currency-history.md): skip, or add only new entries. Match on normalized zone, nullable coordinates and attachment (goal ancestry/name path for a goal); the trimmed note text distinguishes identical entries from differences. A differing live entry is not overwritten. Same-file idempotency, section limits and a guarded compare-and-append follow the existing merge path. The placed count reflects the notes actually restored or merged.

MCP `list_place_notes` uses the same workspace read and the existing read-only grant, deadline, audit and 20-row pagination. A missing axis is unknown, and zone, note and attachment key are clipped and fenced as untrusted text. The tool does not produce a command or write a note.

Recent changes and undo are deferred. Exact-or-refused undo under [ADR 0202](0202-undo-remaining-authored-kinds.md) would need the before-image and original save time, a compensating event or explicit time restoration, and changes to single/group undo, replay, caps and stale-entry checks. The save and remove events are not journal entries.

## Deferred `/atlas here` import shape

After B-007 verifies what the game client can actually report, a versioned, optional `placeNotes` array in the **addon account export** could carry entries like the following (not the workspace snapshot schema):

```json
{
  "captureId": "stable-per-capture-key",
  "capturedAt": "2026-01-01T12:00:00Z",
  "sourceCharacterKey": "character-key-in-this-account-export",
  "mapId": 123,
  "zone": "Client-reported zone name",
  "x": 32.5,
  "y": null,
  "note": "Player's text"
}
```

`capturedAt` is the capture time, not the export/import time; optional map ID and coordinates come only from the client's observation of the player's own position. A missing map ID or axis is `null`, never a default zero, and a missing zone needs player review before it can become an app note. The account alias, source character key and capture key are the dedupe inputs within the selected workspace; re-exporting or retrying must not create another note or overwrite a later app edit. A verified importer should preview/validate the entries with the app constraints, report missing or unusable data separately, and land accepted rows as unattached notes with capture provenance kept distinct from the authored app note. Later manual attachment uses the same app picker. Exact client fields, addon UX, ingestion and provenance persistence are all deferred; no Lua, account parser or addon schema changes are part of this decision.
