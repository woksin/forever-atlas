# ADR 0119: Count drop attempts from the player's own observations

**Status:** Accepted; not built, proxies not generated, replay and client behaviour not verified.

## Context

Players hunting a mount, pet, recipe or rare world drop want an attempt count and a sense of luck, as the Rarity addon gives. Atlas has no licensed drop data ([ADR 0110](0110-att-item-source-licence.md)) and must not present a rate as known. It already records the player's own evidence: loot windows ([ADR 0113](0113-personal-loot-observations.md)), instance entries ([ADR 0103](0103-instance-entry-import-and-estimates.md)) and farm sessions.

## Decision

A **drop target** is a user-defined stream (`Farming/DropAttempts`) with an item ID, a name, an attempt basis and an optional per-attempt chance. The chance is entered by the player, labelled "your estimate" everywhere, and null means unknown. Atlas ships no rates and derives none for this screen.

The target stores only what the player entered: its definition, hand-added attempts (one row per character and UTC day; a negative count is a correction), a manual obtained mark and the loot windows set aside by a reopen. Everything else is counted on read from existing events and read models, so no observation is parsed or stored twice:

- **Instance entry basis:** entries whose name equals the target's instance name, ignoring case. The Agenda models keep 200 entries because only the last hour matters there, so two reducers over the same `InstanceEntriesObserved` and `InstanceEntryLogged` events keep up to 5,000 named entries per character source and per workspace log. Sources can report the same entry under different keys, and a hand-logged entry can repeat an imported one. Each character is therefore counted from its single fullest source, which is named on screen. This can undercount; it does not double count.
- **Farm session basis:** one attempt per ended, non-sample session on the chosen route, or on any catalog route in the chosen area.
- **Manual basis:** only hand-added attempts. Hand-added attempts also add to the other two bases.

A target is obtained when the player marks it, or when a retained loot window on or after the counting start shows the item. The loot log records visible loot, not pickups, so the screen says so and "Keep hunting" sets those windows aside by identity; a later window marks the target again. Observed attempts after the obtained time are not counted. Loot windows carry no character, so an automatic mark has none.

With an estimate `p` and `n` attempts the screen shows `1 − (1 − p)^n` as the chance of having seen the item by now, stating that it rests on the player's estimate and on independent attempts. Without an estimate it shows "unknown".

Attempts are grouped per character and, through the character's recorded account alias, per account. The workspace export gains an optional `dropTargets` list with what the player entered; workspace deletion removes target streams through the projected-ID list. Today shows an optional hint while open targets exist. The addon is unchanged.

## Consequences

Counts cover only recorded attempts: runs before a tracker recorded them, entries without a captured instance name and kills without a loot window are missing unless added by hand. Changing how evidence is matched changes past counts, since they are derived. The read combines six live observations per workspace, including full character details for the account alias, and evaluates every target on each change; there is no cap on targets per workspace. The exported targets are not imported back yet. Routes and areas come from the synthetic route catalog.
