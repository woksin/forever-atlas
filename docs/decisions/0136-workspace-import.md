# ADR 0136 — Workspace import

**Status:** Accepted

## Context

Settings offers a portable workspace download (`WorkspaceExport`, schema 2): account snapshots, a bounded item catalog, world buff timer events, and optional trailing sections for drop targets, gear sets, restock profiles, mail routing rules, deal preferences and notification delivery. Nothing read the file back. Several ADRs note that "workspace import does not restore" their section.

## Decision

**Always a new workspace.** (Merging into an existing workspace was added later as a separate mode with its own rules, see [ADR 0161](0161-workspace-merge-import.md); this import is unchanged.) A file is imported into a workspace of its own. Nothing is merged into an existing workspace: a merge would need a conflict rule per section, and a wrong one silently overwrites what the player entered.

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

**What is not restored**, because the export does not hold it: character sections the export leaves out (mail, auctions, recipes, lockouts, reputation, talents, quests, attunements, instance entries), the loot log, farm sessions, goals, saved production plans (restored since [ADR 0200](0200-export-saved-plans-and-currency-history.md), except archived ones), reservations, ledger entries, corrections, notes, import history, alert history, the watchlist, advisor state, connector pairing and browser-local settings. The preview says so and points to re-importing SavedVariables. Adding one of these is a change to the export first; the section owner also needs to validate it and add it to the import plan.

**Ids are remapped.** Character ids derive from workspace, account alias and source key, so they differ in the new workspace. Sections that name a character by id (restock profiles, mail routing destinations, drop attempts) could not be mapped from a schema 2 file as it was. The export now writes `characterIdentities` (old character id, account alias, source key), an optional trailing section; the schema version stays 2. Drop targets and mail routing rules get new ids derived from the new workspace and their old id.

An entry that is valid but cannot be mapped is left out and counted in a warning, never guessed:

- a restock profile or mail routing destination whose character the file does not identify (always the case for files written before this ADR, except characters first seen without a source key, whose key is their old id);
- gear sets whose character key is missing from the file or belongs to more than one account in it;
- a mail routing rule that follows a saved production plan. Saved plans are exported since ADR 0200, but the rule is not yet pointed at the restored plan.

Hand-counted drop attempts and obtained marks are the player's own numbers; they are kept without a character when the character is not identified, with a warning.

**Strict validation, all or nothing.** The file is refused as a whole when it is over 16 MB (the cap the other uploads use, checked in the browser and on the server), is not JSON, repeats a property name anywhere (compared without regard to case, the way the reader binds names),  lacks `schemaVersion` or `accountExports`, has a schema newer than this version reads, is a demo export, or holds one entry its command's validator refuses. Top-level sections this version does not know are listed in the preview and not imported.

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
- **Caps before objects.** `WorkspaceImportLimits` caps every array section on the parsed JSON before deserialization: 1024 account snapshots, 200 characters per snapshot and 5000 in the file, 5000 identities, gear set lists and restock profiles, 500 drop targets with 5000 attempt rows each, 200 gear sets of 20 slots, 100 restock items, 500 mail rules of 200 items, 500 excluded deal items, 32 deal kinds. A plan of more than 100 000 events is refused. Arrays nested inside an account snapshot are capped on the parsed JSON too, with the limits the account importer's validator enforces (its constants are reused): 512 item info rows, 500 world buff timer events, 2000 loot windows with at most 128 sources and 128 items, 5000 rows per inventory, auction, equipment, profession, quest, reputation and attunement list (`ImportAccountExportValidator.MaximumSectionRows`), 31 empty slots, 500 currencies, 512 mounts, 100 mail expiries, lockouts and auction mail records, 200 standings and instance entries, 8 talent tabs of 60 talents, 8 recipe books of 320 recipes of 32 reagents, 40 world buffs, 1000 played-time snapshots, 64 outgoing mail records of 12 items, 512 challenge rows and 128 library books. Lists the validator leaves unbounded (quests, factions, attunements, known recipe ids) take the 5000 section row cap.
- **Drop attempts.** Rows are summed per mapped character and UTC day and recorded as one event per character and day, in time order. Each character's running total must stay between zero and the limit `RecordDropAttempts` enforces after every day, so one character's correction cannot be offset by another's and the read model's daily sum cannot overflow.
- **Identities.** A repeated old character id, two old ids for one character, or an identity that contradicts the id a character was exported under refuses the file. Two restock profiles resolving to one character refuse the file.
- **Sections added to the export since (ADR 0132, 0139).** Outgoing mail and currency balances are per-character observed sections inside the account snapshots; they are restored as exported through the account importer. No user-authored top-level section was added.


## Completeness audit (export-completeness track)

Nothing was added to the export or the plan. No new section, cap or event type; the audit found only gaps that need a design of their own. Findings:

