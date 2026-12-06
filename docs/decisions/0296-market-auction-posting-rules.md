# ADR 0296: Manual auction posting rules

**Status:** Implemented, unverified (B-494)

## Context

The Sell Advisor compares retained evidence and the relist worklist prioritizes imported listing reviews. Neither lets players carry their own posting strategy into the addon. A missing ask, an ended listing, and an observed sale are different facts. A preview must never submit, cancel, relist, fill a game form, or initiate an auction scan.

## Decision

- Save at most 100 workspace rules on the existing sell-preferences stream. The stable scope is an item ID, observed catalog class and optional subclass ID, or the default. Precedence is item, subclass, class, default; missing metadata does not imply a category. `auction-posting-rule-set` and `auction-posting-rule-removed` support replay, scoped undo, workspace erasure, and optional backup/restore/merge data. A legacy backup with no rules adds none.
- Use a labelled, fresh non-fixture ask in the same market, subtract a copper amount or basis-point percentage, round down, and cap at the maximum. Use the normal price only with fresh evidence explicitly reporting no supply, not an absent or stale observation. Classify the candidate against the retained ask using the existing below/near/above bands; the band is not a predicted sale.
- Compare conservative net stack copper (B-366's after-cut value minus one at-risk deposit) with a per-unit floor rounded up after applying the multiplier. A floor is fixed copper, observed vendor sell, or the lowest supported direct reagent-ask cost per output from an observed recipe. Craft cost requires fresh accepted asks for every reagent in the same market and does not assume a recipe is craftable now, expand intermediate recipes, or use fixtures. Missing comparable ask, floor, or deposit yields a hold, as does a non-positive or below-floor result. Duration and fee rates are player assumptions; changing duration alone does not change the fee model.
- On held stock, retain all existing protection checks and allocate up to the post cap in complete stacks per character and item, after reserving the keep quantity from known eligible stock. The catalog stack limit bounds the configured size when observed. The cap limits proposals, not the player's live auctions. The relist worklist adds conditional price/hold evidence, not a claim that a retained stack was returned or can be relisted now. Its ranking and the baseline selling calculation are unchanged.
- The existing private Sell JSON → Connector → `AuctionPost` path carries optional `stackSize` and `durationHours` on rule-generated post rows only, with `rule-ask` or `rule-normal` reason codes. Holds suppress the legacy post fallback for matching stock, without changing non-post hints. The export suggests only complete stacks available from bags and expires with its supporting evidence; no cached row can post. Exports use Sell schema 3 only when they contain a rule-generated post row; otherwise they keep the exact schema-2 format. The updated Connector and addon accept schemas 1–3. Older addons ignore schema 3 sell files; update the addon and Connector for rule hints.

## Verification outstanding

Build and proxy generation, server and Connector specs, React rendering, Lua/package checks, and an in-client manual posting dry run were not run for this slice.
