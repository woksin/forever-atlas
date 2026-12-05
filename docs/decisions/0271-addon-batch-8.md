# 0271 — Own-character observations, addon batch 8

Status: Accepted for source implementation; live Forever verification pending (B-007).

## B-468: Instance run recap

Extend own-addon instance transitions with a bounded per-character recap keyed by the existing entry token. An observed exit closes the recap; the next entry, logout and reload do not imply an exit. Reuse localized self loot receipts and observe loot coin only when the client identifies and parses a self loot message. Do not split farm-session totals, infer gold from a purse change or interpret a missing receipt as zero. Observe encounter start/end only if the client accepts those events and confirms the player is out of combat; do not queue combat callbacks or use a combat log.

The Progression card uses positive B-415 death observations strictly within the observed window and the available B-408 quote if its timestamp falls in that window. It labels the dated quote, never a payment. Boundary-second events are ambiguous. Old incomplete captures, replacement quotes, and unavailable client APIs can leave some fields unknown. Portable export retains the recap evidence, not the calculated card.

## B-469: Rare and elite sightings

Record the client's name, classification and zone at throttled, out-of-combat target/mouseover events. Persist no unit identity, third-party list or combat data. The app shows the last observed sighting per character, name, classification and zone. **Respawn windows deferred:** there is no verified out-of-combat personal kill source on Forever. A dead target, XP notification or later sighting cannot prove the player's kill; the UI explicitly leaves the window unknown. Revisit only with a verified personal observation and no live combat or boss timers.

## B-470: Hunter pets

Observe stable contents only in the opened stable and the active pet only at relevant pet/login events, for hunters and out of combat. Feature-detect Mainline and legacy readers; unsupported shapes are unknown, and loyalty/happiness are optional. The app labels the dated stable and active readings as last observed, not live. Keep them separate so reopening the stable or dismissing a pet cannot manufacture a pet change.

## B-471: Alt build comparison

Use existing B-413 active-spec name, tree-point vector, and distinct reading time. The marker is relative to the prior distinct reading in this workspace. Identical or older snapshots do not advance it. Characters with no reading or no earlier comparison remain visible. A new workspace imported from a portable file has its last distinct build but not local comparison history; do not manufacture a prior observation. No new SavedVariables fields or events.

## B-472: Disenchant yield

Extend B-439 source classification and add a Workshop view of retained observed materials per input item and enchanter. Do not estimate input from bags changing, chat target text, material types, or another player's loot. Only attribute a short post-cast window when the client supplies a single matching item source and the player actually receives a material. The source GUID is ephemeral, and no API is called to cast or loot. Forever may not expose the pre-cast item GUID and loot source in compatible forms; if not, the per-item table stays empty and existing source attribution remains unchanged. Live-client verification is required before treating this path as supported.
