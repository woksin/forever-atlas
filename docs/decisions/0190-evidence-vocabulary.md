# 0190. One evidence vocabulary for ages, ranges and staleness limits

Status: accepted (B-391). Not built or run.

## Context
Ages already shared `formatRelative`, but staleness limits were repeated as literals (7 days in five places on the server and two on the frontend, 4 and 24 hours in market code) and ranges used three separators (`a–b`, `a – b`, `a to b`).

## Decision
- One staleness table keyed by evidence source: `Design/evidence.ts` (frontend) and `Staleness/StalenessLimits.cs` (server). Existing values are unchanged. Where limits differ on purpose (mailbox 3 days, unsaved lockouts 24 hours, market 4 and 24 hours) the reason sits next to the value and in `docs/architecture/evidence-vocabulary.md`.
- `formatRelative` stays the one age formatter. `formatRange` is the one range formatter: en dash for compact ends, `to`/`til` when an end contains a space; equal ends read as one value.
- Forecast staleness (scales with the horizon) and user-set sell and deals thresholds are not in the table; table values are their defaults.
- Terms link to the glossary (B-383); the limits are not yet player settings.

## Consequences
Behaviour is unchanged except text: idle cooldown and played-time ranges with spaces now read `a to b`, and a skill chance range that rounds to equal ends reads as one value. The remaining screen templates are listed in the audit as follow-up.
