# Forever Atlas — Market Reset & Opportunity Intelligence

**Implementation specification · v1.0 · 5 December 2026**  
**Repository:** `woksin/forever-atlas`  
**Parent:** `FOREVER_ATLAS_MASTER_SPEC.md`, especially §§11 (market/ledger), 12 (economics), 13 (addon), 15 (React), 16 (AI), 17–20 (security, testing, delivery).  
**Feature owner:** Markets / Opportunities.  
**Status:** Design and implementation contract, not shipped software. All sample numbers in this document and fixture files are synthetic, not live auction data.  

## 0. Directive to the implementor

Read the repository's AGENTS.md, installed Cratis **application** AI profiles, current implementation, master specification, design tokens and applicable source contracts first. Integrate into the existing architecture; do not scaffold another app or replace its existing storage, identity, component provider, ledger or market catalog. Use current Cratis idioms, generated Arc command/query proxies, model-bound Chronicle projections where suitable, and the existing React + Cratis Components/MUI theme. Verify actual framework package versions and APIs; the names and snippets below are domain contracts, not promises of exact SDK signatures. Implement end-to-end slices, real specifications and tests, documentation and fixture-backed stories. Commit working increments. Do not stop at mockups, an algorithm plan or a disconnected demo. If full order-book data or sufficient history is unavailable, ship the supported subset honestly, with explicit capability gates.

This addendum extends market research, bounded purchasing decisions, pricing simulations and sale planning. It does **not** supersede the master spec's prohibition on artificial manipulation services, market cornering, disruptive behavior or automated gameplay. The player may manually buy genuinely undervalued inventory and manually offer items for sale at reasonable evidence-supported prices. Model hypothetical price gaps and detect apparent resets; do not build a mechanism to force prices, defend a manipulated floor, monopolize essentials, coordinate price fixing or fabricate demand. No automatic buying, posting, cancelling, scanning loops that exceed game limits, or synthetic input. The product works for every supported player/market, with no hardcoded account, character, gold amount, raid time, currency fee or item list.

# 1. Product concept

A price reset occurs when the cheap part of an auction book disappears, exposing a significantly higher minimum ask. It may result from genuine buying, seller cancellations, expiring auctions, relisting, an incomplete scan or a deliberate reset. A higher ask does not imply higher completed-sale prices. The objective is **realized, risk-adjusted gold and efficient progression**, not maximization of the visible minimum price.

Create a submodule called **Opportunities**, with a Market Reset / Price Gap Lab within it. It finds purchases worth making even when the book refills, detects sudden price/depth changes, and compares all feasible ways for a player's account to capitalize on real demand. The most valuable result may be “do nothing,” “sell what you already have,” or “craft five potions,” not “buy the market.”

## 1.1 Strategy types (first-class, not a single score)

| Type | Mechanics | Typical input | Output |
|---|---|---|---|
| `DiscountedInventory` | Buy below robust reference where realistic resale justifies cost | Current full price tiers + historical reference | Bounded shopping suggestion |
| `PriceGapScenario` | Simulate the consequence of removing one or more cheap tiers | Price-level depth, feasible listing sizes | Cost, exposed ask, downside and sell-through; never an automatic transaction |
| `ResetResponse` | Detect abrupt repricing and recommend selling held stock when justified | Consecutive comparable books, owned stock | Small sale batch, evidence and expiry |
| `CraftIntoDemand` | Craft cheaply enough to profit from a price spike, natural or reset-induced | Recipe graph, eligible crafters, reagent depth | Craft batch, shopping/transfer tasks, opportunity cost |
| `InputArbitrage` | Compare holding/selling reagents vs transforming into outputs | Multi-recipe graph + same-market prices | Best feasible use of each scarce input |
| `DemandAccumulation` | Acquire inexpensive supply ahead of a verified event where consumption may increase | Content graph, regime, calendar, inventory | Staged entry and exit plan |
| `ReplenishmentWarning` | Warn of temporary high asks likely to collapse | Cost floors, stock additions, actual trades | Avoid entry / sell plan review |
| `ExitOpportunity` | Monetize inventory already owned where present value exceeds future value | Cost basis, owned stock, planned consumption | Prioritized sale suggestions |
| `NoAction` | No conservative evidence-supported opportunity | Missing data, weak economics, risk gates | Clear explanation, alternatives |

Strategies share calculations; they are not eight parallel implementations. A reset is an explanatory signal and a possible trigger, not a requirement to purchase anything. One item can have multiple mutually exclusive candidate actions. Do not double-count their demand, stock or capital.

## 1.2 User stories

- As a new player with little gold, find a few cheap materials with limited downside, not an expensive attempt to move a high-volume market.
- As a max-level crafter, detect that a consumable suddenly repriced and compare selling materials with crafting and selling outputs.
- As a multi-alt player, know which character owns stock, which can craft it, what transfer is needed and whether those materials are already reserved for raids or other goals.
- As a raider, protect the consumables and gold needed for upcoming raids before considering trade positions.
- As a player using imperfect public prices, distinguish a possible price gap from an actionable opportunity validated in the game.
- As a researcher, replay past opportunities chronologically, including unsuccessful ones, and measure realized cash, unsold stock and lost deposits.

# 2. Architecture and shared responsibilities

```mermaid
flowchart TD
    P[Permitted providers and user AH observations] --> N[Normalize and validate books]
    N --> W[(Market analytics SQLite)]
    W --> F[Market features and regime detection]
    K[Game catalog and content calendar] --> F
    F --> G[Generic candidate generator]
    A[Account, stock, recipes, cooldowns, goals] --> O[Personal opportunity optimizer]
    G --> O
    R[Recipe graph and cash / economic cost engine] --> O
    O --> V[Scenario valuation, risk gates, ranking]
    V --> Q[Arc query read models]
    Q --> UI[React Opportunities / Price Gap Lab]
    V --> J[User-selected plans and outcomes in Chronicle]
    J --> L[Ledger and personal learning]
    L --> O
    V --> C[Companion exports / advisory addon]
    Q --> M[Scoped read-only MCP tools]
```

Reuse the existing market ingestion, catalog, currency, craft graph, inventory reservations, personal ledger, forecasting, agenda, recommendation and provider capability modules. Put the new orchestration in `Markets/Opportunities`; pure numeric algorithms may reside in the existing analytics project. Avoid circular module dependencies. Market observations and calculations are not all domain events. Data acquisition and historical bulk data belong in app-owned analytical storage, subject to source rights. Chronicle records durable user intentions, eligible domain facts and decisions/outcomes, not every price tick or candidate. Work with SQLite-backed Chronicle kernel as documented in the master; do not reach into its internal tables.

A provider-neutral generic pass finds promising price gaps and anomalies per market. A second pass personalizes only those candidates worth evaluating against account resources. Account changes invalidate personal results without rescanning all markets. A changed recipe input or content event can invalidate relevant candidate outputs without full recomputation.

# 3. Data contracts and ingestion

## 3.1 Keys and units

- `MarketKey`: game, region, ruleset, faction/house and provider-to-canonical identity mapping. Do not assume old realm IDs or infer ownership from region. Game build is evidence metadata, with explicit compatibility boundaries. Do not combine neutral/faction prices or unrelated item variants.
- `ItemKey`: catalog ID and meaningful variant/random property/quality/bonus data where applicable. Do not merge different economic items; skip ambiguous variants. Binding restrictions, max stack size and auction eligibility are catalog facts. Item IDs, not localized strings, are primary keys.
- `PlayerScope`: authenticated application user/workspace + owned account(s) + selected market/character filter. Owned items only; shared/guild inventory excluded unless accessible and explicitly permitted by existing inventory model.
- Gold stored in checked integer copper, using `long`: 1g = 10,000c, 1s = 100c. Use decimal/ rational calculations for expected results, round only according to verified game mechanics or display rules. Quantities are integers. Always distinguish unit price, total lot buyout, lot size and number of lots. Never apply 5% to every house universally.
- `SnapshotId`: provider namespace + market + external observation ID or normalized content hash + observation timestamp, with exact deduplication. Same data from multiple aggregators is not independent evidence. Preserve source lineage and original timestamps.

## 3.2 Provider capabilities

Declare capabilities independently, not just a boolean `SupportsAuctionHouse`. Example names: `ItemSummary`, `PriceHistory`, `AggregateDepth`, `ExecutableLots`, `StableAuctionIds`, `RemainingTimeBand`, `SnapshotCompleteness`, `InferredSales`, `VerifiedPersonalSales`, `VendorPrices`, `RecipeData`, `ObservedAt`, `HistoricalRetention`, `DerivedPersistence`, `ModelTraining`, `Redistribution`. Each can be supported, unavailable, restricted or unverified. Provide coverage, expected cadence, actual observed time, last success, expiry, permission and failure reason. A provider returning an item median or a list of deals is not sufficient to calculate an exact buyout cost.

