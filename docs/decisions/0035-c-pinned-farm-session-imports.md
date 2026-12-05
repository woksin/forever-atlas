# ADR 0035: Import only identifiable farm sessions from pinned addon sources

**Status:** Accepted for B-317. LootAppraiser Reloaded supported; Gathering and Kiwi Farm blocked. Not verified by a build or app run.

## Context

[Farming Lab](../product/MASTER_SPEC.md#1110-farming-lab-p0p1) distinguishes elapsed and active time, observed loot, estimates and realized cash. Cumulative stats and live counters are not session history. A file name or addon description is not a schema contract.

## Source pins and decisions

| Addon | Pin and licence | Decision |
| --- | --- | --- |
| LootAppraiser Reloaded | [berickus/LootAppraiserReloaded at `cbe7c21ddfd555df2b9ec5c1ac18c64e9e3398fc`](https://github.com/berickus/LootAppraiserReloaded/tree/cbe7c21ddfd555df2b9ec5c1ac18c64e9e3398fc), Interface 16001 among the advertised clients. [CurseForge project](https://www.curseforge.com/wow/addons/lootappraiser-reloaded); [Forever listing](https://wowforeveraddons.com/addons/lootappraiser-reloaded) labels it CC BY 4.0, but the pinned source has no root licence file. No code or data is redistributed. | Import timings and the separately labelled addon estimate from v2 history. |
| Gathering (HydraMods) | [Gathering 2.89 for Forever](https://addons.wago.io/addons/gathering), `Gathering_Camelot.toc` declares Interface 16001; release ZIP SHA-256 `7696cd51b2108972c6edc6425b185dd16eb273f2be27cecb0082bb78a9d60c5a`. [CurseForge project](https://www.curseforge.com/wow/addons/gathering), [public repository](https://github.com/Hydra-Mods/Gathering); the inspected source is the Wago release, not repository HEAD. Wago lists All Rights Reserved. | Blocked: `Elements/Stats.lua` persists cumulative `GatheringStats[stat]`, while `Gathering.SessionStats` is backed by the in-memory `SessionStat` table. The declared SavedVariables contain no individual farm-session history or stable row identity. No fields imported. |
| Kiwi Farm | [michaelnpsp/KiwiFarm tag `2.29` (`2c7abd6c4ca168fdb1e9febe761bd1889c51320a`)](https://github.com/michaelnpsp/KiwiFarm/tree/2c7abd6c4ca168fdb1e9febe761bd1889c51320a), Interface-Forever 16001, [GPL-3.0](https://github.com/michaelnpsp/KiwiFarm/blob/2c7abd6c4ca168fdb1e9febe761bd1889c51320a/LICENSE). | Blocked: `KiwiFarm.toc` declares `KiwiFarmDB`. In `KiwiFarm.lua`, `CreateDB` selects a realm or character profile; `SessionStop` clears `session.startTime`, and `SessionFinish` merges the active `session` into `total`, `daily` and `zone` buckets and resets it. No stable completed session rows survive. No fields imported. |

### LootAppraiser Reloaded fields

The pinned [`LootAppraiserReloaded.toc`](https://github.com/berickus/LootAppraiserReloaded/blob/cbe7c21ddfd555df2b9ec5c1ac18c64e9e3398fc/LootAppraiserReloaded.toc) declares `LootAppraiserReloadedDB` and `LALootDB`. [`Core/Const.lua`](https://github.com/berickus/LootAppraiserReloaded/blob/cbe7c21ddfd555df2b9ec5c1ac18c64e9e3398fc/Core/Const.lua) defines the AceDB global loot defaults and [`Core/SessionHistory.lua`](https://github.com/berickus/LootAppraiserReloaded/blob/cbe7c21ddfd555df2b9ec5c1ac18c64e9e3398fc/Core/SessionHistory.lua) writes the history:

| SavedVariables path | Atlas use |
| --- | --- |
| `LALootDB.global.dbVersion` | If present, must be `2`. AceDB can omit default values. |
| `LALootDB.global.sessions` | Optional positive-integer-indexed table of up to 500 saved rows. Legacy `global.session`, `global.location` and `global.loot` are not read. |
| `.sessions[n].id`, `.player`, `.startTime` | Positive integer ID, exact nonblank player text (at most 128 characters), and start Unix seconds. All three contribute to a stable workspace- and source-scoped key. Player text is provenance only; it does not resolve to an Atlas character. |
| `.sessions[n].endTime`, `.duration` | End Unix seconds and reported active seconds. Atlas requires a positive window no longer than 24 hours and positive active time no longer than the window. No pause intervals are inferred. The writer sets `endTime = time()` for both manual saves and resets. It is the snapshot time, not proof of completion. |
| `.sessions[n].totalValue` | `currentSession.liv`, an addon loot estimate. Only a positive integer up to 10,000,000,000 copper is retained, in the session note. From 60 active seconds onward, the note also shows the rounded estimate per active hour. Neither number contributes to Atlas expected or realized returns. |

Other fields are not used. Loot history can include group drops; it does not establish ownership. `currencyLooted` is not reliable at this pin: the writer reads `currentSession.currencyLooted`, while `Core/LootProcessing.lua` accumulates `totalLootedCurrency`. Vendor sales are not attributed to the session's loot, so realized cash and cash/hour are unknown unless cash is subsequently recorded in Atlas. No valuation or synthetic repricing is applied.

## Finality is blocked at the LootAppraiser pin

[`Core/Commands.lua`](https://github.com/berickus/LootAppraiserReloaded/blob/cbe7c21ddfd555df2b9ec5c1ac18c64e9e3398fc/Core/Commands.lua) and [`Core/History/SessionHistoryUI.lua`](https://github.com/berickus/LootAppraiserReloaded/blob/cbe7c21ddfd555df2b9ec5c1ac18c64e9e3398fc/Core/History/SessionHistoryUI.lua) call `SaveCurrentSession`, an alias for `SaveSession`. [`Core/Session.lua`](https://github.com/berickus/LootAppraiserReloaded/blob/cbe7c21ddfd555df2b9ec5c1ac18c64e9e3398fc/Core/Session.lua) calls the same writer in `Session.New`, before replacing the active session. `private.sessionIsRunning` and the active session are in memory. Neither is serialized in the history or represented by another persisted field. A later row, longer duration or larger estimate cannot distinguish a final reset from another manual save.

The importer therefore cannot selectively skip running saves or recognize the final snapshot without also risking an overwrite of an ended import. No event or importer behavior changes at this pin. Revisit once there is a pinned persisted completion marker; until then, take the file after ending the desired session by starting a new session in the addon, and do not import interim history if you want the final timings.

## Consequences

The existing preview/confirm flow and protected Chronicle session append are reused. Reordering a file, renaming a row or resaving it with a later end time does not change the event source ID. Import the version you want to keep: the first accepted observation wins and subsequent imports do not overwrite it. There is no character or route guessing, no fixture substitution, and no implicit import of legacy or cumulative exports. Reconsider a blocked adapter only when a pinned release supplies stable per-session rows with trustworthy timings.
