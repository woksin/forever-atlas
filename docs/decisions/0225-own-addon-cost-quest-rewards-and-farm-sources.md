# ADR 0225: Own addon cost, quest reward values and farm loot sources

**Status:** B-431 and B-438 implemented, not built or run. B-439 awaiting decisions below. Forever client APIs are unverified (B-007).

## Own addon cost (B-431)

Capture one dated, partial reading per character at logout and on `/atlas cost` (also `/fatlas cost`). Read only this addon's cached memory and cumulative CPU counters; never force a client-wide refresh, enable profiling or compare against other addons. An unavailable counter stays unknown, including CPU when profiling is not confirmed and both counters when the client does not confirm that it is out of combat. A bounded table-size estimate is not Lua memory usage or the file's serialized byte size. The readings cannot establish that Atlas is or is not slowing the game down.

The versioned character section goes through account import and workspace snapshots. Data coverage shows the latest dated reading for the character; the support bundle carries a bounded list of readings without names, character IDs, account tokens or raw tables.

## Quest reward vendor values (B-438)

An opt-in, read-only panel opens beside the visible quest reward choices. It lists choices in client order, showing the cached unit vendor value or unknown; an explicit zero stays zero. Atlas does not rank, highlight, select or complete a reward. The `QuestReward` folder is an unverified exact-name coexistence candidate. No reward observation is stored or sent to the app.

The existing Targets export and Connector writer carry an optional, bounded list of item IDs wanted for the selected character. Old caches without the field, expired/mismatched caches and choices without a readable item ID all mean wanted status unknown. A current scoped cache with an explicit empty list means no items were wanted at export. Notes, price targets and other characters' entries are not sent. Use a matching app, Connector and addon version when exporting the new field.

## Farm session yield by source kind (B-439) — open

The existing session records bag gains, not confirmed loot receipts. The separate loot log observes window entries and client GUID prefixes, neither of which proves the player received an item or splits an object into fishing, herb, ore, skinning or chest. Confirm which Forever report identifies both receipt and source kind; leave unreported kinds unknown. Do not assign cached loot value, purse movements or sale proceeds to a kind without an agreed basis. Decide whether per-kind gold/hour is an explicitly estimated vendor floor over whole-session active time, or a realized rate that needs paired cash and time evidence. Existing workspace snapshots do not restore farm sessions; confirm whether to add a full session round-trip or preserve the dedicated farm-session import boundary.
