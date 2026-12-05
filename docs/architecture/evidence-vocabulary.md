# Evidence vocabulary and audit (B-391, ADR 0190)

One way to say how old a figure is, how wide it is and when it stops being trusted. Terms: observed, inferred, range, estimate, fresh, stale, unknown, fixture. Their meanings are in the in-app Glossary (B-383, `ForeverAtlas/Glossary/glossaryTerms.ts`, route `/glossary`); this page does not redefine them.

## Shared helpers

| Need | Helper | Rule |
| --- | --- | --- |
| Age | `formatRelative` (`Design/format.ts`) | `3d ago` / `just now` / `Never` (no value). English compact, Norwegian via `Intl.RelativeTimeFormat`. All screens already call this one function. |
| Range | `formatRange` (`Design/evidence.ts`) | `low–high` for compact values, `low to high` (`til`) when an end contains a space, e.g. a price. Equal ends read as one value. A missing end is never invented. |
| Staleness limit | `stalenessLimits` (`Design/evidence.ts`), mirror `Staleness/StalenessLimits.cs` | One table keyed by evidence source. Frontend and server change together. |

## Staleness limits

| Source | Limit | Used by | Why this value |
| --- | --- | --- | --- |
| `characterSection` | 7 days | Today account summary, character hub and Coverage freshness, Holdings knowledge, Agenda repair items, Login route, Raid prep, Sell stock expiry, mail routing export, Skill path plan | An import per week keeps the account usable. The account summary rule. |
| `recordedTimer` | 7 days | Agenda timers, lockout matrix saved entries | A timer is recorded by an import, so it follows character sections. |
| `mailbox` | 3 days (intentionally shorter) | Agenda mail expiry | Mail may have been collected; returned or new mail changes the earliest expiry. |
| `marketFresh` | 4 hours | Market chips, watchlist alerts, auction comparison | One missed provider update at an hourly to two-hourly cadence. The sell advisor and deals scan default to the same value through their own settings (`maxAgeHours`, `maxScanAgeHours`). |
| `marketStale` | 24 hours | Market chips (aging until stale), price bands market value | Past a day a price should not drive a decision. |
| `unsavedLockout` | 24 hours (intentionally shorter) | Lockout matrix unsaved counts | Unsaved instance entries age out quickly. |

Not in the table, on purpose: forecast staleness (`ForecastEngine.StaleAfter`) scales with the forecast horizon (6 to 48 hours), the Viewing "aging" mark (2 hours) is a display hint for forecasts, and user settings (sell and deals thresholds) are the player's own choice with the table value as default.

## Audit: how each screen shows ages, ranges and staleness

| Screen | Age | Range | Staleness |
| --- | --- | --- | --- |
| Today (overview, advice, login route, mail collection, activity yield) | `formatRelative` | own `{low}–{high}` / `{low} to {high}` templates | `isStale`, 7 days (server counts the same) |
| Agenda (timers, mail, lockouts, world buffs, repair items) | `formatRelative` | none | 7 d; mailbox 3 d; unsaved lockouts 24 h |
| Inventory (holdings, mail routing, restock) | `formatRelative` | own `{low}–{high}` templates (units/week, days) | 7 d (`Knowledge`) |
| Market (prices, deals, selling, sources, watchlist) | `formatRelative` | own templates (`{from} to {to}`) | 4 h fresh, 24 h stale; deals and sell thresholds are settings |
| Characters hub, Coverage | `formatRelative` | none | 7 d (`freshnessOf`) |
| Progression (gear, leveling, quests, reputation, raid prep, training) | `formatRelative` | **migrated**: played-time pace dates use `formatRange`; minutes/reputation ranges keep own templates | 7 d |
| Professions (cooldowns, skill path) | `formatRelative` | **migrated**: idle value range and skill chance range use `formatRange` | 7 d |
| Goals, Recap, Forecasting, Workshop | `formatRelative` (Recap uses dates) | own templates | forecasts: horizon-scaled |

Migrated in this change: the 7-day limit in `isStale`, the Market freshness limits, and all server constants in the table. Ranges migrated: idle cooldown values, skill path chances, played-time pace dates (no `{low} – {high}` with spaces any more).

## Remaining ad hoc formatting (follow-up)

These range templates still live in per-screen text files and read acceptably, but are not yet routed through `formatRange`: Today (`todayText` range, estimated range), Goals, Recap, Inventory (`perWeek`, lifetime days), Reputation rate and ETA, Leveling ETA, Progression minutes, Login route minutes, Activity yield gold per hour, Workshop variable output, Market sources date range. They carry unit words in the template, so moving them needs a translated-template variant of `formatRange`. Exports, MCP results and the in-game addon line were not audited and are not changed.
