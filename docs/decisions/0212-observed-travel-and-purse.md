# 0212. Observed travel and purse evidence

**Status:** Accepted.

**Context.** B-410–412 add evidence from the player’s game client. The APIs and event timing on Forever still need live verification (B-007).

**Decision.** Add optional v1 observations. Retain only the latest bind and hearthstone reading and the latest opened taxi map per reported zone. The login planner adds hearthstone context to stops without changing their ranking or budget. An unvisited or unavailable map remains unknown. Do not use items, operate windows, start flights, or ship a flight path catalog.

While a manually started farm session is running, read the purse at `PLAYER_MONEY`. Bucket each signed change by the single open supported window, or as `other` when there is no unambiguous window. Keep bounded in/out totals and up to 32 recent movements per session, without counterpart data. Import them with the finished session and show purse rates separately from realized yield. Window context is not transaction evidence: internal transfers and overlap with other imports make automatic profit attribution unsafe.

**Export.** Workspace snapshots carry the retained hearth and flight-map readings per character, with their original observation times. Import restores them and merge carries them with selected character observations. Re-importing the same workspace file or repeating its character merge does not append the readings again. Completed addon sessions already carry coin movement totals in `ForeverAtlas.lua`; the separate farm-session importer restores those totals. Workspace snapshots still do not include farm sessions.

**Consequences.** Older exports and sessions have no new evidence, rather than zero or ready. Stale cooldowns are estimated from the last reading, not verified in real time. Missing, pruned or unsupported observations can only be filled by a new supported reading. No changes to ledger, committed balances, or estimate-versus-outcome semantics.