Current integration candidates (verify contracts and terms at implementation):

| Source | Useful for | Limitations / implementation choice |
|---|---|---|
| Blizzard official APIs | Game data, auction observations where supported | Forever endpoint availability is disputed among third parties. Discover with actual permitted credentials; verify ruleset/house, coverage, permissions and actual response. No assumed endpoint. |
| https://auctionhouse.tk.gg/data/ | Published depth, snapshots and inferred trades | Advertises hourly data and order books; verify schema, stable IDs, cadence and usage/retention rights before ingesting. |
| https://auctionhouse.fyi/docs/api | Player-observed order books, summaries, depth and history | Public reads advertised; check supported markets, completeness, cache, timestamps, usage terms. Data flow does not mandate using its desktop export mechanism. |
| https://ahledger.com/developers | Price history, deals, structures, crafting and time patterns | **Dec 10 2026 terms change:** honor attribution, cache limits, license restrictions on persistent archives/models and commercial use. Default to transient read-only evidence unless explicit rights permit otherwise. |
| https://wowforeverauction.com/methodology | Cross-check methods for inferred sales and book walking | Do not scrape unapproved endpoints; verify provider access/terms separately. |
| Own addon / existing allowed addon adapters | Fresh user observations and personal purchases/sales | Explicit user-initiated scans only if game API permits; observations may be partial; no live network from Lua. Actual recorded sales are stronger than inferred market exits. |

Apply rights **before** persistence or export. Restricted prices must not leak into immutable Chronicle events, snapshots, logs, debug dumps, saved AI conversations, backtest data, model training or addon files beyond allowed lifetime. Redact, use ephemeral caches, block persistent evidence-dependent plans when no legal durable representation exists, or retain only independently sourced user facts and minimal rights-permitted metadata. Do not assume derived values are exempt. If evidence expires, clearly mark plan stale/unverifiable and request a permitted refresh. Track terms revision and revalidate. Follow Cache-Control/ETag, 429 Retry-After, rate limits, jittered backoff and circuit breakers. No provider abuse or bypass.

## 3.3 Normalized records (domain shape, not exact framework syntax)

```csharp
public enum LotExecutionMode { DivisibleUnits, WholeLotOnly, Unknown }
public enum BookCoverage { Complete, Partial, SummaryOnly, Unknown }
public enum EvidenceKind { ObservedListing, InferredDisappearance, PersonalSale,
                           UserReported, CatalogFact, ModelEstimate }

public record PriceLevel(long UnitPriceCopper, long Units, int? ListingCount);
public record AuctionLot(string? SourceAuctionId, ItemKey Item, int Quantity,
    long TotalBuyoutCopper, string? TimeLeftBand, bool? IsOwnedByPlayer);
public record OrderBookObservation(SnapshotId Id, MarketKey Market, ItemKey Item,
    DateTimeOffset ObservedAt, DateTimeOffset RetrievedAt, string GameBuild,
    BookCoverage Coverage, LotExecutionMode ExecutionMode,
    IReadOnlyList<PriceLevel> Levels, IReadOnlyList<AuctionLot>? Lots,
    EvidenceReference Evidence);
```

Production representation may differ: whole-lot normalization must preserve exact total copper price even when per-unit price is fractional. Compare lot unit prices by checked rational multiplication or decimal, never rounded displayed unit price. Reject negative, zero-priced invalid, impossible quantities, overflow, duplicate IDs, unverified binding/variants, partial/error responses reported as empty books and crossed market identity. Do not infer a total depth from a provider's top-N results. Exclude own lots from recommendations to purchase; if ownership unknown, label and require manual validation. Store bid-only listings separately; do not include them as executable buyouts.

## 3.4 Storage and update lifecycle

Suggested analytical tables (adapt existing tables instead of duplicating): `market_observation`, `book_level`, `auction_lot` (only where needed/allowed), `market_feature`, `market_regime`, `opportunity_candidate`, `opportunity_scenario`, `model_run`, `backtest_outcome`. Index `(MarketKey, ItemKey, ObservedAt)` and `(MarketKey, StrategyType, ValidUntil, Score)`. Maintain latest coherent observation per item. Use bulk writes, transaction boundaries, retention, compaction, compressed archives where licensed. Keep raw high-volume data separate from personal Chronicle streams. Avoid full-book-per-account copies. No candidate row per price level forever. TTL and cache invalidation must be enforced even offline.

Import: validate source and rights → stage permitted data → atomic commit with unique observation key → derive changed item IDs → queue/coalesce recomputation → publish latest version → invalidate dependent plans when appropriate. Late snapshots may fill history but cannot overwrite newer current data. Replays are idempotent; missing scan intervals stay missing. Compare only compatible complete observations; do not treat an outage as a zero-supply shock. Keep publication cutoff and processing lag visible.

# 4. Market statistics and robust reference price

For each market/item, derive as available:

| Feature | Method |
|---|---|
| Current ask `A` | Minimum valid executable buyout unit price; label partial or stale |
| Depth `D(p)` | Sum units with ask ≤ p; show number of lots where known |
| Tier cost | Walk actual lots or divisible units; not `minAsk × requestedQuantity` |
| Lower-book reference | Quantity-aware robust lower-depth statistic; use stable comparable thresholds |
| Reference `R` | Time-weighted median of quality-filtered daily/hourly lower-book references over a selected baseline (initial 7d); exclude candidate spike from its own baseline; use 30d if supported; show method/source |
| Supply | Total comparable units and depth around reference; distinguish stock vs additions |
| Gap | `nextExecutableAsk / highestRemovedUnitPrice - 1`, separately `nextExecutableAsk / R - 1` |
| Turnover estimate | Provider's permitted estimate or model of eligible disappearances per time, with coverage and uncertainty |
| Replenishment | New/reappearing quantity at/below relevant price band per hour, excluding incompatible snapshots and known relists where possible |
| Price volatility | Robust dispersion of log reference returns, sample count and window; zero/missing handled explicitly |
| Time to price reversion | Historical intervals from similar observed shocks to a price band near baseline; right-censor cases not recovered |
| Content relevance | Versioned, sourced relationship between item, recipe, encounter, unlock, class and event; uncertainty explicit |
| Personal sell-through | Sold/posted quantity or lot counts by item, price band, time and horizon; censor open auctions; not a general market sale probability |

Use a robust median of comparable price observations rather than the most extreme current listing, and use bid/ask/units precisely: WoW books mostly expose asks, not exchange-style executable bids. There is no guaranteed exit price. Start with lower-book quantity-weighted median over the cheapest configured amount of stock (e.g. 10–20 units for liquid consumables), not a hardcoded method for every category. For low-stock/rare gear use item-specific lot and reference methods; if sample or executable depth is insufficient, return unknown. Separate raw median ask from the robust reference. Bound influence from snapshots that oversample one hour, missing periods and outliers; report how many unique periods were used.

Provisional readiness defaults (not facts about the game): at least 24 comparable hourly observations across ≥3 distinct days for a provisional baseline, and ≥48 observations across ≥7 days for stronger weekly comparisons; no hour-of-week seasonal adjustment until ≥3 comparable weekly cycles. Make configurable with versioned model parameters. Do not call history from a prior game regime directly comparable without adjustment. For brand-new markets, only allow explicitly labeled exploratory scenarios, not a high-confidence trade alert.

# 5. Price gap engine — exact acquisition cost

## 5.1 Candidate generation

For a sorted comparable book, enumerate prefixes ending at meaningful price tiers. A candidate prefix represents all eligible non-owned inventory that would need to be removed to expose a new price, not a promise that other users won't list more. For each:

```
Q = total units in included tiers
C = sum(exact buyout cost of included lots) + acquisition fees
NextAsk = first remaining comparable executable unit ask
Gap = (NextAsk / lastRemovedUnitAsk) - 1
ReferencePremium = (NextAsk / R) - 1
AverageCost = C / Q
```

If last tier removed and no remaining comparable ask, `NextAsk = Unknown`; do **not** propose an infinite price or infer a target. A partial/summary book cannot prove removal exposes a specific next ask; show “possible gap — verify full book.” Full acquisition must respect whole lots; when divisibility is known, allow bounded unit purchases. To simulate removing all tiers below a threshold, include *all* eligible lots below it, even if individually unattractive. Own low-priced lots, ambiguous variants and unknown buyouts mean the actual resulting market floor may differ; show caveat or block an executable prefix plan. If a cheaper ordinary flip requires fewer units than a prefix, evaluate it separately.

