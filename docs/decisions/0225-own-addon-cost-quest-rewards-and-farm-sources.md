# ADR 0225: Own addon cost, quest reward values and farm loot sources

**Status:** B-431 and B-438 implemented, not built or run. B-439 decided. Forever client APIs are unverified (B-007).

## Own addon cost (B-431)

Capture one dated, partial reading per character at logout and on `/atlas cost` (also `/fatlas cost`). Read only this addon's cached memory and cumulative CPU counters; never force a client-wide refresh, enable profiling or compare against other addons. An unavailable counter stays unknown, including CPU when profiling is not confirmed and both counters when the client does not confirm that it is out of combat. A bounded table-size estimate is not Lua memory usage or the file's serialized byte size. The readings cannot establish that Atlas is or is not slowing the game down.

The versioned character section goes through account import and workspace snapshots. Data coverage shows the latest dated reading for the character; the support bundle carries a bounded list of readings without names, character IDs, account tokens or raw tables.

## Quest reward vendor values (B-438)

An opt-in, read-only panel opens beside the visible quest reward choices. It lists choices in client order, showing the cached unit vendor value or unknown; an explicit zero stays zero. Atlas does not rank, highlight, select or complete a reward. The `QuestReward` folder is an unverified exact-name coexistence candidate. No reward observation is stored or sent to the app.

The existing Targets export and Connector writer carry an optional, bounded list of item IDs wanted for the selected character. Old caches without the field, expired/mismatched caches and choices without a readable item ID all mean wanted status unknown. A current scoped cache with an explicit empty list means no items were wanted at export. Notes, price targets and other characters' entries are not sent. Use a matching app, Connector and addon version when exporting the new field.

## Farm session yield by source kind (B-439) — decided

An item counts only after a matching own-player loot receipt (`CHAT_MSG_LOOT` with the localized `LOOT_ITEM_SELF` or `LOOT_ITEM_SELF_MULTIPLE` format), or a matching gain in comparable bags within a short window after loot closes. An offered slot is not a receipt. At loot-window time the addon reads guarded `GetLootSourceInfo` GUID types and `IsFishingLoot`, and checks the player's active gather cast (herb, ore or skinning by reported spell ID or client spell name in a recognized spell family). A GameObject without a matching gather cast is a chest when the reports support that distinction; an object that cannot be disambiguated stays object, and unavailable or ambiguous sources stay unknown. An Item GUID is an object source, not an item-type inference. No input or action is automated.

Per-kind gold/hour is an **estimate**, a contribution to whole-session yield. Value confirmed receipts at the observed ask range or vendor floor with the age of the evidence, and use the session's entire active time, never time presumed spent at one source. Include positively confirmed looted coin from the matching loot window, separately from the item estimate. Do not attribute sales, mail, other purse changes or recorded ledger cash to a loot source. The realized ledger is unchanged.

The optional source kind travels with loot facts through the dedicated farm-session import and the workspace backup round-trip (ADR 0226). Old v1 data stays valid and does not become confirmed loot. Unrecognized source-kind strings become unknown. Client report availability and matching assumptions remain unverified on Forever (B-007).
