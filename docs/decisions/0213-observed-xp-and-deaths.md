# 0213 — Retain observed XP and deaths as separate evidence

**Status:** Accepted for B-417 and B-415; live client behavior awaits B-007.

## XP and leveling pace

Keep XP bar observations and the existing completed-level ETA unchanged. XP gains are separate facts: a positive observed bar delta, including a single level rollover only when both bars are usable and maximum XP changed. An inconsistent reading or a clock regression discards the baseline. Assign causes only when the amounts from explicit localized kill/discovery messages and quest reward events reconcile to the delta. Preserve an unresolved positive delta as Other rather than choosing a likely cause or counting it twice. Split a separately stated rested bonus out of the kill subtotal, not out of the total XP gained. Do not infer a bonus from the XP exhaustion balance or retain chat text or names.

Retain whole observed online stretches (at most eight with gains, at most 80 gains each). End a stretch after at least five minutes at a successful bar observation or logout; fragments remain evidence but do not establish a rate. Loss of the baseline, resetting collection, or reaching the retention limit within a stretch prevents the truncated stretch from providing a rate. Exclude overlapping stretches. Show the min/max of the per-stretch rates for each cause only after three stretches with positive evidence for that cause. The denominator is the elapsed online time of the whole stretch, including idle time, not time attributed to a particular activity. Imported summaries are partial and the Forever API and localized message formats remain unverified.

A bar observation at or after the latest retained gain can support a separate next-level scenario at the observed overall XP pace. Never extrapolate from one bar to a cap or change the alt queue ranking without evidence for future levels. Keep ranges and sample counts derived, with no separate events for them.

## Death log

Record the player's `PLAYER_DEAD` notification with a server timestamp and the client's level and zone text when available. Keep at most 128 records, keyed by locally generated IDs stable across exports. `PLAYER_DEAD` does not supply a cause and no supported non-combat cause source is verified. The schema does not carry a cause; the app shows it as unknown. Do not store free-text causes, inspect combat events or death recaps, correlate chat, rely on another addon's data, or guess.

Keep these observations separate from AutoBiographer journey facts. Show both in the character's journey timeline, with distinct counts and no attempt to merge unmatched source IDs. An ended farm session with a linked non-sample character summarizes retained Atlas records in its inclusive start-to-end window (including pauses). This is not proof of a death-free run or active time. Never derive Hardcore retirement or a gameplay outcome from this log. Neither an absent section nor a cleared or truncated log erases facts already imported.