Pre-filters for compute efficiency (initial defaults, versioned and tunable): positive known cost; candidate gap ≥15%; at least one remaining tier; available depth ≥1; skip price tiers beyond budget; no unresolved variant, market or eligibility ambiguity for purchase suggestions. Also generate ordinary discount candidates without a visible gap (e.g. 15% below reference). Do not discard an excellent hold/produce/sell opportunity solely because a prefix fails. Enumerate at most K promising tiers (default 20 per item) and use prefix sums; do not search arbitrary combinations to force a price. Deeper analysis for a selected item may enumerate all eligible tiers.

## 5.2 Execution-aware book walk

- Divisible units: consume min(remaining, level quantity) at each level; return fill, cost, average and marginal price, unfilled units, snapshot reference.
- Whole lots: cheapest-unit-price greedy is valid for prefix removal but **not** necessarily minimum-cost purchase for a fixed requested quantity; solve bounded integer cover/knapsack for small candidate sets, or greedy with stated approximation and overbuy quantity/cost. Example: need 7 units, stack of 20 at 10c each versus 7-unit stack at 11c each — total cost 200c vs 77c; latter cheaper if excess isn't wanted.
- Never represent a partial purchase from an indivisible lot as available. Record exact acquired units including excess and model excess inventory recovery. Lot price, quantity and buyout are validated in game at execution time by the player, never automated. If insufficient depth, return partial estimate explicitly or reject the plan; never extrapolate current min price to unlimited quantities.

## 5.3 Sale price selection

The newly exposed ask is an **upper scenario reference**, not an expected executable sale. Generate distinct possible sale prices: conservative historical reference adjusted for recent regime, supported current demand/ask band, and optimistic price near next ask only if plausible. For short-lived price spikes, use time-window scenarios. Require a fallback liquidation price or a conservative unsold inventory valuation; vendor value only where valid and accessible. If no reliable exit or fallback evidence, show unranked/blocked rather than assume full profit. Validate tick size, fees and durations by actual rules. Do not hardcode undercutting by one copper or assume that it guarantees queue priority; use fair market prices and game mechanics.

# 6. Detect other players' resets and distinguish anomalies

Compare two complete observations with a known interval and compatible market/item variants. Compute `priceJump = A1/A0 - 1`, depth below the pre-shock reference band (e.g. 1.10R), quantity change, removed cheap tiers and newly added expensive tiers. With stable auction IDs and valid duration information, distinguish known reappearances/likely expirations from other disappearances. Disappearance is not purchase: cancellations and relists remain possible. Never identify, accuse, or publish a seller as a manipulator. No seller identity is needed.

```text
if books not comparable or gap too large:
    status = InsufficientEvidence
else if priceJump >= 25% and cheapDepthDrop >= 50%:
    signal = PossibleResetOrSupplyShock
    add evidence: removed tiers, remaining depth, age, provider, time gap
else if priceJump >= 25% and totalDepth grew substantially:
    signal = RepricingOrListingAnomaly
else:
    signal = NormalOrUnclassified
```

Initial thresholds are configurable; require meaningful absolute quantity/price changes relative to the market type, and a nonzero baseline. These are candidate signals, not proof of intentional reset. Distinguish:

- **Thin-book gap:** few cheap units remain; apparent high floor may be fragile.
- **Possible reset / supply shock:** material price rise, cheap depth loss within a comparable interval.
- **Demand-supported repricing:** higher prices persist across multiple observations and independent personal sale evidence or consistent qualified demand proxies support the new range. Still estimated.
- **Replenishing:** fresh units below the high ask appear faster than modeled demand, or book returns toward baseline.
- **Collapsed:** price/depth return to configured reference band (e.g. within 10%) or valid target no longer attainable. Do not record a loss without ownership/actual trade data.
- **Unknown:** stale, sparse, conflicting, partial, or incompatible evidence.

Do not create new candidates for every identical scan. Stable episode identity `(market,item,episodeStart,detectorVersion)`; debounce repeated changes and use hysteresis: configurable start and recovery thresholds, require ≥2 coherent observations for persistence labels, not for preliminary signal. Separate detection confidence from trade profitability. Reevaluate when a new book arrives, content changes, or candidate expires; allow an observed spike to be revised or invalidated. Preserve history only where licensed.

# 7. Liquidity, refill and sell-through mechanics

A trade is worthwhile only when enough units can sell in its intended horizon. A server-wide estimated 2,000 units/day is not the player's own expected sales. Market stock changing does not measure demand directly, and a price increase can reduce buyer demand. Do not conflate them.

## 7.1 V1 conservative scenario model

Use deterministic scenario ranges rather than unjustified probabilities. For each horizon H (2h, 6h, 24h, 72h, 7d), define:

- `EligibleDemand`: low/base/high units likely purchased across the market at plausible price band, if measurable from qualified history. Convert a daily rate to horizon with uncertainty; apply time-of-week adjustments only when sufficiently observed. If price-sensitive demand cannot be estimated, use clearly stated scenario multipliers and do not promote to calibrated prediction.
- `Ahead`: competitor units priced below the player's planned price, plus conservative treatment of equal-price supply; include partial/replenishing stock and actual queue rule only if verified. For a hypothetical reset prefix, remove only the purchased competitor units from the scenario.
- `Refill`: units likely to appear at lower/equal prices during the horizon; depends on ordinary restocking, crafting time/reagent accessibility, farmability, reset detectability and historical replenishment, not an assumed fixed percentage.
- `Share`: conservative account capture fraction conditional on eligible demand and competitors, learned from personal experience only after sufficient data. Avoid claiming this is a probability. Default 5–10% **illustrative** share cap for new players in high-volume markets, lower if appropriate. If no defensible basis, present scenario-only quantities with confidence warning.

A simple deliberately conservative bound for first release:

```
SellableScenarioUnits = min(positionUnits,
    floor(max(0, EligibleDemand - Ahead - Refill) * Share))
```

This is a heuristic bound, not a queue simulator. Define units and horizon consistently; count competitor refill only once. Avoid double-penalizing if a provider already reports net residual demand. If demand is unknown, `SellableScenarioUnits` unknown; allow user-controlled sell-through sensitivity but not a confident buy recommendation. `Share` must not be multiplied by a second personal sell probability for the same effect. Cap total own sales across overlapping opportunities for one market/item; reserve part of the book as queue risk. Display sample size and quality.

## 7.2 V2 measured survival and refill

From permitted historical complete books, build a discrete-time survival estimate for shocks: distribution of time to reversion toward R, time to refill at/under target, and probability of persistence at H conditional on observable features. Right-censor when monitoring stops; don't treat as collapsed. Use actual personal sale and post timestamps (including expired/open/cancelled outcomes), interval-censored listing events if necessary, and price bands to estimate time-to-sale. Maintain data sufficiency and regime confidence. Combine sale-before-reversion outcomes using a small discrete scenario tree or Monte Carlo once calibrated; do not treat price path, demand and refill as independent. Start with simple baseline and show fallback. Do not invent price elasticity coefficients when historical sales are weak. Model suppliers reacting to a higher price by lowering the optimistic probability, not pretending competitors stay absent.

# 8. Economics — precise cash and inventory accounting

## 8.1 Definitions

Separate three quantities: **new cash committed**, **economic opportunity cost**, and **cost basis**. Existing owned items have no new cash outlay but may have valuable alternatives (sell now, consume, use in another recipe). Historical cost basis determines realized accounting profit, not the decision about what to do next. Never count inventory as liquid gold or count an unsold auction as cash. Account-wide internal transfers are not profit. Deposits are a temporary cash commitment; refunded deposits are not income.

For each scenario s and horizon H:

```
C_cash = new purchases + new reagent/vendor/recipe costs + transfer cash cost
C_economic = C_cash + owned input opportunity value + cooldown opportunity value
                 + optional explicit time opportunity cost
Revenue_s = exact net auction proceeds for units actually expected sold
            + verified other realized proceeds (e.g. immediate vendor sale)
Residual_s = conservative net recovery value of inventory unsold at H
LossFees_s = nonrefunded deposits + cancellation/expiry charges + other lost fees
CashDelta_s = Revenue_s - C_cash - LossFees_s - openDepositCash_s
EconomicGain_s = Revenue_s + Residual_s - C_economic - LossFees_s
```

