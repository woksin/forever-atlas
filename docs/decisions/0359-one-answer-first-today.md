# ADR 0359: One answer first on Today

**Status:** Accepted, delivered (B-577: Today, the farm ranking and the market item view).

## Context

Today already ranks actions (B-018) and explains each one in an evidence drawer, but it opened on a strip, metrics and a detail card. The player had to read before seeing what to do. goldscope.gg leads with one answer and its basis (ADDON_LANDSCAPE §4.27).

## Decision

- The Today next-action card leads with the top-ranked action as its heading, its expected middle value in large type, and one basis line: "Example data" for the demo workspace or fixture prices, "Calculated from AH scan {time}" when the market has a scan, otherwise "Vendor prices used: no scan". The basis comes from what the advice already reports (`isDemo`, `strip.hasMarketData`, `marketIsFixture`, `marketDataAt`); no server field is added.
- "Why this?" opens the existing evidence drawer.
- The next ranked actions that can be done or verified (blocked and superseded rows excluded, at most four) follow as compact rows. Choosing one makes it the headline in local state only: no navigation and no URL change. The server-computed ranking and its hero are unchanged, and the comparison lines are shown only for the server's hero.
- With no characters, the card is one plain line and one action to import data. All other Today content stays below, unchanged.
- The card is the first content under the page title, above the metric cards, signals and the rest of the advisor. The advisor renders it first and takes the other Today content as children, so there is no second advice query and the rest of the page shows while the advice loads. The reason lines sit behind a "More reasons" disclosure.
- English and Norwegian text lives in the Today catalog.
- The Farming page opens on a best-route card (the top of the existing per-workspace ranking, gold per hour in large type, basis "From N recorded sessions", "Community benchmark only" or "Example data" from the ranking's session counts and fixture flag, up to four alternatives chosen in local state). With nothing ranked it shows one line and a "Log a farming session" action. The ranking table stays below.
- The market item page leads with the reference price (market middle) in large type, or the lowest listed price labelled as the current price when there is no reference, plus a basis line ("From AH scan {time}", "Example data", or the source and age for a non-scan quote). The read model has no suggested price, so none is invented. Both cards use `Design/HeadlineCard.tsx` with the Today card's styling.

## Consequences

- Values stay integer copper computed on the server; the client only picks and formats.
- The choice resets when the page is left; it is not a preference.
