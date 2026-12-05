# 0291 — Own loot from Gargul and RCLootCouncil Classic

**Status:** Implemented for B-487; upstream layouts and live compatibility unverified for this implementation.

## Source and scope

Use the bounded literal SavedVariables reader: UTF-8, at most 12 MiB, no Lua execution. No `web_fetch` tool was available. The assumed award layouts and source pins come from the repository's prior upstream review ([ADR 0219](0219-raid-loot-history-import.md)); no upstream implementation, assets or player files were copied.

| Assumed source pin | Read subset |
| --- | --- |
| [Gargul v8.1.4 (`5c684f2`)](https://github.com/papa-smurf/Gargul/tree/5c684f2e094f42ad095994d7153da736449b3189) | `GargulDB.AwardHistory[checksum]`: `awardedTo`, `itemID`, Unix `timestamp`; fixed instance and response labels only when present. Separately, accept only the **assumed**, unverified `GargulDB.SoftRes.Reserves[recipient][index]` shape with `itemID` and optional Unix `timestamp` and instance. No other reserve layouts are inferred. |
| [RCLootCouncil Classic 1.6.0 (`76647f1`)](https://github.com/evil-morfar/RCLootCouncil_Classic/tree/76647f15da4fa0562b75aef4728e26763368327c) | `RCLootCouncilLootDB.factionrealm[bucket][winner][index]`: `lootWon` item link, server-local `date` (`yyyy/MM/dd`) and optional time, instance and response. No reserve writer is known, so do not infer reserves from responses or voting. |

Follow the existing preview/confirm and [AdapterDrift](0192-adapter-layout-drift.md) flow. Incompatible checked shapes are refused before appending loot; drift records only fixed paths and types. Only uniquely matched, active, unlinked characters already in the selected non-demo workspace can receive new evidence. Match literal `Name-Realm` case-insensitively, ignoring realm spacing only, against the observed character name and client realm. Do not use the folder or faction/realm bucket as the recipient realm, or infer from a unique short name. This preserves [ADR 0219](0219-raid-loot-history-import.md)'s identity rule: Forever files with realm-less award recipients will not import those rows. The server resolves the roster again on confirmation under [ADR 0276](0276-selected-workspace-integrity.md).

## Data and use

No other-player rows, names, identifiers or counts are stored or returned. Raw files are not audited or persisted. Keep only the existing own-character ID, adapter, numeric item ID, civil date when supported, and allowlisted raid/instance and response labels. A note is usable only if it maps to a fixed response label; no arbitrary note, item link, boss, guild, awarder, roster, vote, price, or chat text is stored. This does not require or change [Players Met opt-in](0256-players-met-opt-in.md).

`CharacterLootAddonEvidenceRecorded` appends evidence to the character stream. Identical uploads in the same workspace are no-ops via the existing import batch receipt (digest of file plus adapter); normalized rows deduplicate within each character and adapter using item, date/time and award-versus-reserve. Identical item/time rows can coalesce and changes across sources are not reconciled. The read model keeps 250 awards and 100 historical reserves per character, newest dates first, and the importer rejects more than 5,000 distinct matched rows per file. `LootAddonCostObserved` records input bytes per adapter in the workspace without overwriting first-party memory/CPU telemetry.

Show awards and reserves separately in **Loot received**. Link same-character, same-item awards from gear targets and wanted items. Neither award nor reserve evidence changes holdings, raid attendance, or manually planned reserves. Workspace deletion clears projections through the existing removal events.

## Export

`lootAddonHistory` is an optional, private workspace-backup section, not a shareable report or addon export ([B-476](../product/BACKLOG.md), [threat review](../security/threat-review.md)). ADR 0277 was not present. Restore rebinds each owner through the backup character mapping and validates the bounded rows. Like completed own-character transfer history, this is restored into a new workspace and explicitly excluded from selective merge so it cannot displace existing bounded history. Do not include file digests or per-adapter cost readings in the new portable section.

Follow-up: use consented, minimized samples to verify the Gargul reserve writer and Classic award subset. Forever short-name award import remains out until a reliable recipient identity is available.