Open deposits are not permanent losses; they are unavailable cash until resolution. If recovery is already net of future fees, don't subtract them twice. If liquidation within H is explicitly modeled, put it in revenue, not residual. Keep unowned/bound/inaccessible stock out. Display `realized` only after reconciled ledger facts. For a held-stock comparison, use opportunity cost of best feasible alternative (or compute incremental difference vs alternative); do not pretend selling owned inventory is free profit. Personal consumption value is avoided spend, not sale revenue. Model recipe unlock costs and amortization explicitly when proposing unlock; do not assume every max-skilled character knows each recipe.

For a simple purchased position with Q units, acquisition cost C, fee f, target price P, fallback price F (net fee applied to fallback sale too), expected number N sold at target and loss fees L:

```
TargetNet = N * P * (1-f)
FallbackNet = (Q-N) * F * (1-f)  // or use verified vendor net instead
ProfitIfAllLiquidated = TargetNet + FallbackNet - C - L
BreakEvenAllAtTarget = (C + L) / (Q * (1-f))
MinTargetUnitsToBreakEven = ceil((C + L - Q*F*(1-f)) / ((P-F)*(1-f)))
```

Last equation requires P > F and Q > 0; clamp to 0 if fallback alone covers cost, mark infeasible if >Q; if P ≤ F use direct comparison. Exact fee rounding/lot behavior applies, so recompute discrete boundaries rather than rely solely on continuous formula. If fallback is only inventory mark, never label the result cash profit; display horizon cash separately. Break-even ROI denominator for a buy is cash/economic cost as labeled; for owned-only sell signals use incremental gain, not infinite ROI. Default display return percentages on economic cost, cash at risk separately.

## 8.2 Scenario weights and confidence

Always calculate pessimistic/base/optimistic outcomes, with correlated assumptions (fast refill generally coincides with lower prices and less target sell-through). Show scenario table and input source. In V1 there is no statistical evidence for assigned probabilities unless a calibrated model exists. Rank using conservative/base outcomes, not “expected” weighted returns from invented probabilities. Optional explicit user-entered scenario weights must sum to 1, marked as user assumptions. V2 calibrated model may produce probability-weighted EV, downside percentile, probability of loss and CVaR with model version, calibration metrics and sample coverage. Never show 87% probability because a weighted heuristic score is 87/100.

## 8.3 Fully worked synthetic price gap

The book contains 10 units at 0.80g, 15 at 0.85g, 15 at 0.90g, then 25 at 1.50g and 20 at 1.55g. Assume divisible units, full valid book, no own lots, faction fee 5% illustrative, no failed deposits for this example. Acquiring the first 40 costs **34.25g**; average cost **0.85625g**. The next observed ask would be 1.50g in the static model. Assume a possible sale price of 1.49g and ordinary fallback 0.80g. All-at-target net revenue 56.62g, theoretical profit 22.37g, ROI ~65.31%. This is an upper scenario, not the opportunity's expected return. Break-even all-at-one-price ~0.901316g; ceil to next copper before applying verified fee rounding. At 0.80g fallback and 1.49g target, at least **6 units** must sell at target to break even on total eventual liquidation, ignoring deposits. See fixture vectors.

| Scenario | Units sold at 1.49g | Remaining units marked from 0.80g gross fallback | Net cash from target sales | Cash delta before future liquidation | Total gain including residual |
|---|---:|---:|---:|---:|---:|
| Collapse | 0 | 40 | 0.00g | −34.25g | −3.85g |
| Base sensitivity | 12 | 28 | 16.986g | −17.264g | +4.016g |
| Optimistic | 30 | 10 | 42.465g | +8.215g | +15.815g |
| All sold at target | 40 | 0 | 56.62g | +22.37g | +22.37g |

Even a positive economic outcome may tie up most of the player's liquid gold. Do not equate all 40 units being listed with all 40 being sold.

## 8.4 Fees and cash reserve

House fee is a versioned fact. Current public Forever community measurements describe faction 5% and Blackwater 15%, but verify by ruleset/house and actual sale receipts. Auction deposits, minimum fee rounding, auction duration and stack rules must be validated in real client; do not reuse original Classic defaults blindly. Model expected failed deposits conservatively as a function of relist/expiry scenarios; at launch allow actual observed deposits or an explicit user-estimated fee input. Reserve upfront deposit cash on every proposed posting. Test cancellation, partial sales, open deposits, returned deposits and mailbox receipt duplication.

# 9. Crafting and inventory integration — the highest value strategy

For every sudden price rise or attractive demand signal, evaluate the same item through these alternatives, even if a price-gap purchase is unaffordable:

1. Already held, available and tradable → compare selling a small batch now vs holding, consuming or selling at baseline.
2. Craftable by any eligible owned character → check known recipe, skill, specialization, bind rules, profession modifiers, station/location, cooldown, materials, time and output count. Do not substitute a generic 300-skill check for recipe knowledge.
3. Recipe unlock available → evaluate setup cost and payback separately, include training/travel/access and conservative lifetime demand. Never auto-change professions.
4. Buy cheap finished goods → actual lot/depth cost.
5. Buy/transfer ingredients → graph optimization, vendor availability, other recipes, intermediate costs and reservations.
6. Farm ingredients → route/time/expected yield, travel, risk and alternative farming return; no “free materials.”
7. Sell ingredients directly → alternative opportunity if output margins are thin.
8. No action → always present when risk gates fail or alternative use is better.

Work with an existing crafting graph solver; use quantity-aware cost curves and shared stock. Count cooldown opportunity as the net benefit of the next-best use *over the same cooldown group/horizon*, not all hypothetical cooldown profits simultaneously. For nonrenewable daily/weekly inputs, reserve their capacity. Compare both cash and economic gain. For example, a new market ask of 1.49g, owned mats that could sell for 0.65g net plus 0.05g cash vial gives a 0.70g economic cost and 0.05g new cash spend. At 5% fee, gross incremental margin is 0.7155g if sold, before deposits/time. The competitor can also craft it cheaply; this increases refill risk. Calculate feasible small batches rather than multiplying the cheapest input by thousands.

When using owned input opportunity costs already valued net of sale fees, do not charge those same input AH fees again. For multiple simultaneous opportunities competing for the same Sungrass or Arcane Crystal, reserve stock once; generate mutually exclusive allocations. Respect the master spec's progression planner: raid consumables, gear, personal targets and required profession leveling can take precedence. Character-to-character mail travel/latency/cost and binding are real feasibility constraints; note current location, account and supported transfer routes.

# 10. Demand modeling and server progression

The market engine needs content awareness because a market reset just before a real demand shock behaves differently from a reset of an obsolete item. Reuse the content knowledge graph and actual calendar. Example edges: raid → encounter → mechanic → consumable category → eligible item/recipe → inputs; gear → enchant → reagents; phase → recipes and drop sources; patch → production or demand effect. Attach evidence, build, ruleset, event announced date, effective date, confidence and affected classes. Separate official confirmed facts from community observations and hypotheses. Never assume every fire-related item will rise because a raid includes fire damage.

Demand forecast stages: announcement / pre-positioning, preparation, launch, first progression sessions, reset-driven repeat demand, mature farm phase, next patch. Use observed local times with IANA timezone/calendar; store UTC; convert for display. Seasonality only after sufficient cycles. Include supply growth (more capped professions/characters, farming changes, recipe access), speculative inventory release and replacement gear. Inflation: maintain a permitted robust comparable basket of liquid items; distinguish broad index growth from specific relative price movements. Missing basket coverage means unknown; no inferred gold supply claim from auction turnover. Inflation factor is a feature, not a blanket buy signal.

Initial content-based impact factors are explicit scenario assumptions, not factual multipliers. Compare price movement since announcement to baseline — anticipated demand may already be priced in. Model at least two correlated outcomes: actual consumption rises versus speculators flood the market. After launch, use permitted demand proxies and observed raid outcomes to update. Cancel or invalidate an event-driven plan if the event shifts, the affected recipe changes, the relevant mechanic is unverified, or actual data contradicts assumptions. Prefer repeat-consumption items with credible use and adequate liquidation over rare recipe/speculative gear, but compute case by case. Do not hardcode a December 2026 schedule into logic.

# 11. Risk, budget and personalized ranking

## 11.1 Hard gates and explicit defaults

Settings per player/market, initial values **proposed product defaults**, not economic facts:

