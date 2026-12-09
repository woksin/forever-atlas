# ADR 0350 — Automatic play-session receipts

**Status:** Accepted; implementation and live client behavior unverified.

## Context

B-544 needs an automatic end-of-session view even when the player never starts a farm session. Logging out or reloading the UI may not leave time for a new scan. Existing observation APIs expose different amounts of evidence, and an interval delta alone does not explain its cause.

## Decision

- Keep one transient opening state per running addon instance. At login or reload, sample coin, level and the XP bar and accept the first fresh bag, equipment and reputation readings within ten seconds. Keep the latest comparable cached readings; relevant dirty signals invalidate scan deltas until a fresh capture arrives. Do not add scans to logout or consume prior sessions' cached SavedVariables as endpoints. Reload runs the same logout close before a new login baseline. A crash or a client that skips the close event yields no receipt.
- Record signed deltas, except for death-event counts and the difference of two reported `/played` totals. Retain the `/played` interval separately; never replace it with elapsed wall time or request extra chat-producing readings. XP rollover requires an observed comparable bar. Bag count is the quantity of units in complete bag snapshots. Durability compares slot, item ID and maximum; it does not identify repairs or item instances. Reputation compares faction IDs, uses comparable bar coordinates for points and reports standing steps separately. Nothing claims a cause or marks a goal complete.
- Write the optional, partial `playSessions` v1 section with at most 20 receipts and at most 20 changed factions per receipt. Import the section through the shared SaveVariables preview used by the Connector and the app. Validate canonical JSON too; an invalid optional row/section does not invalidate the account export. Existing file-wide size, syntax and depth limits still apply. Missing readings stay unobserved. Retain the newest 20 unique receipt IDs per character in the app; repeat exports do not duplicate cards.
- Show receipts beside Week plan with a workspace-wide total for sessions ending on the current calendar date in the Week time zone. Do not split a session at midnight, mix synthetic and live data or silently promote partial totals to full coverage. Record observations, not user edits; there is no undo entry. Workspace backup, restore and erasure use the same observation path as sibling character sections.

## Verification

Live Forever login, reload, logout, closing cache freshness and client API coverage remain unverified. Paired `/played` reports are often unavailable. No build, specs, generated proxy verification, Connector run or browser exercise was performed on this track.
