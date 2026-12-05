# 0271 — Own-character observations, addon batch 8

Status: Accepted for source implementation; live Forever verification pending (B-007).

## B-468: Instance run recap

Extend own-addon instance transitions with a bounded per-character recap keyed by the existing entry token. An observed exit closes the recap; the next entry, logout and reload do not imply an exit. Reuse localized self loot receipts and observe loot coin only when the client identifies and parses a self loot message. Do not split farm-session totals, infer gold from a purse change or interpret a missing receipt as zero. Observe encounter start/end only if the client accepts those events and confirms the player is out of combat; do not queue combat callbacks or use a combat log.

The Progression card uses positive B-415 death observations strictly within the observed window and the available B-408 quote if its timestamp falls in that window. It labels the dated quote, never a payment. Boundary-second events are ambiguous. Old incomplete captures, replacement quotes, and unavailable client APIs can leave some fields unknown. Portable export retains the recap evidence, not the calculated card.
