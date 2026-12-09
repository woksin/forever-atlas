# NovaWorldBuffs

**Source layout verified; nothing verified on a live Forever client.** Read-only adapter for [NovaWorldBuffs](https://addons.wago.io/addons/nova-world-buffs) (TOC author "Novaspark-Arugal OCE"). Whether WoW Forever has Classic Era world buffs at all, or handles them the same way, is **unverified**. Forever Atlas shows what the addon stored and makes no claim about the game. See [ADR 0123](../decisions/0123-world-buff-observations.md).

## Pin and licence

- Pinned to upstream **release 3.51**: [Wago release `Ed2XnMx6`](https://addons.wago.io/download/Ed2XnMx6), label `NovaWorldBuffs-v3.51`, ZIP SHA-256 `d76b4a61a418ff8708061e31d48e54857c9fef69e9f653347f7d8823370b8d5a`. The TOC lists interface versions `11509, 16001, 20506, 40402, 50504` and the account-wide SavedVariable `NWBdatabase`.
- **Licence: not established.** The Wago page has no licence or source link, and the release contains no licence text for the addon itself (only for its embedded libraries). No public VCS commit was found. The addon is treated as reference only: the release was read in a temporary copy that has been deleted, and no NovaWorldBuffs code, text or assets are copied, bundled or executed.

## Using it

1. Log out or reload so WoW writes the file. In **Settings → Import**, select `WTF/Account/<account>/SavedVariables/NovaWorldBuffs.lua`.
2. Generate an opaque account token once and reuse it for later imports of the same game account.
3. Review the preview and confirm. **Agenda → World buffs** then lists each character's recorded buffs and the recorded timer events, each labelled "observed at <time>, may be stale".

The connector does not discover or upload this file.

## Layout read by the adapter

The addon opens `NWBdatabase` with AceDB and keeps its data in `global[realm][faction]`.

| Path under `global[realm][faction]` | Read as | Notes |
| --- | --- | --- |
| `rendTimer`, `onyTimer`, `nefTimer`, `zanTimer` | Timer event `drop` for Rend, Onyxia, Nefarian, Zandalar | Unix seconds. `0` means no time and is skipped. |
| `rendYell`, `onyYell`, `nefYell`, `zanYell` | Timer event `yell` | The NPC yell before a drop. |
| `onyNpcDied`, `nefNpcDied` | Timer event `npc-killed` | |
| `flower1` … `flower10` | Timer event `picked` for Songflower, with the addon's spawn number | |
| `layers[storage][layerId].<same fields>` | The same events with the addon's layer key | Layer keys are the addon's zone ids, not verified layer names. |
| `timerLog[n].type`, `.timestamp`, `.layerID` | `r`, `o`, `n` → `drop`; `q` → Rend `hand-in` | The source writes this log only on servers it treats as layered. |
| `myChars[name].lo` | Observation time of that character's buffs | Rewritten every second the character is online. |
| `myChars[name].buffs[localizedName]` | One buff: `type`, `timeLeft`, optional `spellID`, `track` | Only `track == true` rows of type `rend`, `ony`, `nef`, `zan`, `songflower`, `dmf`, `moxie`, `ferocity`, `savvy`, with `timeLeft` of at least one second. |

Recognised by structure only. The pinned release does not write a version marker for 3.51 (its `global.versions` entry is written only by release 3.48), so the import reports the source version as "unverified (3.51 layout)". A file from another release that keeps these paths is read the same way; one that does not fails the preview or yields nothing.

## What the data means, and does not

- **Remaining duration** is the addon's `timeLeft` at `lo`. The addon counts it down while the character is online. Forever Atlas stores it as recorded and never counts it down, because how a buff's duration behaves offline on Forever is unverified.
- **Onyxia and Nefarian** give the same aura. A character buff is shown as "Rallying Cry of the Dragonslayer (Onyxia or Nefarian head)"; the addon's `ony`/`nef` type is its own guess and is not kept.
- **Timer times** are the times the addon stored. They can come from other players through the addon's guild and yell sync, not only from what this client saw.
- **Realm key.** In the pinned source the Forever client branch replaces the realm name with a ruleset label (for example `PvE`). The key is shown as stored and is not asserted to be a realm.
- **No cooldown or next-drop prediction.** The pinned source flags the Forever client as having no world buff timers. That is the addon author's setting, not a verified game fact, and Forever Atlas derives nothing from it. Cooldown lengths are not imported.

## Not imported

Blocked or out of scope, with the reason:

| Data | Reason |
| --- | --- |
| Next-drop or cooldown estimates | Cooldown rules on Forever are unverified. |
| `*TimerWho`, `timerLog[n].who`, `g` (GUID), `layers[..].GUID` | Other players' names and identifiers; never read. |
| `storedBuffs` (Chronoboon), `dmfCooldown`, `rendCount` and similar counters | Meaning on Forever unverified; not needed for the section. |
| Buff types outside the list above (flasks, seasonal and later-expansion buffs) | Not world buffs in the documented list. |
| Character level, class, race, faction | Not needed; the character is created with a name only. |
| `tuber`, `dragon`, Darkmoon Faire schedule, layer maps, settings | Not world buff observations. |
| Any live verification on a Forever client | No game client was used. |

Characters are keyed by the addon's realm key, faction and name under the chosen account token. They are not merged with the same character from another source.
