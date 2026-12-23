# 0291 — Own loot from Gargul and RCLootCouncil Classic

**Status:** Implemented for B-487. The upstream writers were reviewed; the realm qualification of RCLootCouncil Classic winner keys remains unverified.

## Source and scope

Use the bounded literal SavedVariables reader: UTF-8, at most 12 MiB, no Lua execution. The table reflects the scout's upstream review and the source pins in [ADR 0219](0219-raid-loot-history-import.md). No upstream implementation, assets or player files were copied; parser fixtures are synthetic.

| Source pin | Read subset |
| --- | --- |
| [Gargul v8.1.4 (`5c684f2`)](https://github.com/papa-smurf/Gargul/tree/5c684f2e094f42ad095994d7153da736449b3189) | `GargulDB.AwardHistory[checksum]` uses `awardedTo`, numeric `itemID`, Unix `timestamp` and the `OS` flag. `received` is not proof of ownership, and the optional item link does not supply the ID. Instance, response and note are not part of this writer's layout and are ignored if present. `GargulDB.SoftRes.SoftReserves` is an array of recipient rows with a `name` and an integer `Items` array. `SoftRes.HardReserves` is ignored. |
| [RCLootCouncil Classic 1.6.0 (`76647f1`)](https://github.com/evil-morfar/RCLootCouncil_Classic/tree/76647f15da4fa0562b75aef4728e26763368327c) | Ignore `RCLootCouncilDB` settings; the mainline history writer uses `RCLootCouncilLootDB.factionrealm["Faction - Realm"][winner][index]`. Read `id`, the item ID from `lootWon`, the server-local civil date (`YYYY/MM/DD` or `d/m/yy`, interpreted as 20xx), and allowlisted instance and response labels. Strip difficulty at the last hyphen. Do not infer reserves from responses or voting. |

Follow the existing preview/confirm and [AdapterDrift](0192-adapter-layout-drift.md) flow. Incompatible checked shapes are refused before appending loot; drift records only fixed paths and types. Only active, unlinked characters already in the selected non-demo workspace can receive evidence. Explicit `Name-Realm` matches case-insensitively, ignoring realm whitespace. An explicit realm is never overridden by a fallback.

- **Gargul awards:** Require the realm-qualified `awardedTo` supplied by the writer on supported clients. An award with a short name is skipped.
- **Gargul soft reserves:** Match short names case-insensitively only when exactly one known character in the selected workspace has that name and is eligible. Short names occur in LootReserve and can occur in softres.it imports. Preview and confirmation report only the number of unmatched recipient rows, not their names or items.
- **RCLootCouncil Classic:** For a winner without a realm, use the realm from the `Faction - Realm` bucket. This is a deliberate exception to [ADR 0219](0219-raid-loot-history-import.md): AceDB identifies where a copy was saved, not necessarily the recipient's independently verified realm. Qualified keys take precedence and malformed buckets do not supply a fallback.

The server resolves the roster again on confirmation under [ADR 0276](0276-selected-workspace-integrity.md).

## Data and use

Raw files are not audited or persisted. Never store unmatched names, rows or identifiers; the unmatched Gargul count is returned only in the import UI, not persisted. Keep only the existing own-character ID, adapter, numeric item ID, civil date when supported, and allowlisted raid/instance and response labels. Drop RC and Gargul reserve notes, even those resembling allowlisted responses. Do not store raw item links, boss, guild, awarder, roster, vote, price or chat text. This does not require or change [Players Met opt-in](0256-players-met-opt-in.md).

`CharacterLootAddonEvidenceRecorded` appends evidence to the character stream. Identical uploads in the same workspace remain no-ops via the existing import batch receipt. Gargul awards retain the item/timestamp key. RCLootCouncil awards use a digest of the upstream entry ID per character. Gargul reserves use a digest of the item and the `SoftRes.MetaData.id` per character. The reserve date uses `raidStartsAt`, then `importedAt`, then `updatedAt`; the same timestamp is the fallback session key if no ID is provided. A reserve without any usable metadata is undated, and identical items in such files coalesce for that character. Changes across sources are not reconciled. The read model keeps 250 awards and 100 historical reserves per character, newest dates first, and the importer rejects more than 5,000 distinct matched rows per file. `LootAddonCostObserved` records input bytes per adapter without overwriting first-party memory/CPU telemetry.

Show awards and reserves separately in **Loot received**. Link same-character, same-item awards from gear targets and wanted items. Neither award nor reserve evidence changes holdings, raid attendance, or manually planned reserves. Workspace deletion clears projections through the existing removal events.

## Export

`lootAddonHistory` is an optional, private workspace-backup section, not a shareable report or addon export ([B-476](../product/BACKLOG.md), [threat review](../security/threat-review.md)). ADR 0277 was not present. Restore rebinds each owner through the backup character mapping and validates the bounded rows. Like completed own-character transfer history, this is restored into a new workspace and explicitly excluded from selective merge so it cannot displace existing bounded history. Do not include file digests or per-adapter cost readings in the new portable section.

## Group award history (R7-09)

Groups → Loot rules uses the same literal reader and pinned layouts on the player's own file, but considers awards only. Match in memory against the selected workspace's active private member labels (enter `Name-Realm` to make a label match). Use the same case-insensitive names, realm whitespace handling, and Classic bucket fallback as above. Ambiguous matches are dropped, as are unmatched winners. Return only counts; don't persist the uploaded file, unmatched rows, or the labels used to match.

Confirmation resolves members and rules again. Future-dated awards are counted separately and skipped until the start of their civil day, without retaining a decision ID. `LootDecisionsImported` records one batch of new awards with member IDs, item IDs, civil dates, an allowlisted instance if known, and the source addon. It records no candidates, clause claim, private reason or raw link. The displayed clause names the source. The rule citation is the version in force at the start of the award's civil day (midnight UTC as the comparison key), or absent; a day alone does not establish which rules applied after a change during that day. A known instance and day identify a raid for counters; without an instance we don't infer a shared raid. Imported awards count in the history and wins and can be voided; manual decisions remain separately editable.

The decision ID digests the existing addon record key (Classic entry ID or Gargul item/timestamp) with the workspace and resolved member ID. Voiding retains only the ID for deduplication, so a repeated upload does not undo a void. The normal decision limit applies; the workspace can retain up to 5,000 imported IDs, including voided ones. The private loot rules backup keeps visible imported decisions with the existing detached member ID semantics, and no void receipts or matching keys. Forgetting and re-adding a member gives them a new ID; restoring a backup also gives awards new, detached member IDs. After either action, re-importing adds those awards again when they match an active member. Unmatched awards may become eligible if the private member list changes.

### Setting the rule afterwards (#359)

The player can set the clause on imported awards that have none. The clause must apply under the version in force at the start of the award's civil day; without a version none can be set. We never infer a clause or add candidates. `LootAwardsClassified` records the decision IDs and one clause, and the command refuses the whole selection if any award does not fit. The rule citation stays as imported, so MS+1 counters do not change. A repeated upload keeps the clause because its ID is already known. The backup's existing clause field carries it; restore checks it against the rules in the file and appends the event after the import. Older backups restore as before.

A wrong clause can be corrected to another one that applies, but not cleared. The command carries the clause the player saw and refuses the awards if it has changed since. A correction is another `LootAwardsClassified` event, and the latest one wins.

Follow-up: verify both adapters with consented, minimized live samples, especially the realm qualification of Classic winner keys. No backfill or rewrite of existing evidence is performed.