**Character currency history (ADR 0139, `CharacterCurrencyHistory`).** Gap closed by [ADR 0200](0200-export-saved-plans-and-currency-history.md): the retained snapshots are exported as `currencyHistory` and a new-workspace import replays them with their observed times. A merge does not take them. The original finding follows. Restored implicitly, but only its newest entry. The export writes each character's latest observed balances as `currencyBalances` in the account snapshot. The account importer replays that as one `CurrencyBalancesObserved` (source taken from the exported `source`), and the history reducer builds a one-snapshot history from it. The older retained snapshots (up to 32) are not in the file, so a period comparison in an imported workspace has nothing to compare until new SavedVariables are imported. No section is added: a history section would carry observations the importer would have to replay as extra events per character.

**Workspace-owned auction scans (ADR 0141, `AuctionScanImportedIntoWorkspace`).** Not exported, and so not imported. The owned rows are per-item, per-market, per-source ask histories. Exporting them means writing the full `MarketSnapshotsObserved` payloads and market keys, which the file does not carry for any other purpose; the volume would also need its own caps against the 16 MB file limit. Remapping would only change the workspace id, but the shared market facts the scans belong to would be missing on a different installation. Re-import the Auctionator, Auction House Database or Auctioneer file into the new workspace; that records both the shared facts and the ownership event. Until then, the strict `DealsForWorkspace` query and Today's deal hint have no evidence in an imported workspace. Deal thresholds and exclusions are restored.

**Other user-authored or workspace-owned data added since this ADR.**

| Data | Round-tripped? |
|---|---|
| Notification quiet hours and grouping | Yes (`notificationDelivery`). |
| Goal deadline notification lead days (workspace override, ADR 0143 goal notifications) | Yes (`goalDeadlineLead`), written only when set; validated by `SetGoalDeadlineLeadValidator` (1–365). |
| Browser notification opt-in, per-category toggles, browser permission, delivery and alert history | No, by design. Opt-in and category toggles are browser-local (`localStorage`), not workspace state; permission belongs to the browser. |
| Mail routing rules (define, update, remove) | The current rules, yes. Their change history is not kept. |
| Deal thresholds and exclusions | Yes. |
| Outgoing mail, currency balances, played time, mounts, world buffs | Yes, inside the account snapshots. |
| Storage capacity and free-slot observations ([ADR 0144](0144-storage-advisor.md)) | No. The next SavedVariables import restores them if the source reports them. |
| Add-ons marked as not wanted | Yes (`addonNotWanted`): current add-on names only, up to 600, restored in a new-workspace import. Not merged. |
| Connector add-on load-out readings | No, by design. Re-run the Connector scan to read the installed versions and per-character states again. |
| Connector character setting drift readings (`SettingDriftReported`) | No, by design. Re-run the Connector scan to read the allow-listed per-character key bindings and client settings again. |
| Connector macro library versions (`MacroLibraryObserved`) | Yes (`macroLibrary`): up to 16 sources and ten retained versions per source in private exports and stored backups. New-workspace import replays the versions in observation order per source, remapping character IDs and keeping opaque account IDs. Missing/unreadable status and available modified times and hashes round-trip. Not merged. Macro text is private; no local account names or paths are stored as source identifiers. |
| Connector screenshot listing (`ScreenshotListingReported`) | No, by design. Re-run the Connector scan to read names and last-modified times again. The match window is a browser preference, not workspace data. |
| Saved production plans and their step inputs (`PlanSaved`, `ProductionPlanStepInputsRecorded`) | Yes since [ADR 0200](0200-export-saved-plans-and-currency-history.md) (`productionPlans`): the plans that are not archived, as last computed, with their step inputs, ticked steps and the snapshot time. Rename and recompute history is not kept. |
| Retained currency snapshots (`CharacterCurrencyHistory`) | Yes since ADR 0200 (`currencyHistory`), in a new-workspace import. Not merged. |
| Gold goals, collection, reputation and gear upgrade goals | Yes, the open goals (see "Goals" below). |
| Goal tree (ADR 0143) | Yes, the goals in the tree now (see "Goals" below). |
| Reminders, sell thresholds and keep items, watchlist, price source preferences, planning and leveling preferences, accessibility preferences | Yes, the current state (see "Player settings" below). |
| AI privacy settings and advisor credentials | No, by design. They are app-scoped and security-sensitive; a credential never leaves the machine in a file, and a file never changes consent. |
| Crash report consent and reports | No, by design. They are app-scoped, not part of the workspace (ADR 0135). |

New feature sections declare a discovered `IWorkspaceBackupSection` owner for export, the import cap, validation and restore. `WorkspaceImportFile.HandledSections` still lists the built-in envelope; the reader also recognizes each discovered owner's name. Add preview text in English and Norwegian Bokmål.

## Goals

Five trailing sections, all optional and absent when empty: `goldGoals`, `collectionGoals`, `reputationGoals`, `gearUpgradeGoals`, `accountGoals`. The export writes the current state only: open gold goals, open collection targets (with the manual acquired mark), open reputation goals, the open gear upgrade goal per slot, and the goals in the tree with parent, dependencies, owners, deadline and done mark. Closed, superseded and archived goals, and their events, are not exported; archiving removes a goal from the tree, so an archived goal is not current state. Schema version stays 2; no event type changes.

