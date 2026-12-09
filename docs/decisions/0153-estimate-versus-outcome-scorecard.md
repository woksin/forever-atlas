# ADR 0153: Estimate-versus-outcome scorecard from estimates saved before the outcome

## Status

Accepted. Not built, tested or run; the generated Arc proxy (`Recap/Scorecard/Scorecard.ts`) and live behavior are unverified.

## Context

B-330 asks for a weekly comparison of Today and Farming estimates with realized cash and finished farm sessions, as ranges, without recalibrating any ranking. A comparison is only honest when the estimate was recorded before the outcome it is compared with. What is persisted at decision time today:

| Estimate | Persisted? | Outcome it can be paired with |
|---|---|---|
| Today plan step (`recommendation-generated`: expected copper midpoint, planned minutes, evaluated-at) | Yes, when the player saves a session plan | A finished farm session the player linked to the step (`recommendation-farm-session-linked`), farm kind only |
| Today session plan (`session-plan-generated`: low/mid/high for the whole plan) | Yes | None. No recorded cash is attributed to a plan as a whole |
| Today advice that was shown but not saved | No | — |
| Player-entered outcome on completing an activity (`activity-completed`) | Only the latest completion per activity is kept in the read model | A manual figure, not observed cash |
| Farm route ranking rates | No. `FarmSessionStarted` carries no estimated rate | — |
| Farm loot valuation at session end (`FarmSessionEnded`: unit prices per item) | Yes | Later recorded sales of that loot (`farm-loot-sold`: net proceeds per item and quantity) |

A farm session's raw gold, sales and costs are ledger lines, so the "realized ledger cash" of a linked session is its recorded net cash. Ledger cash of a whole week cannot be attributed to advice and is already in Recap's ledger block.

## Decision

- Add one read-only query, `AdviceScorecard.ScorecardForWorkspace(workspaceId, timeZoneId)`, composed on read from existing read models (`SavedRecommendation`, `SavedFarmSessionLink`, `FarmSession`, `WorkspaceContents`). **No new event, command or stored read model.** The existing events already hold every estimate used, so no advice snapshot event was added.
- **Today farm estimates versus linked sessions.** One pair is a saved farm-kind plan step and the finished, non-sample session linked to it. A pair counts only when the step has an expected-copper figure and planned minutes, was evaluated at or before the session's start, and the session has at least one active minute and known cash (a LootAppraiser import without cash lines has unknown cash). Other linked pairs are left out and counted. Pairs are grouped by the week of the session's end.
  - Estimate: the sum of the saved midpoints, with planned minutes. Only the midpoint is persisted per step, so the estimate is a point, not a range.
  - Outcome: a range from recorded net cash to cash plus the current estimate of unsold loot. The upper end is unknown ("at least") when any unsold loot of any pair is unpriced.
  - Per-hour rates divide by planned minutes and by recorded active time, and the outcome is given as a share of the estimate on those rates, because a session rarely lasts the planned minutes.
- **Farm loot estimates versus later sales.** For each sale line recorded at or after the session's end-of-session valuation, the value of the sold units in that valuation (market reference, else vendor price) is compared with the recorded net proceeds, grouped by the week of the sale. The share is given for the week and as the lowest-to-highest single sale. Sales during a session, items the valuation did not price and sessions ended without a valuation are left out.
- A week with fewer than 3 pairs (or 3 sales) shows its counts and sums but no rate or share: "Not enough evidence". The server withholds the figures; the client does not compute them.
- Weeks are Monday–Sunday in the time zone chosen on Recap (UTC when the zone is not recognized). The 12 most recent weeks with evidence are returned per table.
- Demo workspaces return no rows and are labeled; sample sessions are excluded.
- The scorecard is a panel at the end of Recap, independent of the chosen period and not part of the Markdown copy. English and Norwegian Bokmål.
- Nothing reads the scorecard. Today's planning engine and the farm route ranking are unchanged.

## Not done, and why

- **Non-farm Today steps** have no recorded outcome. The player-entered completion figure is manual and only the latest one per activity is retained, so past weeks would change as activities recur.
- **Whole-plan low/mid/high** is not compared: plans are regenerated freely and no cash is attributed to a plan.
- **Farm route ranking rates** are not persisted when a session starts, so they are not compared.

## Consequences

The Today table needs the player to save a plan, farm and link the session, so it fills slowly. The 3-sample floor is a display floor chosen here; three pairs are thin evidence and the count is shown.

Loot proceeds are net of fees while the valuation is a reference or vendor unit price, so a share below 100% partly reflects fees. Unsold units are not in the loot table, so it says nothing about loot that never sold.

The upper end of the session outcome uses the latest valuation of unsold loot, so it moves when loot is repriced or sold.

`FarmSessionMath.UnitEstimate` became internal so the scorecard prices a unit the same way as the journal.

## Follow-on

- Persist the low and high gold figures on `recommendation-generated` (additive, nullable) so the estimate becomes a range.
- Persist the ranked route's estimated rate on session start to compare Farming's ranking directly.
- Keep a bounded per-occurrence log of entered completion outcomes if non-farm steps should be scored.
