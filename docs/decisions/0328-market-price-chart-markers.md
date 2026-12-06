# ADR 0328: Show own sales and dated content beside market asks

Status: Accepted, unverified (B-525).

## Decision

A live, read-only item chart query derives markers for the workspace, market, item and visible history window. It does not write events or change stored prices, the ask scale, Ledger or the content timeline. Fixture charts and demo workspaces do not combine real evidence with sample prices.

- **Own sales:** Use the Ledger's counted, non-sample itemized sales with a recorded date and positive quantity. Ledger reconciliation, including duplicate and transfer handling, applies before selection. Portfolio sells use the position's exact market key. Farm, auction mail and Journalator sales use the character's recorded market; unidentified items, quantities or markets are not guessed. Mail timestamps are observations, not sale times. Net proceeds exclude returned deposits. Send exact integer digits for quantity and copper; net per unit is marked approximate if not a whole copper amount.
- **Content:** Use B-110 facts with a confirmed active effective date (including confirmed reschedules), a source announcement in the market's region and ruleset, and a web link. Show explicit item facts and region/ruleset release or hotfix facts whose scope is not restricted to a different item, recipe, profession or activity. Tentative, cancelled and rejected facts are not plotted; the content timeline retains their separate statuses.
- **Presentation:** Keep the existing build markers. Use separate diamonds for sales and long dashed lines for content. Sales outside the ask scale appear as date-only diamonds rather than moving the scale. A chronological list identifies the date, type, amount and source even when chart marks overlap; content entries link to the source. Temporal proximity is not evidence of causation.

## Verification

Build, proxy generation, live query behavior (including reconciliation and reschedules), and the chart/list at narrow widths and keyboard zoom remain unverified.
