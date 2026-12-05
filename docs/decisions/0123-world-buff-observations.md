# 0123 — World buffs are dated observations, never live state or predictions

**Status:** Accepted. NovaWorldBuffs layout verified in pinned source. Nothing is verified on a live Forever client, including whether Forever has these buffs.

## Context

Classic Era players track the Onyxia and Nefarian head, Rend, Zandalar, Songflower, Darkmoon Faire and Dire Maul buffs, most often with NovaWorldBuffs. Whether WoW Forever has these buffs, uses the Classic spell ids, or keeps the Classic cooldowns is unknown. The pinned NovaWorldBuffs source even flags the Forever client as having no world buff timers, which is the author's setting and not a verified fact either.

## Decision

1. **Store what a source saw, with when and who.** Two facts: `WorldBuffsObserved` on the character (source, completeness, observation time, buffs with the remaining seconds recorded then) and `WorldBuffTimersObserved` on one log per workspace and account (buff, event, time, the source's realm, faction, layer and spawn keys, source).
2. **Never count down or predict.** A remaining duration is shown as recorded at the observation. No next-drop time, cooldown or "buff ready" state is derived. Offline duration behaviour and cooldowns on Forever are unverified.
3. **Label everything.** Every row reads "observed at <time>, may be stale", and the section states that Forever behaviour is unverified.
4. **Latest reading wins per character**, whatever its source, so an older file cannot bring back buffs a newer reading no longer saw. Timer events are merged by a stable key per source and capped at 500 per account.
5. **One documented spell list** (`KnownWorldBuffs` in `Accounts/Import/WorldBuffObservations.cs`, mirrored in the addon observer). Classic Era ids; an id Forever does not use records nothing. Onyxia and Nefarian share one aura, so a character buff is `dragonslayer`; only timer events distinguish the two.
6. **NovaWorldBuffs is reference only.** Pin: Wago release `Ed2XnMx6` (3.51), SHA-256 in the [integration note](../integrations/novaworldbuffs.md). No licence could be established, so no code is copied and only literal SavedVariables fields are read. Other players' names and GUIDs in the file are never read.
7. **Own observer.** The Forever Atlas addon adds an optional `worldBuffs` section, version 1: spell id and remaining seconds for auras in the list, read at login and at logout. Root schema 1 is unchanged.
8. **No alerts and no Today hints.** An alert on an observation that may be days old, for a mechanic that is unverified on Forever, would read as a claim. This can be revisited once behaviour is verified in game.
9. **Export and deletion.** Workspace export carries the character section and one timer page per account, each with its original source; a snapshot import restores that source. Deletion removes both read models.

## Consequences

- A file with timer events but no character buffs is a valid import, so an account export may now carry zero characters when it has `worldBuffTimers`.
- Characters from NovaWorldBuffs are keyed by that addon's own keys and are not merged with the same character from another source.
- Not built, tested or run in this change. Proxies for the new queries come from the next build.
