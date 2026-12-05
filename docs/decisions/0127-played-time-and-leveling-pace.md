# 0127 — Record played time only when the game reports it; derive pace on read

**Status:** Accepted. Client entry points are taken from public Classic references; live Forever behavior is unverified.

## Context

Players want to see how long each alt has been played, how fast it levels and the total across the account. The game reports played time only in `TIME_PLAYED_MSG`, which fires after `/played` or `RequestTimePlayed` and prints lines in chat. Level and experience are readable at any time.

## Decision

- **One optional addon section, `playedTime` version 1.** A bounded log (200) of snapshots with a reason (`login`, `logout`, `levelUp`, `played`), a timestamp, level, experience bar and rested experience. Total and this-level played seconds exist only on `played` snapshots. The root schema stays 1.
- **Never request by default.** The addon listens for `TIME_PLAYED_MSG` whoever caused it. An opt-in setting, off by default, calls `RequestTimePlayed` once per login.
- **Chat output is left alone.** Hiding the lines means unregistering `TIME_PLAYED_MSG` from the chat frames or replacing `ChatFrame_DisplayTimePlayed`, which changes frames the addon does not own and can hide the answer to the player's own `/played`. The setting's label says that lines are printed.
- **One fact, `PlayedTimeObserved`, on the character stream**, carrying the snapshots, account alias and source. `CharacterPlayedTime` merges batches by `recordId` and keeps the newest 1,000 snapshots. It is removed with the workspace and carried in the workspace export as `sections.playedTime`.
- **Everything else is derived on read** in `PlayedTimeOverview`, so the rules can change without replay:
  - *Total and account total:* the latest observed total per character, summed. Characters without an observation are counted as unknown and the sum is called a lower bound. Totals are not advanced past their observation.
  - *Time per level:* a `played` snapshot gives the played total at which its level began (total minus time on the level). Two such starts for consecutive levels give the exact time on the lower level.
  - *XP per played hour:* between the first and last `played` snapshot, using their totals. Experience across levels needs the bar size of every level in between; when one was never observed the pace is unknown.
  - *Estimates:* where played totals are missing, time online is approximated by the observed sessions (a login snapshot to the last snapshot before the next login). This misses time after a session's last snapshot when no logout was recorded, so the result is flagged and shown as an estimate. The per-snapshot `sequence` shows where retained snapshots are not consecutive; no estimate is made across such a gap.
  - *Last login:* the newest retained login snapshot, labelled as observed.
- **Recap** shows the difference between `/played` observations per character for the period and says when the span starts before it.

## Consequences

- A character shows "Unknown" until `/played` has been observed once; nothing is inferred from level or session lengths for the total.
- Like other account-scoped sections, an export with `playedTime` needs a real account alias and character key.
- At the level cap the experience bar no longer moves, so a pace window that extends past the last level-up is diluted. Not corrected.
- The demo workspace has invented snapshots for two characters and leaves the third unknown.

## Unverified on Forever

`TIME_PLAYED_MSG` and its two arguments, `RequestTimePlayed`, `UnitXP`, `UnitXPMax`, `GetXPExhaustion`, `PLAYER_LEVEL_UP` carrying the new level, the reload flag of `PLAYER_ENTERING_WORLD`, and whether the experience bar is current 0.35 s after a level-up.