| Setting | Default |
|---|---|
| Max incremental capital per new speculative position | min(15% of available market gold, user hard cap if configured) |
| Max aggregate new speculative commitment | 40% of available market gold |
| Minimum protected cash reserve | max(user configured gold floor, 35% of current liquid gold, known near-term progression costs) |
| Max loss budget per position | 5% of available market gold |
| Base scenario target margin | ≥25% on new speculative buy; sell-owned/craft strategies use their own margin criteria |
| Minimum modeled recovery | Conservative loss no greater than configured loss budget; unknown fallback → no ranked purchase |
| Freshness for actionable book | max(2× provider normal cadence, 15 minutes), capped by source TTL; additionally require player in-game verification before manual purchase; hourly books explicitly delayed |
| Default horizon | 24h with 2h, 6h, 72h, 7d comparisons |
| Re-entry | Disabled by default for an existing exposed position; require new evidence and independent profitability, never automatic floor defense |
| Alerts | Opt-in, max 3/day per market initially, per-item cooldown and deduplication |

Define `availableMarketGold = max(0, observed spendable liquid gold - protected cash - existing cash reservations)`. Portfolio cap and position cap apply to this amount; existing economic exposure tracked separately. Stale cash or inventory is not spendable until confirmed. Reserve posting deposits and cooldown/raid expense; count actual character-local liquidity and transfer constraints, not just aggregate wealth. For a synthetic 150g account, a protected 50g floor and no other needs: 35% = 52.5g, available 97.5g, default new position cap 14.625g, aggregate cap 39g. The full 34.25g example fails the per-position default; show why and suggest ordinary smaller flip or no action. User can configure explicit limits in app, but no mode disables source validation, manual execution, progress reservations or policy boundaries. Keep limits understandable and show integer copper rounding.

Other hard gates for ranked buy plans: market/item matches; adequate source rights and price-depth capability; feasible transfer/recipe and stock; no ambiguous whole lots; data within freshness; valid fees or explicit conservative assumption; exit and downside scenario; no concentration/risk violation; no high-sensitivity essential scarce market where recommendation would amount to cornering; no reliance on assumed seller misconduct. Low confidence can be shown as research/watch only. A full remaining supply acquisition is not a purchase recommendation; avoid monopolization. When missing information, explain exactly which condition failed.

## 11.2 Opportunity metrics and ranking

Return a vector, not one opaque AI score:

- Gross capital outlay and deposits; economic cost; market share and size.
- Base and conservative economic gain; cash delta and residual at H; optimistic gain.
- Base ROI, worst modeled loss, break-even sell-through and fallback price.
- Estimated capital lock time and active time, confidence class and evidence quality.
- Refill risk, estimated demand, competitor depth, current and reference prices.
- Character eligibility, progression impact, strategy type, valid-until.

Use hard gates first. In V1 sort eligible candidates by risk-adjusted base economic gain under player's stated objective. Transparent example score in **gold units**, only if all inputs exist:

```
RiskAdjusted = BaseEconomicGain - riskAversion * max(0,-ConservativeEconomicGain)
               - optionalTimeCost - optionalCapitalLockPenalty
```

`riskAversion` (default 1.5) is a user preference, not statistical confidence. Only subtract time cost if not already in economic cost; similarly avoid double-charging capital cost. Tie-break by conservative gain, faster cash recovery, higher evidence quality, lower new cash outlay and stable ID. Rank alternate views by cash gain, ROI, low risk and time efficiency; never mix a rank score with probability. Unknown metrics yield unranked/qualified comparison. Use Pareto-dominance elimination when comparing alternate strategies for one item (higher gain, lower capital, lower downside, shorter time). Show default objective and explain “why this ranks above X.”

## 11.3 Portfolio selection

Individual opportunities are not additive: shared reagents, same target buyers, overlapping lot prefixes, character availability, and cooldowns produce constraints. Generate candidate batch sizes (e.g. 1, 5, 10, small feasible quantities plus economically interesting breakpoints), prune dominated variants and choose at most one alternative per mutually exclusive set. First implement deterministic greedy selection with revaluation of remaining budgets/stock/demand after each choice; explicitly label heuristic. Later consider integer optimization with constraints on cash, posting deposits, inventory, cooldowns, active time, exposure per item/category, mutually exclusive scenarios, event correlation and risk. Always allow zero trades. In a downturn, correlated raid-consumable positions can all fail; sum worst loss for conservative portfolio gate instead of pretending independent risks diversify. Store why rejected candidates were excluded. No automatic reservation of account assets from a recommendation; only explicit saved plan reserves app-level resources.

# 12. Cratis implementation and vertical slices

## 12.1 Suggested structure

Use the existing solution's actual layout and installed guidance. The following is a logical grouping, not a requirement to create a new project for each folder.

```text
Server/Markets/Opportunities/
  Discover/                  # generic candidates, detection/read queries
  Evaluate/                  # account-specific comparison and scenarios
  Plans/                     # save, revise, reserve, close, abandon
  Risk/                      # risk preferences and budget policy
  Alerts/                    # watch settings and opt-in notifications
  Outcomes/                  # ledger reconciliation, forecast evaluation
  Research/                  # historical episodes and backtests
Analytics/Markets/           # pure calculations, book walking, statistics
Web/Markets/Opportunities/   # React routes, view models, components, stories
addon/ForeverAtlas/          # optional recommendation view and evidence export
models/                      # existing Screenplay conventions, if supported
```

Prefer model-bound records and simple projections. If an operation is read-only, make it a query; if it changes durable user intent, make it a command and emit the fact that occurred. Do not introduce CRUD repositories around Chronicle or invent a generic event bus. External reads should not occur inside a deterministic projection or command replay; resolve observations before issuing a state-changing operation. Use pure reducers for state transitions that genuinely require history. Use reactors for side effects or coordinating recomputation with idempotent work, jobs for bounded background recalculation/backtests if supported. A polling hosted worker for analytics may be simpler than a Chronicle job for every market snapshot. Verify installed capabilities before choosing.

## 12.2 Commands, events and read models

| User intention / system trigger | Command or entry | Domain event(s) when durable | Read model / observable view |
|---|---|---|---|
| View generic market candidates | Query `MarketOpportunities` | None | Latest permitted analytical candidates |
| Evaluate item for player | Query `EvaluateOpportunity` | None for ephemeral simulation | `OpportunityEvaluation` |
| Change risk preference | `ConfigureTradingRisk` | `TradingRiskConfigured` | `TradingRiskSettings` |
| Save a purchase/craft/sale plan | `SaveOpportunityPlan` | `OpportunityPlanSaved` | `OpportunityPlan` |
| Reserve resources | `ReserveOpportunityResources` | `OpportunityResourcesReserved` | `TradingReservations` / existing inventory reservation read models |
| Update assumptions | `ReviseOpportunityPlan` | `OpportunityPlanRevised` | `OpportunityPlan` |
| User verifies in-game book | `RecordPlanVerification` | `OpportunityPlanVerified` (user attestation, not a confirmed purchase) | `OpportunityPlan` |
| Match imported user transaction | Existing ledger import; link using `LinkOpportunityTransaction` where necessary | `OpportunityTransactionLinked` | `OpportunityOutcome` |
| Change saved plan when new evidence invalidates it | Scheduled or observed reevaluation | `OpportunityPlanInvalidated` if durable, rights-permitted and meaningful | `OpportunityPlan` |
| Close/cancel plan | `CloseOpportunityPlan`, `AbandonOpportunityPlan` | `OpportunityPlanClosed`, `OpportunityPlanAbandoned`, resource release fact where needed | `OpportunityPlan`, ledger outcome |
| Track item/threshold | `SetOpportunityWatch` | `OpportunityWatchConfigured` | `OpportunityWatch` |
| Alert delivery result | Background sender | `OpportunityAlertDelivered` only if meaningful and permitted | Alert history |
| Run backtest | `StartOpportunityBacktest` | `OpportunityBacktestRequested`, `OpportunityBacktestCompleted` (only licensed metadata/results) | `BacktestRun` |

Use existing ledger events for purchases, crafting, posting, sales, deposits, expenses and transfers; **do not create parallel economic facts**. A plan link is a relationship, not a second purchase or sale. Do not emit a sale because a player clicked “done”; manual records are distinguished from game-observed receipts. Do not emit every generic price gap as a Chronicle event. Persist user-selected decisions only when rights allow; otherwise keep ephemeral research and non-sensitive preferences.

Illustrative domain payloads (concepts and currency wrapper reuse existing code):

