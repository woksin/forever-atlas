# ADR 0232 — Synthetic Price Gap Lab (MR-M1 / B-460)

**Status:** Accepted for MR-M1; integration verification pending.

## Context

The [Market Reset & Opportunity Intelligence addendum](../features/market-opportunities/MARKET_RESET_INTELLIGENCE.md) needs to show what a book actually costs to walk and what modeled sales would return. Summary prices cannot prove exact depth. A remaining ask is not a sale, and the Forever fee/lot rules and provider rights are not established by the fixture.

## Decision

- Keep exact-price normalization, acquisition, and valuation pure in `ForeverAtlas/Market/Opportunities`. Use existing `MarketKey`, `MarketItemId`, provider capabilities, and browser money format. Require coherent market/item identity, verified tradability/variant and complete depth for exact fills; reject invalid quantities, prices, duplicates and overflow. Divisible rows require verified non-owned depth. Own lots are ineligible; their presence blocks prefix inference conservatively. Unknown ownership blocks exact fills; bid-only rows never participate in the buyout book.
- Sort whole lots by checked cross multiplication, retaining exact totals even with fractional unit asks. A prefix removes every lot at each selected rational price. Fixed quantities use a bounded minimum-cost whole-lot cover with minimum excess as the tie-break; divisible depth can fill individual units. Report incomplete fills explicitly. No remaining ask means unknown next price and no ranked plan. The lab never returns a ranked purchase recommendation, even for complete books.
- Default off: `Market:Opportunities:EnableDemo=true` (`Market__Opportunities__EnableDemo=true` in environment variables) enables only the bundled synthetic replay. The link lives in Market; a direct URL still checks the flag server-side. The JSON is embedded from the documentation, with no third-party data rights implicated. Reuse `eu/demo/horde` for scope; replay examples have deterministic `MarketItemId`s not inserted into the market catalog. The books stay in memory, apart from ingestion, profiles, history, ledger, SQLite, and Chronicle. There are no commands, background refresh, personal data, MCP tools or game actions. Both timestamps and the optional expired evaluation use a fixed fixture clock, never masquerading as fresh game data. No real-source adapter is enabled by this flag.
- Target and fallback are explicit sensitivities. The next ask is not a default sale price. Blank exit inputs block valuation; a fallback of zero is an explicit no-recovery assumption. Historical reference, trend, demand, refills, and queue position are unknown in M1; robust historical references and live evidence are M2 work. The horizon labels the user's counts rather than implying a predictive model.
- **Fees unverified on Forever.** Scenario inputs set the cut (basis points), assumed lost fees/deposits, and open deposit cash independently. The demo presets use 500 bp strictly to match the worked fixture. Net proceeds round down once per aggregate target/fallback leg, a conservative model assumption, not a game rule. Open deposits lower horizon cash but not economic gain; lost deposits lower both, once. Cash required includes acquisition plus both fee/deposit amounts; otherwise there is no modeled acquisition surcharge. Holding fallback inventory is the default; liquidation moves that recovery into realized scenario cash instead. Break-even quantities and prices use discrete copper rounding; an impossible break-even is unknown/infeasible, not zero. No sale probabilities are assigned.

## Public Arc queries

Under the `Market/Opportunities/Lab` slice; the next backend build generates `Lab.ts` and proxy enums. The frontend uses those proxies only, with debounced scenario arguments.

| Query | Inputs | Output |
| --- | --- | --- |
| `ListOpportunityDemoBooks` | None | `OpportunityDemoBooks`: typed status/reason, synthetic books with market/item IDs, replay evidence, exact ask ratios, row/cumulative buyouts, bid-only count and scenario presets. Blocked with no books when disabled. |
| `EvaluateOpportunityScenario` | `marketKey`, `itemId` (`MarketItemId`), `strategy` (`PriceGapScenario`/`FixedQuantity`), `amount` (1–500 tiers or 1–1,000 units), `cashCapCopper`, `horizonHours` (2/6/24/72/168), nullable `targetCopper`/`fallbackCopper`, `feeBasisPoints` (0–10,000), `lostFeesCopper`, `openDepositCopper`, `baseTargetUnits`, `optimisticTargetUnits`, `liquidateFallback`, `replayExpired` | `OpportunityScenario`: `Available`/`Unknown`/`Stale`/`Blocked` and reason, evidence, acquisition fill/cost/excess/shortfall/lot IDs, exact average/marginal/next ask, gap versus last removed ask, cash required, assumptions, collapse/base/optimistic/all-at-target results, break-even metrics and `rankedPurchaseAllowed=false`. The next ask is `Unknown` for an exhausted prefix and `NotApplicable` for fixed-quantity fills. |

Money is lossless invariant integer copper strings, signed on outputs where relevant. Inputs permit up to 100,000,000,000 copper each. Whole-lot sizes and processing are bounded; valuations cap the position at 2,000 units. A rational unit price transports its exact total and integer divisor as separate values.

## Verification and open gates

Fixture-driven specs cover MR01/MR07 (prefix and exhaustion), MR02–MR05 (valuation and break-even), MR06 (whole lots), MR08 (partial/unknown ownership), MR20 (non-default fees), and MR21 (deposit treatment). Additional cases exercise the disabled flag, invalid inputs, market and freshness gates, malformed books, rational sorting, and own/bid-only auction distinctions. They are written but unrun: release build, generated query/enum drift, specs, frontend type/lint/build and interactive validation are deferred to the final integration gate. Real lot divisibility, game cut/rounding/deposits and permitted live-source coverage and rights require independent Forever validation before any non-demo use.
