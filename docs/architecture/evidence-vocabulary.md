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
| Today (overview, advice, login route, mail collection, activity yield) | `formatRelative` | `formatRange` | `isStale`, 7 days (server counts the same) |
| Agenda (timers, mail, lockouts, world buffs, repair items) | `formatRelative` | none | 7 d; mailbox 3 d; unsaved lockouts 24 h |
| Inventory (holdings, mail routing, restock) | `formatRelative` | `formatRange` (units per week, lifetime days) | 7 d (`Knowledge`) |
| Market (prices, deals, selling, sources, watchlist) | `formatRelative` | `formatRange` (scan import dates) | 4 h fresh, 24 h stale; deals and sell thresholds are settings |
| Characters hub, Coverage | `formatRelative` | none | 7 d (`freshnessOf`) |
| Progression (gear, leveling, quests, reputation, raid prep, training) | `formatRelative` | `formatRange` (pace dates, minutes, reputation rate and ETA, leveling pace) | 7 d |
| Professions (cooldowns, skill path) | `formatRelative` | `formatRange` (idle value, skill chance) | 7 d |
| Goals, Recap, Forecasting, Workshop | `formatRelative` (Recap uses dates) | `formatRange` (Goals, Recap, Workshop); Forecasting date sentences unchanged | forecasts: horizon-scaled |

Migrated: the 7-day limit in `isStale`, the Market freshness limits, and all server constants in the table. Every value range that screens build (see below) now goes through `formatRange`; ages all go through `formatRelative`; nothing else on the frontend holds its own staleness limit (`mailExpiryWindowMs` is an expiry-soon window, not a staleness limit).

## Ranges now on `formatRange`

Idle cooldown values, skill path chances, played-time pace dates, Today (gold range, plan sum, activity yield per hour, login route minutes), Goals gold feasibility (pace and rates), Recap scorecard, Inventory restock (units per week, lifetime days), Reputation rate and ETA, Leveling pace range, Progression minutes, Workshop variable output, and the Market scan import date range. Their text templates keep the unit words (`{range} min`, `{range} gold/h`) and receive the formatted range.

Text changes: two equal ends now read as one value everywhere; values with ordinary spaces (prices, durations, dates) read `a to b` / `a til b`, compact numbers `a–b`.

## Sentences migrated by B-403

Date and page ranges now go through `formatRange` with the active locale: Forecasting (source window, backtest summary, price basket note, published index body), Market saved price import summary, Trade performance range, Quests page range (`{range} of {total}`), and the Recap period line on the page and in the Markdown copy (`recapMarkdown` takes the locale). Templates take one `{range}` placeholder; dates with spaces read `a to b` / `a til b`, compact values `a–b`. Text change: the Recap line and the Trade performance line no longer say "through" / "til og med"; equal ends read as one value.

Exports: the Today advice Markdown and the other download files hold ISO instants and structured fields, not age or range sentences, so nothing needed to change. MCP results: structured fields (`OldestAgeSeconds`, `NewestAgeSeconds`, timestamps) are unchanged; the C# tool text holds no age or range sentence to migrate. Addon: `/atlas due` header and the stale report line use `ns.RelativeAge` (`3d ago`, `5h ago`, `just now`, matching `formatRelative`), strings in English and Norwegian Bokmål (`for 3 d. siden`). The stale report used to say `N days ago`.

## Leftovers migrated (B-403, second part)

The Today plan history `estimatedRange` sentence and the Recap highlight sentences (`previousRange`, `best`) now take one `{range}` placeholder filled by `formatRange` with the active locale; money ends are formatted as text first, so they read `a to b` / `a til b` as before. Recap dates read `a–b`. Text change: "Previous period" and the best-week line no longer say "through" / "til og med"; equal ends read as one value. Addon: `ns.Age` now returns `ns.RelativeAge` wording (`3d ago`, `for 3 d. siden`) instead of `00:12:00 ago` / `3d 4h ago`; the holdings tooltip "Also on" line and the data broker cache age use `ns.RelativeAge` too (the "ago" / "siden" word moved from the template into the age). The addon panel, tooltip, chat and Settings lines around the age were hardcoded English; they now come from the locale tables (`Locales/enUS.lua`, `Locales/nbNO.lua`) with format placeholders, so the age sits inside a Norwegian sentence in Norwegian. Left in English on purpose: the addon and item names, `Forever Atlas:` chat prefix, slash commands, raw codes shown as-is (reason codes, source, model, confidence, location labels, difficulty names), the `g`/`s`/`c` money units, and enUS-only strings that already lived in the locale tables (the four cache tooltip titles). Not run in game.

## Glossary links on chips

The glossary hint now also sits on the estimate chip and the demo chip (`Design/Planning.tsx`, Progression demo chip) and on the Coverage stale chip, next to the completeness, freshness, confidence and fixture chips that already had it.

## Left over

- Still as written: ISO file names (Trade performance CSV name), and the addon's true durations (`ns.Duration`: session elapsed time and the countdown in `Due in …`), which are lengths of time, not ages.
- No lint or spec yet fails on a new literal age or range template (the second half of B-403).
- The limits are constants, not yet player settings. Forecast staleness stays horizon-scaled and the sell and deals thresholds stay player settings.