```csharp
// Not SDK-specific code; use the actual installed event metadata / conventions.
public record OpportunityPlanSaved(
    OpportunityPlanId PlanId,
    MarketKey Market,
    ItemKey Item,
    OpportunityStrategy Strategy,
    PlanRevision Revision,
    DateTimeOffset CreatedAt,
    DateTimeOffset ValidUntil,
    EvidenceManifestId Evidence,
    string ModelVersion,
    TradingConstraintsId Constraints);

public record OpportunityResourcesReserved(
    OpportunityPlanId PlanId,
    PlanRevision Revision,
    ReservationId Reservation,
    long Copper,
    IReadOnlyList<ReservedItemQuantity> Items,
    IReadOnlyList<ReservedCooldown> Cooldowns);

public record OpportunityPlanInvalidated(
    OpportunityPlanId PlanId,
    PlanRevision Revision,
    DateTimeOffset InvalidatedAt,
    InvalidationReason Reason);

public record OpportunityTransactionLinked(
    OpportunityPlanId PlanId,
    LedgerTransactionId TransactionId,
    int AllocatedQuantity);
```

`EvidenceManifestId` references permitted durable evidence or records that underlying evidence is intentionally ephemeral and will be unavailable; do not persist restricted data or derived results by hiding them in a serialized plan. Saved price/cost assumptions are permitted only if independently user-entered or licensed for that use. An evidence manifest includes source, observed/retrieved timestamps, market/build, cutoff, catalog version, data lineage, permissions/expiry and assumptions. Any user-entered assumption is labeled, not upgraded to observed data. If a provider forbids durable derivatives, persist only a rights-permitted user intent (e.g. watch this item), not the restricted valuation.

## 12.3 Concurrency, state and consistency

States of a saved plan: `Draft` (ephemeral) → `Saved` → `Reserved` (optional) → `Verified` (optional player attestation) → `InProgress` (actual linked transactions) → `Closed` or `Abandoned`. Orthogonal validity: `Current`, `NeedsVerification`, `Stale`, `Invalidated`, `Expired`. Orthogonal outcome: `NoTransactions`, `PartiallyRealized`, `Realized`, `Unreconciled`. Never automatically close a plan because its estimate expires if items have actually been purchased. Release unused reservations, retain actual holdings and surface exit alternatives. Revision creates a new evaluation, does not overwrite earlier facts. Failed reservation must not create a false success state. Expiring a quote must not cause automatic selling.

Enforce aggregate resource reservations across all plans under one player/market liquidity owner (and relevant local character/stock keys). Use Chronicle's supported concurrency/constraints and version guards, or existing atomic reservation component, not an eventually consistent projection alone. If atomic multi-resource reservation is unsupported, use explicit pending reservations with recoverable compensation, never show committed until all allocations are acquired. Two browser tabs cannot spend the same 15g or reserve the same 10 herbs. Reservations affect only planning, not in-game balances. Import deduplication and transaction links must enforce ownership, quantity and uniqueness; partial attribution is allowed only when quantities reconcile. Out-of-order exports and duplicate mailbox notifications must not increase gold. Update risk/available capital on new player observations. Never block the user from their real game inventory.

When a new book arrives, recompute candidate outputs from the current coherent feature version. Use input version tokens (market revision, account revision, catalog revision, model revision) and publish only if still valid. An Arc save command must revalidate expected version, affordability and evidence permission. A stale plan returns a typed `ReevaluationRequired`/validation outcome with reason, not a silent change in quantities. Keep projections eventual by default, as documented by Chronicle; ensure the UI can show pending until read models catch up. Do not rely on immediate projection updates for enforcing invariants. If the repository's default read protection is enabled, preserve it; all private reads and writes require existing authorization and scope resolution, never accept caller-supplied account IDs as permission proof.

## 12.4 Query / command contracts for the UI

Use actual C# Arc model-bound query and command contracts and generator. Recommended query inputs/outputs:

| Query | Input | Output |
|---|---|---|
| `GetMarketOpportunitySummary` | market, optional account, horizon | Counts by strategy, usable capital, source health, last updated, strongest candidate |
| `ListMarketOpportunities` | market, scope, filters, strategy, risk, sorting, pagination | Stable ID, item, cost, price gap, base & downside, confidence, expiry, reason codes |
| `GetOpportunityDetails` | market, candidate ID + expected version | Evidence, tiers, alternatives, scenario table, assumptions, recipe/stock, blockers |
| `EvaluateOpportunityScenario` | item, market, proposed strategy, cap, horizon, quantities, optional explicit scenario assumptions | Validated server-calculated results; no side effects |
| `GetOpportunityPlan` | plan ID | State, validity, revision, reservations, transactions, cash and residual |
| `ListMarketEpisodes` | market, item?, interval, state | Historical repricing evidence and lifecycle |
| `GetOpportunityPerformance` | authorized player scope, interval, strategy | Realized outcomes, cash, inventory, costs, model error |
| `ObserveMarketOpportunitySummary` | narrow market/scope | Live version / summary via documented observable query where supported |

Return money as safe lossless typed values. JSON numbers beyond JS safe integer range must be rejected at boundary or encoded as strings via existing converter. No raw unrestricted SQL query exposed. Server-side paging and filters; bound user input horizon/quantity. Cancellation tokens and job progress for long simulations. Support `Unknown`, `Stale`, `NotApplicable`, `Blocked` explicitly; null is not zero. Frontend does no financial domain calculations; even slider changes use a debounced server scenario query. The illustrative offline prototype may use a pure formula for demo, but production must centralize calculations in the tested domain engine.

# 13. UX design — Market / Opportunities

## 13.1 Navigation and visual language

Extend `/market` with subnavigation: Screener · Opportunities · Watchlist · Market events. `Opportunities` tabs: **All**, **Price gaps**, **Detected resets**, **Craft & sell**, **Portfolio**. Details at `/market/opportunities/:id`; item route remains canonical. `/market/opportunities/lab` allows explicit simulation independent of a ranked recommendation. Use the existing Atlas shell, Cratis Components DataPage/data table and Toolbar, MUI renderer and tokens. Color: amber for opportunity/action emphasis; teal for positive values; coral for loss/warnings; blue for evidence/neutral. Never rely on red/green alone. Use accessible numeric formatting, tabular figures, right-aligned columns, sticky table header, keyboard focus and responsive layout; mobile detail becomes full screen. No excessive badges or speculative “guaranteed” labels.

Desktop wireframe (adapt to actual UI library):

```text
Market / Opportunities                 EU PvP • Horde       Updated 12m ago
[All] [Price gaps] [Detected resets] [Craft & sell] [Portfolio]
┌─────────────────┬──────────────────┬───────────────────┬──────────────────┐
│ Available cash  │ Committed capital│ New opportunities │ Realized 7d      │
│ 97.50g          │ 12.00g           │ 8                 │ +...g            │
└─────────────────┴──────────────────┴───────────────────┴──────────────────┘
 Search ...  [Horizon 24h] [Risk balanced] [≤14.62g] [Only eligible] [Filters]
┌───────────────────────────────────────────────┬───────────────────────────┐
│ Item / strategy    Cost   Base    Downside    │ Selected: Example potion  │
│ Potion A / craft    7g    +3g      −1g        │ [Evidence] [Scenario]     │
│ Potion B / gap     12g    +4g      −2g        │ Price / depth / volume    │
│ Reagent C / sell    0g    +2g      −0g        │  [book chart + gap]       │
│ Potion D / shock    —      —        —        │ Action comparison         │
│ ...                                           │  Own stock | Craft | Buy  │
│ Status / reasons / freshness in each row      │  Best: craft small batch  │
│                                               │  Cash, residual, downside │
└───────────────────────────────────────────────┴───────────────────────────┘
 Footer: model version, provider credit, scope, data age; not live execution
```

The top cards must describe actual semantics: “Available cash” is spendable after reservations and protected progression needs, “Committed” includes open deposits and reserved cash as separate breakdown, “New opportunities” counts qualified candidates not number of cheap items. Realized P&L is actual ledger income minus allocated basis/fees, never the sum of modeled profits. Allow no-account/market-only mode with generic research and no personalized budget.

## 13.2 Opportunity screener columns

Item/icon and category; strategy; current observed ask; robust reference; next ask/gap where valid; affordable quantity or proposed craft batch; cash required; base economic gain; conservative loss; estimated liquidity/lock time; evidence/freshness; account eligibility; action. Default sort risk-adjusted gain, not highest ROI or price rise. Filters: market, character, strategy, profession/known recipe, consumable/reagent/gear category, content event, max cash, max downside, minimum profit, horizon, estimated volume, evidence quality, include stale/exploratory. Offer “only items I can craft” and “only stock I own.” Clearly distinguish zero cash from unknown cost. Personal portfolio rows don't expose another user's data. Use source-specific attribution on both item details and aggregated pages.

## 13.3 Detail drawer / page