**Caps** (checked on the parsed JSON before deserialization): 50 gold goals, 200 collection goals, 10 000 reputation goals, 20 000 gear upgrade goals, 200 tree goals with at most 20 owners and 10 dependencies each. The 100 000 event cap applies.

**Validation.** Gold: `SetGoldGoalValidator` and `SetGoldGoal.Handle`. Collection: `SetCollectionGoalValidator` and `Handle`. Reputation and gear: `SetReputationGoalValidator`, `SetGearUpgradeGoalValidator`. Tree: `DefineAccountGoalValidator` and `DefineAccountGoal.Handle` against the tree built so far, then `LinkAccountGoalValidator` and `LinkAccountGoal.Handle` for the dependencies, so targets, owners, depth (6), duplicate dependencies, cycles and the goal cap are the commands' own. The two graphs are checked apart: parents (one parent, no loop, defined parents first) and dependencies (no loop, linked dependencies first). A parent may wait on its own child, as the tree allows. The whole graph is validated first, with a placeholder character for any owner the file lacks, so leaving a goal out afterwards cannot hide an invalid target, link or depth. A refused entry refuses the file.

**Ids.** Gold goal and tree goal ids become new ids derived from the new workspace and the old id. Characters go through the character mapping. A tree measure of kind gold follows its gold goal to the new id. A measure that names a gold goal the file does not hold refuses the file (a dangling reference is never imported). If that gold goal is in the file but was left out for want of a character, the tree goal is left out with it. Collection targets are identified by kind and catalog id, which are not workspace ids, and are kept as they are.

**Refused files.** Duplicate property names anywhere in the file, duplicate goal ids, a gold, collection, reputation or gear duplicate (same kind and id, character and faction, character and slot), a parent or dependency that is not in the file, a measure naming a gold goal not in the file, a parent loop, a dependency loop (including a goal waiting on itself), depth over 6, repeated owners or dependencies, and empty ids.

**Left out, with a warning.** A goal for a character the file does not identify is left out (gold goals, reputation, gear, tree goals), as restock profiles are; a tree goal that sits under or waits on a left-out goal, or measures a left-out gold goal, is left out with it (transitively), so the tree never has a dangling link. Gold goals of removed characters are the realistic case.

**Replay order.** Tree goals are defined parent-first (no dependencies in the defined event), then `account-goal-linked` events carry each goal's dependencies, dependency-first, then the done marks, in the same append as the rest; the entered time is kept in `Occurred`.

**Preview.** One line per goal kind with restored and skipped counts, and three warnings, in English and Norwegian Bokmål.

## Player settings

Seven more trailing sections, all optional and written only when non-empty: `reminders`, `sellPreferences`, `watchlist`, `priceSourcePreferences`, `planningPreferences`, `levelingPreferences`, `accessibilityPreferences`. Current state only: open reminders (a completed one is done; its snooze is kept), sell thresholds when they differ from the defaults plus the keep items (fee and vendor evidence are observed and not exported), each watched item with its alert band (alert history and dismissals are not), the ranked price sources (absent on the default ranking), the planning preferences as last set, each character's chosen leveling preferences (skipped and deferred steps are not) and the accessibility display preferences. Schema version stays 2; no event type changes; all seven have backup section owners. AI privacy settings, advisor credentials and crash report consent are not exported (app-scoped and security-sensitive).

**Caps** (on the parsed JSON before deserialization): 5000 reminders, 5000 keep items, 5000 watchlist entries, 32 price sources, the number of activity kinds for each planning kind list, and 5000 characters of leveling preferences. The 100 000 event cap applies.

**Validation, before any entry is left out.** Reminders: `CreateReminderValidator`, and `SnoozeReminder.Handle` for a snooze (checked against the reminder's own creation time). Sell: `SetSellThresholdsValidator`, `SetSellKeepItemValidator`. Watchlist: `AddWatchlistItemValidator`, then `SetWatchlistAlertThresholdValidator` and `Handle` for the band. Price sources: `SetPriceSourcePreference.Provide` against this installation's provider registry, so a source it cannot rank refuses the file. Planning: `SetPlanningPreferencesValidator`. Leveling: `SetLevelingPreferencesValidator`. Accessibility: `SetAccessibilityPreferencesValidator`. The planning model version is the importing version's own.

**Ids.** A reminder gets a new id derived from the new workspace and the old one. Watchlist and preference streams are derived from the new workspace. Characters (reminder owner, leveling preferences) go only through the existing character mapping. Item ids and market keys are game and market identifiers, not workspace ids, and are kept.

**Refused files.** A duplicate reminder id, keep item, watchlist entry (same market and item) or leveling character; a repeated planning kind; a keep or watchlist item below 1; a price source the registry cannot rank; and anything a validator refuses. References to other entries in the file do not exist in these sections.

**Left out, with a warning.** A reminder or leveling preference for a character the file does not identify is left out, as restock profiles are.

**Preview.** One line per section with restored and skipped counts and two warnings, in English and Norwegian Bokmål.
