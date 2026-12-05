# ADR 0178: Idle profession cooldowns use observed timer evidence

**Status:** Accepted (B-380); verification pending.

## Decision

- On read, use the existing Agenda readiness and staleness rules for the latest addon profession cooldown per active character and cooldown group. A recipe must have been seen cooling down: a zero remaining time by itself does not show that it has a cooldown. Exclude manual, stale, fixture, archived and linked-away records. Count active characters with no usable addon timer; a known timer still cooling down is not idle.
- Report elapsed time from the recorded expiry for an inferred-ready timer, or from the ready reading when the addon only reports zero remaining time. A newer reading replaces older evidence. No later use is recorded while that row is shown, but the app cannot prove continuous inactivity between readings.
- The addon observes expiry or remaining time, not the full cooldown length or a ledger of uses. Neither fixture cooldown lengths nor time between readings are evidence for missed cycles. Show the missed craft count as unknown, and do not estimate a historical total.
- Show the current gross output value of one available craft, not profit. Match the observed recipe to the same character and cooldown identity; ambiguous matches and unsupported quantities remain unknown. Multiply the observed minimum and maximum output quantities by the existing market reference, or use the observed vendor sell price when no supported auction reference is available. Do not invent a missing bound or use fixture prices. Display source and age, and the sample count only when it can be tied to the selected reference. No changes to price selection, event schemas or the addon.