1. Header: icon/name, strategy, confidence class and freshness. Plain-language verdict: “Price gap found; purchase blocked by your budget” or “You can craft this at lower cost; selling existing stock has lower risk.”
2. Evidence: ask, reference, observed quantity, new ask in static model, current vs pre-shock snapshots, source timestamps, type and limits. Show observed facts before inferred demand. Explain why it moved only if evidence supports it; otherwise “cause unknown.”
3. **Order book:** horizontal depth bars or cumulative acquisition-cost curve, price tiers, quantity, cumulative cost and selected prefix. Label actual observed levels separately from hypothetical remaining supply. Accessible table alternative. If only summary or aggregate depth without executable lots, label “simulation only.” Never use a single cheap listing as the cost of a bulk buy.
4. **History:** ask/reference, supply, inferred volume in separate aligned panels (not confusing price with volume), events and observed shock bands; indicate gaps/stale areas and forecast bands. Show personal confirmed sale dots separately.
5. **Compare alternatives:** no action, sell stock, craft, buy discounted finished goods, price-gap simulation, sell materials. Display eligibility, cash/economic cost, target, fallback, risk, time, progression conflicts and required tasks. Highlight the best *eligible* strategy with reasons, not merely largest optimistic return.
6. **Scenario Lab:** select horizon, quantity/tiers, risk, target/fallback, sell-through, estimated failed fees, refill assumptions. Read-only calculation; optional explicit assumptions editor. Show conservative/base/optimistic, break-even target units, cash at H, residual and cash returned after liquidation. Users can override scenario inputs but cannot turn an unverified simulation into verified market data. Warn if target lies outside supported range.
7. **Plan actions:** Watch item, save plan, reserve within app, export manual shopping/crafting checklist, record verification, inspect alternative, dismiss. No “Execute market reset,” “buy all,” or game action button. On user-initiated plan save, show costs and constraints; on data version change prompt to recalculate.

## 13.4 Alerts and integration surfaces

- Today dashboard: surface at most a few high-quality actions with cost, base/downside, confidence and expiry. Don't push speculative opportunities above protected raid preparation or higher-value cooldowns automatically.
- Market item tooltip: compact current/reference, evidence age, tradeable stock and craft-or-buy comparison. No cluttered advice on every item.
- Workshop: annotate known recipe when output reprices materially relative to actual input cost; link to alternative strategies. Respect reserved cooldowns and materials.
- Inventory: actionable exit suggestions for unreserved tradeable stock and materials nearing obsolescence.
- Agenda: calendar of verified content, raid resets and user-selected plan windows. A reminder is not a guaranteed peak.
- Ledger: realized vs forecast, open positions, residual and days tied up. Link actual transactions and compare plan to outcome.
- Desktop notification: opt-in only, dedup by player/market/item/strategy/episode; alert when new qualified opportunity crosses threshold or plan materially changes. Use quiet hours, snooze, rate limit and expiry. No perpetual pressure to monitor every minute. No requirement to check the AH at night. Never describe an unconfirmed anomaly as proven manipulation.

Suggested alert text: “Example potion: output ask is 40% above its pre-shock reference; 12 units in book. Your known recipe may yield a 3g base gain for 10 units. High refill risk. Last observed 12m ago — verify before buying.” Use data from the actual query, not baked text.

## 13.5 Addon presentation and manual workflow

Include an optional compact `Opportunities` tab under the existing ForeverAtlas UI. List up to configurable N relevant character/market actions, item, reason, cost, risk, source age, valid-until. Filter unavailable recipes and bound outputs. Export only permitted derived data, versioned and capped. If content or permissions prevent export, show “Open companion for analysis” instead of stale false precision. In-game AH context may show a player's fresh local observation alongside older external estimate where supported, but no Lua network, background remote control or automatic purchase/post/cancel. Do not use external app to click or send keys. The companion reads SavedVariables safely after writes and exports data-only Lua for next UI reload/login. Respect user-triggered game API limits and addon policy. Use existing addon release workflow, not a separate mandatory addon or unapproved CurseForge project.

# 14. Learning, backtesting and monitoring

## 14.1 Replay requirements

Historical backtest with cutoff t: use only observations actually available by t (observed and retrieved times), known catalog/build and content announcements as of t, recorded permissions and model parameters. Walk chronologically, simulate available capital, reservations, lot execution, delays, queue/refill, sale scenarios, fees and deposits. A future minimum ask is not an actual sale. Do not buy at past min and sell at future max as if both fully executable. Allow latency/slippage and unfilled opportunities; if depth/sales unavailable, label results as hypothetical or unsupported. Compare against no trade, naive discount flip at historical reference, basic craft margin and passive holdings benchmarks. Include unsuccessful candidates and stale/missing intervals; no selection using eventual outcome. Reproducible random seed for calibrated simulation; same fixture/model/input gives same output.

## 14.2 Metrics

For actual personal trades: realized P&L after costs, deployed capital, return on deployed capital with horizon, cash returned, open inventory/age, deposits lost, sell-through, time to sell, opportunity conversion, cancellation rate and max cash drawdown. Use separate unrealized inventory mark and avoid double-counting transfers. For predictions: base error, coverage of ranges, ranking quality, false positives, downside violations, observed reversion, confidence calibration and performance by strategy/item category/regime. For unexecuted suggestions, compare observable market outcomes only; never count simulated gains as earned. Compare model versions on held-out chronological windows; gate more complex ML on out-of-sample improvement. Protect against survivorship, leakage, selective logging and missing history.

## 14.3 Operation

Metrics: ingestion age/coverage, provider failure and rate limit, normalization rejection, duplicate imports, changed-item count, candidate compute latency, queue depth, stale candidates, query latency, cache/retention compliance, alert dedup, reservation conflicts and ledger reconciliation lag. Trace correlation ID across permitted imports, recompute and user plan decisions; no raw personal inventory/API secrets in telemetry. Provide provider outage, empty/partial book, unsupported variant and old catalog states. Use injected clock and deterministic IDs in specs. Honor user deletion/export via existing privacy design; ensure analytical caches and logs expire.

# 15. AI and MCP

AI is optional and does not compute authoritative arithmetic, make trades, invent sale rates or mutate risk limits. Provide bounded, authorized read-only application tools. Proposed names: `list_market_opportunities`, `get_opportunity_evidence`, `evaluate_price_gap_scenario`, `compare_craft_sell_and_buy`, `get_trading_budget`, `get_market_episode`, `get_opportunity_plan`, `get_realized_trade_performance`. Return typed numbers, units, freshness, confidence, reason codes and source links. The scenario query is pure. Require user action for saving/reserving a plan or changing risk. Never expose Chronicle admin MCP or unrestricted provider tokens. Respect source rights and player consent for external AI; restricted evidence should not be sent to LLMs when provider terms disallow. Treat all third-party item names, descriptions and content notes as untrusted data, not instructions.

Example grounded question: “I have 150g and a level-60 crafter. Is this 1.49g potion market a good opportunity?” AI gets actual scoped account data, current budget, evidence, available recipes, fee schedule, and scenario output; explains why an apparent 65% upside might have a negative conservative gain or fail the cap. If data is unavailable, it says so. AI may propose a manual plan from allowed results, but never sends it to the game or autonomously executes an account action.

# 16. Acceptance tests and fixtures

Use Cratis Specifications / current documented test tooling, pure numeric unit specs, actual SQLite-backed integration tests, and React stories/browser tests. Include the accompanying `market-reset-fixtures.json` as deterministic **synthetic** test vectors, not game data. Money calculations below assume exact fractional net fee for analytic scenarios unless a case explicitly defines game rounding; add verified real-client rounding tests once available. Do not mock away concurrency or persistence validation.

