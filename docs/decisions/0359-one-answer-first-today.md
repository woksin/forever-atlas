# ADR 0359: One answer first on Today

**Status:** Accepted, partly delivered (B-577 part 1, Today; the farm ranking and the market item view follow).

## Context

Today already ranks actions (B-018) and explains each one in an evidence drawer, but it opened on a strip, metrics and a detail card. The player had to read before seeing what to do. goldscope.gg leads with one answer and its basis (ADDON_LANDSCAPE §4.27).

## Decision

- The Today next-action card leads with the top-ranked action as its heading, its expected middle value in large type, and one basis line: "Example data" for the demo workspace or fixture prices, "Calculated from AH scan {time}" when the market has a scan, otherwise "Vendor prices used: no scan". The basis comes from what the advice already reports (`isDemo`, `strip.hasMarketData`, `marketIsFixture`, `marketDataAt`); no server field is added.
- "Why this?" opens the existing evidence drawer.
- The next ranked actions that can be done or verified (blocked and superseded rows excluded, at most four) follow as compact rows. Choosing one makes it the headline in local state only: no navigation and no URL change. The server-computed ranking and its hero are unchanged, and the comparison lines are shown only for the server's hero.
- With no characters, the card is one plain line and one action to import data. All other Today content stays below, unchanged.
- The card is the first content under the page title, above the metric cards, signals and the rest of the advisor. The advisor renders it first and takes the other Today content as children, so there is no second advice query and the rest of the page shows while the advice loads. The reason lines sit behind a "More reasons" disclosure.
- English and Norwegian text lives in the Today catalog.

## Consequences

- Values stay integer copper computed on the server; the client only picks and formats.
- The choice resets when the page is left; it is not a preference.
