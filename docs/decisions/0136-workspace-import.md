# ADR 0136 — Workspace import

**Status:** Accepted

## Context

Settings offers a portable workspace download (`WorkspaceExport`, schema 2): account snapshots, a bounded item catalog, world buff timer events, and optional trailing sections for drop targets, gear sets, restock profiles, mail routing rules, deal preferences and notification delivery. Nothing read the file back. Several ADRs note that "workspace import does not restore" their section.

## Decision

**Always a new workspace.** A file is imported into a workspace of its own. Nothing is merged into an existing workspace: a merge would need a conflict rule per section, and a wrong one silently overwrites what the player entered.

**What is restored.** Everything the file holds:

| Section | How |
|---|---|
| `accountExports` (characters with their sections, item catalog pages, world buff timer pages) | Through `ImportAccountExport`'s validator and `Handle`, unchanged. What the account importer refuses, workspace import refuses. |
| `dropTargets` | `DefineDropTarget`, then the hand-counted attempts and the obtained mark. |
| `gearSets` | One `GearSetsObserved` per addon and character. |
| `restockProfiles` | `RestockProfileSaved`, checked with `SaveRestockProfileValidator`. |
| `mailRoutingRules` | `DefineMailRoutingRule`. |
| `dealPreferences` | `SetDealThresholds`, then one `SetDealItemExclusion` per excluded item. |
| `notificationDelivery` | `NotificationDeliveryPreferencesSet`. |

Each entry is checked by the validator of the command the screen uses and becomes the event that command records. Import adds no event types and no second definition of what is valid.

**What is not restored**, because the export does not hold it: character sections the export leaves out (mail, auctions, recipes, lockouts, reputation, talents, quests, attunements, instance entries), the loot log, farm sessions, goals, saved production plans, reservations, ledger entries, corrections, notes, import history, alert history, the watchlist, advisor state, connector pairing and browser-local settings. The preview says so and points to re-importing SavedVariables. Adding one of these is a change to the export first; import then needs the section added to `WorkspaceImportFile.HandledSections` and to the plan.

**Ids are remapped.** Character ids derive from workspace, account alias and source key, so they differ in the new workspace. Sections that name a character by id (restock profiles, mail routing destinations, drop attempts) could not be mapped from a schema 2 file as it was. The export now writes `characterIdentities` (old character id, account alias, source key), an optional trailing section; the schema version stays 2. Drop targets and mail routing rules get new ids derived from the new workspace and their old id.

An entry that is valid but cannot be mapped is left out and counted in a warning, never guessed:

- a restock profile or mail routing destination whose character the file does not identify (always the case for files written before this ADR, except characters first seen without a source key, whose key is their old id);
- gear sets whose character key is missing from the file or belongs to more than one account in it;
- a mail routing rule that follows a saved production plan, since saved plans are not exported.

Hand-counted drop attempts and obtained marks are the player's own numbers; they are kept without a character when the character is not identified, with a warning.

**Strict validation, all or nothing.** The file is refused as a whole when it is over 16 MB (the cap the other uploads use, checked in the browser and on the server), is not JSON, repeats a top-level section, lacks `schemaVersion` or `accountExports`, has a schema newer than this version reads, is a demo export, or holds one entry its command's validator refuses. Top-level sections this version does not know are listed in the preview and not imported.

**Preview before commit.** `PreviewWorkspaceImport` builds the same plan the import builds and returns counts per section, warnings and unknown sections. It appends nothing. `ImportWorkspace` builds the plan again from the same text and appends every event in one operation, so the file is either imported completely or not at all.

**Idempotency.** The new workspace's id is derived from the SHA-256 of the file text. Importing the same file again resolves to the same workspace: the command finds it, appends nothing and returns its id, and the screen offers to open it. If that workspace was deleted, the import is refused; a deleted workspace is not brought back. Two exports of the same workspace are different files (batch ids are generated per export) and make two workspaces, which is intended.

**Transport.** No new HTTP endpoint. Both steps are model-bound Arc commands that carry the file text in a `[NotAudited]` property, as `PreviewSavedVariables` and `ImportGearSets` do, and so sit behind the same request handling as every other upload. The export download keeps its loopback check.

**Timestamps.** Entered state keeps the time it was entered (`DefinedAt`, `SavedAt`, attempt days, gear set import time) by setting `Occurred` on the appended event.

## Consequences

- A workspace can be moved between installations or restored after deletion with its user-entered rules intact, provided the file was written after this ADR.
- Files written before this ADR import with their characters, catalog, drop targets, gear sets, deal and notification preferences; restock profiles and mail routing rules are reported as left out.
- A demo workspace cannot be imported; loading the demo again is the supported path.
- The whole import is one append. A file near the size cap produces a large append; the account importer has the same property per batch.
- Server refusal messages are English, as in the other import slices; the screen's own text is localized.
- The statements "workspace import does not restore…" in ADRs 0130 and 0134 and in the gear set, restock and mail routing notes are superseded by this ADR.

## Amendments after review

- **Transport.** Both commands sit behind `WorkspaceImportBoundary`, a middleware registered before the command endpoints. It matches the slice's route prefix and, before the body is read, requires POST, a direct loopback connection (`LocalRequest.IsDirectLoopback`), this app's own origin (`LocalRequest.IsSameOrigin`) and a JSON body of at most twice the file cap plus 4 KB (`LocalRequest.LimitJsonBody`, which the advisor boundary now calls too). Like the export download, import is therefore unavailable through a proxy or a container bridge.
- **Caps before objects.** `WorkspaceImportLimits` caps every array section on the parsed JSON before deserialization: 1024 account snapshots, 200 characters per snapshot and 5000 in the file, 5000 identities, gear set lists and restock profiles, 500 drop targets with 5000 attempt rows each, 200 gear sets of 20 slots, 100 restock items, 500 mail rules of 200 items, 500 excluded deal items, 32 deal kinds. A plan of more than 100 000 events is refused. Arrays nested inside an account snapshot are bounded by the account importer's validator and the file size.
- **Drop attempts.** Rows are summed per mapped character and UTC day and recorded as one event per character and day, in time order. Each character's running total must stay between zero and the limit `RecordDropAttempts` enforces after every day, so one character's correction cannot be offset by another's and the read model's daily sum cannot overflow.
- **Identities.** A repeated old character id, two old ids for one character, or an identity that contradicts the id a character was exported under refuses the file. Two restock profiles resolving to one character refuse the file.
- **Sections added to the export since (ADR 0132, 0139).** Outgoing mail and currency balances are per-character observed sections inside the account snapshots; they are restored as exported through the account importer. No user-authored top-level section was added.