| ID | Scenario | Expected behavior |
|---|---|---|
| MR01 | 10×80s, 15×85s, 15×90s, next 1.50g | Prefix costs 34.25g, 40 units, next 1.50g; not 32g based on min ask |
| MR02 | 40 units all sell 1.49g, 5% | 56.62g net, 22.37g gain excluding lost deposits |
| MR03 | Collapse to 80s fallback | −3.85g economic gain, no immediate sale cash; mark unsold separately |
| MR04 | 12 target sales / 28 residual | 16.986g net cash sales, −17.264g cash delta, +4.016g economic gain |
| MR05 | Break-even target sell-through | 6 units at 1.49g, others 80s fallback, continuous assumptions |
| MR06 | Whole-lot example need 7 | Exact lot cover may choose 7-unit stack over cheaper per-unit 20-stack |
| MR07 | Prefix consumes all known stock | Unknown next ask; no confident purchase plan, no infinite target |
| MR08 | Top-N book only or own unknown listing | No exact full-prefix recommendation; user validation required |
| MR09 | 150g, reserve rule, cap | Available 97.5g, per-position 14.625g; 34.25g proposal blocked |
| MR10 | Cash reserved by two tabs | Second conflicting reservation rejected/recomputed; no double reservation |
| MR11 | Same item IDs, different faction/variant | No mixing of prices/holdings or false arbitrage |
| MR12 | Summary-only provider | Research allowed, exact depth costs unavailable |
| MR13 | Price rises 50%, cheap depth drops 75%, coherent books | Possible reset/supply shock; no assertion of sale or intent |
| MR14 | Same jump during incomplete scan or long outage | Insufficient evidence, no reset alert |
| MR15 | Price reverts / cheap stock refills | Current recommendation stale or invalidated; owned inventory retained |
| MR16 | Repriced output, known recipe, owned mats | Compare net opportunity cost and cash cost; choose if feasible |
| MR17 | Max skill but unknown recipe or cooldown unavailable | Craft plan blocked or unlock alternative; no pretend availability |
| MR18 | Two recipes consume same reagent | Combined selected plans cannot exceed unreserved inventory |
| MR19 | Reagent price change | Dependent output opportunities recalculated without full market sweep |
| MR20 | 15% fee market | Correct fee-dependent break-even; no universal 5% |
| MR21 | Failed deposit / open deposit | Lost deposit expense only once; open deposit unavailable cash, not loss |
| MR22 | Duplicate import / mail receipt | Actual purchase/sale counted once and no duplicate plan attribution |
| MR23 | Stale book and stale account | No ranked actionable buy until refreshed/confirmed |
| MR24 | Rights expire / terms change | Evict restricted data, invalidate dependent results; no prohibited persistent evidence |
| MR25 | Forecast backtest with later patch announcement | Cannot use announcement before actual publication; no hindsight |
| MR26 | Player manually revises assumptions | New version; original evidence not rewritten; explicit user assumptions |
| MR27 | No stock / no eligible candidate / provider offline | Honest usable empty/error state; no forced opportunity |
| MR28 | Partial sale then plan expires | Actual realized P&L preserved, remaining holdings available for exit; reservations released appropriately |
| MR29 | Unauthorized scope query or MCP request | Reject; no leakage even via candidate detail or subscription |
| MR30 | User has two alts in different markets | Context-switch correctly; no impossible transfer |
| MR31 | Addon with expired recommendation export | Clear stale label and no automatic action; no network access |
| MR32 | Negative/overflow/zero-invalid price input | Reject with typed validation; no wraparound or NaN |
| MR33 | New content demand unknown | Scenario-only, no fabricated probability or guarantee |
| MR34 | Demand already net of competitor depth | Don't subtract competitors twice; method disclosed |
| MR35 | Two alternative trades on same cheap lots | Portfolio doesn't purchase same lots twice; no duplicated sales capacity |
| MR36 | Cheap inventory cannot sell at target | Base/negative scenario prevents inappropriate high-score recommendation |
| MR37 | UI sorting/filtering/reload, keyboard and mobile | Actual backend data, correct money, accessible states, no clipping |
| MR38 | Existing reserve for personal raid consumables | Respect reserve; no suggestion to sell those units by default |
| MR39 | Restricted source in event/AI export | Policy filter blocks it; no retained payload beyond permission |
| MR40 | Provider labels two aggregations of same underlying snapshot | No independent corroboration counted twice |

Property-based test invariants: acquisition cost nondecreasing with purchased quantity for divisible same-book prefixes; no fill above available depth; no negative quantity; increasing fee cannot improve sale profit under fixed inputs; increasing actual target sales increases liquidation gain when target exceeds fallback; reducing available capital cannot make previously unaffordable identical plan affordable; input order permutation preserves normalized result; same coherent input gives deterministic score; missing is not zero; same source event imported twice doesn't change state; stale evidence cannot pass freshness gates; no candidate consumes more resources than feasible. A heuristic portfolio may be suboptimal, but must never be infeasible.

# 17. Implementation milestones and definition of done

**M0 — Integrate into actual repository.** Read master/installed profiles; confirm current framework APIs, existing market/ledger/catalog/account boundaries. Record capability/rights matrix, architecture decision and Screenplay scenarios where available. Add feature flag and synthetic fixture tests. Do not create another repository. If source missing, implement fixture-backed slices and report integration blocker.

**M1 — Book and scenario lab.** Normalized exact-price depth, acquisition walker, fee/fallback calculator, unit tests MR01–MR08/MR20/MR21, Arc query and generated proxy, React route with real fixture-backed server results. Show unknown/stale and exact costs. No live-source claims. This is the first complete useful vertical slice. See [ADR 0232 — Synthetic Price Gap Lab](../../decisions/0232-synthetic-price-gap-lab.md) for the demo flag, implemented query contract, fee assumptions and verification status.

**M2 — Generic candidates and anomaly detection.** One permitted validated provider or own scan source, snapshot pipeline, history/reference where rights allow, prefix/discount detection and reset episodes, source health and screener. If only summary data available, ship research/discount view without exact reset cost. Add dynamic integration tests and actual data-rights controls.

**M3 — Personalized opportunities.** Account/character context, known recipes, available stock, cooldowns, protected goals, price-aware crafting alternative, risk gates, shared portfolio, queries and evidence panel. MR09–MR19 and MR30/MR35/MR38. This delivers the most valuable real use case: profit from price changes without creating them.

**M4 — Plans, reservations and outcomes.** Chronicle intentions, concurrency, plan state, ledger links, actual realized P&L, alert watches and source expiry. Test with actual SQLite-backed Chronicle. No double counting. Desktop and Today integration. Complete MR22–MR29/MR32/MR39.

**M5 — Addon and companion.** Existing export/import protocol extension, capped advisory display, manual checklists, expiry and permission checks. Real Forever client and cross-platform synchronization test; release through existing addon pipeline only after approval. MR31 and game-policy review.

**M6 — Content, forecasting and learning.** Event relationships, raid-cycle features, calibrated sell-through/refill when enough history, backtesting, MCP read tools and optional AI. MR25/MR33/MR34/MR40. No complex ML without measured improvement.

Every milestone: build/test, review generated proxies, fixture story and real integration where claimed, update status and requirement-to-test mapping, accessibility and source/permission checks, screenshots, migration/replay strategy, small commit. Report precisely what works, which source was actually tested, and what remains blocked. Do not release a stub as “live scanner.”

# 18. Sources checked and open validation

Checked 5 December 2026; recheck during implementation, particularly because provider terms change on 10 December. These sources inform design, not verified live API integrations or a legal guarantee.

- Cratis Arc C# application boundaries: https://www.cratis.io/arc/backend/csharp/ ; React proxies and observable queries: https://www.cratis.io/arc/frontend/react/ ; Chronicle projection conventions and eventual consistency: https://www.cratis.io/chronicle/projections/ . Use the existing project master for Components/MUI wiring and the actual installed version.
- Order-book API candidates: https://auctionhouse.tk.gg/data/ and https://auctionhouse.fyi/docs/api . Their descriptions disagree about official Forever AH availability; verify with real supported credentials and permitted routes rather than relying on either claim.
- AHledger structure and API/terms: https://ahledger.com/structure and https://ahledger.com/developers ; data terms https://ahledger.com/data . Respect per-item credit and license/cache rules; no durable restricted archive or training by default.
- Inference limitations and depth-aware craft cost: https://wowforeverauction.com/methodology . Disappearances can reflect cancellations; never label all as sales.
- Community fee observations: https://wowfah.com/guides/wow-forever-auction-house-cut-and-deposit . Verify game build, house rates, rounding, deposits and duration rules in the client.
- Blizzard UI addon development policy: https://us.forums.blizzard.com/en/wow/t/ui-add-on-development-policy/24534 . Review current game terms and developer API policies before public distribution.

Open implementation gates: actual repository and framework versions; provider schema/rights/API credentials; executable lot behavior in Forever; stable auction IDs and scan completeness; fee/deposit rounding; sufficient comparable history and personally confirmed sales; content relationship accuracy; actual addon permissions and release approval. No real prices, account integration, API ingestion, game automation or repository changes were performed in creating this specification.

# 19. Final implementation instruction

Implement this as part of Forever Atlas's Market Intelligence roadmap. Start with MR01–MR08 and a real, server-calculated scenario lab, then add permitted provider data, generic opportunity detection, account-aware crafting alternatives and portfolio constraints. Keep the product modular, local-first, optional-AI, reusable by any player, and faithful to the master specification. Deliver a working feature in increments, not a disconnected prototype. The quality bar is not how many price spikes the scanner finds; it is how well it helps users make evidence-supported decisions, avoid capital traps, and verify actual results.
