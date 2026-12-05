# ADR 0181: Compare recorded activity yields without estimating missing time

Status: Accepted (B-387)

## Context

Today uses forward-looking estimates to compare actions. Historical yield answers a different question: how much net cash was actually recorded per active hour? Market quotes, unsold loot and theoretical Workshop profit do not answer it. The cooldown, trading and raid records do not match measured activity time to realized cash.

## Decision

- Add a separate, unranked comparison beside Today estimates. Use a rolling 7-, 30- or 90-day window (default 30 days) on session end. The panel shows when the comparison was evaluated; it updates when opened, when the period changes, or when the observed evidence changes.
- Use finished farm sessions with at least one recorded active minute (excluding pauses and inactivity) and attributable ledger cash. Exclude sample sessions and demo workspaces. If a session names a character, that character must be on the active roster; unassigned sessions are workspace-level evidence. Retired, archived and linked-away characters are not rolled into a different character's history.
- Use net counted ledger cash attributed to each eligible farm session, including later sales recorded by the evaluation time. Voids, pending sales, transfers and duplicate copies are not cash. A farm line reconciled to a counted line from another source retains its explicit session attribution but uses that counted copy; if both copies are farm lines, only the counted session gets the cash. Do not infer a cash link from timestamps, and do not treat missing cash records as zero.
- Show the minimum and maximum realized rates among rated sessions, alongside the finished and rated session counts. Withhold the range below three rated sessions. List cooldown crafts, auction trading and raid cash as insufficient until measured active time and attributable realized cash can be paired; cooldown lengths, listing lifetimes, raid lockouts and estimated margins are not measurements of yield.
- Compose on read from the existing ledger, farm journal and roster. Do not change ranking inputs, events, persisted data, imports or exports.

## Consequences

The result is observed history, not a forecast or a confidence interval. It describes recorded cash and may miss unlogged gains or expenses. Selling loot later can change a past session's rate. Non-farming comparisons need a recorded cash-and-time link before they can show a range.
