# ADR 0151: Recap comparisons and personal records

## Status

Accepted. Not built, tested or run; proxy generation and runtime behavior are unverified.

## Decision

Recap compares the selected inclusive range to the immediately preceding range of the same number of calendar dates in the selected time zone. As in Recap, future observations never count; a selected week may still be in progress. Show each recorded total and its sample size. The change is a signed difference in the metric's units, not a percentage. Do not show a change if either side lacks data. An observed zero is still data.

Records are the highest recorded totals across finished Monday–Sunday weeks in the selected time zone, independent of the selected range. Use the most recent week to break a tie. “Finished” describes the calendar week, not how completely that week was recorded.

| Metric | Evidence | Sample size |
| --- | --- | --- |
| Realized net cash | All counted ledger flows, using the existing reconciliation rules. Aggregate on the server from the same stream as the ledger period block; do not use the recent-lines display cap. | Cash flows |
| Active farming time | Completed sessions with measured active duration, assigned to their ending date as in Recap. | Timed sessions |
| Levels gained | Explicit dated level-ups from Leveling and AutoBiographer. Count a character and attained level once, preferring the addon level-up date, and do not infer missing levels. | Level-ups |
| Measured played time | Difference between a character's first and last retained `/played` readings strictly inside each range; require two distinct reading times and no counter decrease. Do not extrapolate between weeks or use Recap's optional earlier baseline for this comparison. | Characters with usable readings |
| Quest turn-ins | Dated AutoBiographer turn-ins, not overall quest completion. | Turn-ins |

No new persistence, notifications, streaks or demo fixtures. Sample ledger flows and farming sessions and demo characters are excluded; demo workspaces have no comparisons or records. Other blocks do not automatically qualify: for example, a retained balance is not income, and a cooldown record is not evidence of cooldown use. Both new blocks appear in the English and Norwegian Bokmål screen and Markdown export.

## Consequences

Records can change with late imports, ledger edits and the selected time zone. Sparse observations still produce recorded totals, not an estimate of all activity. The ledger observes source changes and re-evaluates when the range is selected; an open fixed-range view may need refreshing at a week boundary when no ledger sources change.
