# 0155 — Keep the Today visit digest local to this browser

## Status

Accepted. Not built, tested or run.

## Context

The Today digest (B-334) answers what changed between openings. Recap groups evidence into local calendar days, so its date bounds would double-count or omit changes between two visits on the same day.

## Decision

- On the first opening of each workspace in a loaded app, read its prior timestamp from browser `localStorage` and save the current one. The baseline is not tied to Today navigation or dismissal. With no valid prior timestamp, there is no digest. Clearing site data or using another browser starts a separate history. Dismissal and palette reopening affect only the current app session.
- Read evidence after the previous opening and through the current opening, using exact instants. Reuse Recap's import, alert, goal and auction blocks. The auction backend shares Recap's aggregation, source selection and minimum sample size; its visit read accepts only exact UTC bounds instead of changing the calendar endpoint. Outcome time follows the source, so newly imported older outcomes can be outside the window even when their import appears in the digest.
- Use dated milestones (including `GoalReachedObserved`), not an inferred history of computed progress. Agenda provides scheduled timer times and the earliest known expiry from each character's latest dated mailbox observation. Warn when known mail newly enters the 24-hour window or its scheduled expiry passed. Scheduled readiness and expiry do not establish what happened in-game. Missing observations are not treated as proof that nothing changed.
- No server visit records, new events or sample data. The digest keeps existing demo import labels and does not manufacture sell-through data for demo workspaces.
