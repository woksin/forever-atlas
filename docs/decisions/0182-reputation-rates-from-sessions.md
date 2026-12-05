# ADR 0182: Estimate reputation rates from linked farm sessions

Status: Accepted (B-376)

## Context

A reputation goal is keyed by character and faction. The latest standing alone cannot establish a rate, and a farming entry alone does not identify the faction or prove that reputation was earned. Fixture turn-ins and standing spans are not evidence for a player’s ETA.

## Decision

- Let the player associate a finished, non-sample session with one open reputation goal belonging to that session’s active character in the same non-demo workspace. Replacing or clearing the assignment changes the same field on the session. Changing the target for a faction does not invalidate that faction’s evidence. Closing a goal hides its rates; reopening it recovers its links unless they were reassigned. The picker offers up to 50 recent eligible sessions not linked to a currently open goal.
- Project the last 64 dated `ReputationObserved` snapshots per character, ordered by observation time. A snapshot with more than 200 rows or conflicting copies at the same time is not numeric evidence. No session-to-goal links are inferred from imports. The existing workspace deletion events remove the character history and the session with its assignment. The portable workspace format is unchanged: it does not carry the links or observation history; existing goal and current-standing behavior is unchanged.
- Use the closest snapshot no more than one hour before the session start and one hour after the end. Both must contain a single comparable numeric standing for the faction. An interval overlapping any other recorded non-sample session on the character cannot be attributed to one session. At least one minute of active time is required. Within a rank, compare bars of the same observed size. Across ranks, use the starting balance to the next rank, any unambiguous observed intervening spans, and the ending balance. Missing values are not zero. Zero change and net losses are included in the range and can prevent a positive ETA.
- On read, show the minimum and maximum net reputation per active hour and the valid sample count. Below three samples, show the count but no numerical rate. For a numerically observed standing below the goal, divide the known remaining reputation by the high and low rates, respectively, only if both rates are positive. An unknown intervening span keeps the ETA unknown. This is an effort range, not a forecast date, and does not create a deadline, Agenda entry or reminder.

## Consequences

The range describes the selected play, not a guaranteed pace or the source of the delta. Reputation earned outside the session but inside its observation window may still affect a sample. Close bracketing imports are required, and sparse, ambiguous or evicted observations may leave a linked session uncounted. A goal can have a rate without having a known ETA. Historical evidence depends on the Chronicle projection replaying the existing observations.
