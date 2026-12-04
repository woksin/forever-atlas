# M8 - Content intelligence and forecasting

Design for MASTER_SPEC §11.15 (content intelligence / knowledge base) and §12.5 (economic forecasting and scenario research). Status: design only.

The aim is calibrated decision support. No promise of accurate price targets. Every forecast is compared with a naive baseline and every failed model is kept.

## Scope

1. Content timeline: announcements, hotfixes, releases and reschedules as structured, human-verified facts with effective, publication and observed dates.
2. Content impact graph: which items, recipes, farms, gear and plans a content fact affects.
3. Knowledge corrections with evidence, approval and audit; global search.
4. Forecasts: explainable baselines per market, item and horizon, with stored model metadata; walk-forward backtests; strategy simulation; scenario research; fixed-basket inflation index.

Out of scope: ML models on short, regime-changing history; causal claims; money-supply estimates; training on user data beyond their own instance; community contributions (P3, M10); AI extraction (M9 may propose facts; M8 builds the review flow it will use).

## User journeys

| Journey | Outcome |
| --- | --- |
| See what changed | Timeline of confirmed hotfixes and releases per ruleset and region, each with source link, publication date, effective date, status (`Tentative`, `Confirmed`, `Rescheduled`, `Cancelled`). |
| Review an extracted fact | Reviewer sees source link, extracted assertion, affected ids, confidence. Approve, edit or reject; the audit trail shows who and when. |
| Understand impact | Open an announcement, see affected recipes, farms, gear goals and plans; plans flagged `NeedsRecalculation` (the old plan stays). |
| Item forecast | On an item page, choose horizon (6h, 24h, 7d, 30d). See baseline and model ranges, cutoff time, data window, confidence and the baseline comparison. If history is insufficient the page says so and shows no forecast. |
| Backtest a strategy | Pick a strategy and period. Job runs, can be cancelled, returns metrics against baseline, including failed cases. |
| Simulate an investment | Enter budget and choices; get scenario outcomes and downside using stored distributions, labeled as scenario. |
| Inflation view | Fixed basket index per market, with base period, weights, missing-data policy shown. |

## Event model

Market observations and forecast series are analytical data in `market.db` and a forecast store, not events (§6.2; retention depends on provider rights). Events record decisions, verified facts, and job/model lifecycle with references.

### Events

| Event | Event source | Store | Payload |
| --- | --- | --- | --- |
| `ContentAnnouncementObserved` | `AnnouncementId` | app-global | source id, URL, published-at, observed-at, region/ruleset scope, headline key (short, not the article), content hash |
| `ContentFactProposed` | `FactId` | app-global | `AnnouncementId`, assertion kind enum, subject ids (item, recipe, content key), structured value, proposer (`Rule`, `Human`, later `AI`), confidence class |
| `ContentFactVerified` | `FactId` | app-global | verifier, `VerifiedAt`, effective instant (UTC), status enum |
| `ContentFactRejected` | `FactId` | app-global | reason enum |
| `ContentReleaseRescheduled` | `ReleaseId` | app-global | old and new UTC instants, regional rule, `FactId` reference |
| `ContentReleaseCancelled` | `ReleaseId` | app-global | `FactId` |
| `KnowledgeCorrectionProposed` | `CorrectionId` | workspace | target catalog row, proposed value, evidence refs (links, personal observations) |
| `KnowledgeCorrectionAccepted` / `KnowledgeCorrectionRejected` | `CorrectionId` | app-global or workspace by scope | reviewer, reason |
| `CatalogVersionActivated` | `CatalogVersionId` | app-global | game build, source set, `ActivatedAt` (shared with M7) |
| `ForecastModelRegistered` | `ModelId` | app-global | name, version, feature set key, parameters hash, `RegisteredAt` |
| `BacktestRequested` | `BacktestId` | workspace | model/strategy, market, item set key, period, cutoffs |
| `BacktestCompleted` | `BacktestId` | workspace | metrics summary (MAE, relative error, quantile coverage, ranking precision, net return, turnover, drawdown), baseline metrics, counts; reference to the result store |
| `BacktestFailed` / `BacktestCancelled` | `BacktestId` | workspace | reason enum |
| `ScenarioSaved` | `ScenarioId` | workspace | name, assumption set, referenced fact ids, `SavedAt` |
| `InvestmentSimulationSaved` | `SimulationId` | workspace | budget, choices, scenario id, result hash |
| `PriceBasketDefined` | `BasketId` | app-global | items with weights, base period, missing-data policy, version |

Generated forecasts are not events (high volume, possibly restricted). Each forecast row in the forecast store holds: market, item, horizon, cutoff timestamp, model id and version, data window, features used, quantiles, missing fields, confidence, scenario assumptions and a pointer to the content version in force. Rows are append-only and subject to the source's retention deadline.

### Commands

`IngestContentAnnouncement` (manual URL or permitted feed job), `ProposeContentFact`, `VerifyContentFact`, `RejectContentFact`, `RescheduleContentRelease`, `CancelContentRelease`, `ProposeKnowledgeCorrection`, `ReviewKnowledgeCorrection`, `ActivateCatalogVersion`, `RegisterForecastModel` (code-defined, startup registration), `RequestBacktest`, `CancelBacktest`, `SaveScenario`, `SaveInvestmentSimulation`, `DefinePriceBasket`.

Jobs: `ContentFeedPollJob` (bounded, respects source rate limits), `ForecastRefreshJob` (watchlist items only), `BacktestJob` (cancellable, bounded by item count and period), `ForecastEvaluationJob` (compares past forecasts with realized prices as they arrive).

### Read models

| Read model | Source |
| --- | --- |
| `ContentTimeline` | projection of fact, release events; per region/ruleset; live |
| `ContentImpact` | projection joining verified facts with catalog ids; query for impacted plans |
| `KnowledgeCorrections` | review queue and audit |
| `ForecastView` | query on forecast store plus latest realized price; shows interval, baseline, calibration of that model |
| `ModelScorecard` | query over `BacktestCompleted` and evaluation job output: error and coverage by model, horizon, market, including failed models |
| `InflationIndex` | query over basket definition and observed prices; series per market |
| `Scenarios` | live list per workspace |
| `GlobalSearch` | search index over items, quests, spells, NPCs, content, characters, farms, notes; rebuilt from read models |

Reactors: `ContentImpactReactor` listens to `ContentFactVerified`, `ContentReleaseRescheduled` and `CatalogVersionActivated` and marks affected forecasts and plans for recalculation (writes impact rows; does not append events that it also consumes). Agenda recomputes from UTC instants and the regional rule (A15).

## Forecast design

Baselines first, same for every market:

- Last observation; rolling median; robust log return (median of log returns); exponentially weighted average; hour-of-week seasonality only after enough history (documented minimum, for example four full weeks of the market in question); trend and volatility; depth and flow signals as features; event adjustments as explicit scenarios.
- Each forecast outputs quantiles (q10, q50, q90) per horizon: 6h, 24h, 7d, 30d.
- The naive forecast (last observation) is always computed. The UI shows the model forecast only next to it, and reports whether the model has beaten naive on that horizon in the scorecard. If it has not, the model forecast is shown as "no better than naive" or hidden by default.
- Confidence lowers after patches, provider schema changes, suspicious data, or when content impact marks the item.
- Cold start for new content uses analogs, labeled as scenario, never as forecast.
- Holiday and reset seasonality use regional time and observed data, not assumed weekdays.

Backtest rules:

- Chronological walk-forward. The feature set for cutoff `t` uses only observations with observed-at <= `t` and content facts verified at or before `t`.
- Metrics: MAE, relative and log error where defined, quantile coverage and calibration, ranking precision, realized strategy net return after fees, turnover, drawdown; baseline reported alongside.
- All models and runs are retained, including failures. No cherry-picked windows; the period is part of the request and the result.
- A leak check spec feeds a series whose future jump is known and asserts the forecast at cutoff does not reflect it (A18).

Inflation: a fixed basket of liquid comparable goods, explicit weights, robust price relatives, base period, per-market, versioned basket. Missing items are handled by a documented policy (chain with last available relative, flagged). Turnover is never presented as money supply. Supply and demand proxies are shown separately; no causal claim.

Simulation: uses stored distributions (not point forecasts) and the user's budget and fees; outputs scenario table and downside; labeled "scenario, not prediction".

## Screens and routes

| Route | Surface |
| --- | --- |
| `/content` | Timeline, filters by region/ruleset/status, search |
| `/content/:factId` | Evidence, extraction review, affected ids, impact graph |
| `/content/review` | Review queue for proposed facts and corrections |
| `/market/items/:key` (extended) | Forecast panel with baseline, interval, cutoff, calibration badge |
| `/market/forecasts` | Model scorecard and backtest runs |
| `/market/backtests/:id` | Backtest detail with failures |
| `/market/index` | Inflation index per market, basket definition |
| `/market/simulate` | Investment simulation and scenarios |
| Global search in the top strip | Cross-feature results with deep links |

## Data sources, provenance and rights

- Announcement sources: Blizzard news, official forums, verified patch notes. Store link, timestamp, content hash, short headline key and extracted structured assertions. Never store the full article body. Rights review before enabling feed polling; unknown terms mean manual link entry only.
- Market history comes from M2 providers within each source's retention policy. Backtests that need history beyond retention run only on what is retained; the result shows the actual window.
- Forecast and backtest outputs derived from restricted data inherit its retention. Aggregates that cannot reconstruct raw data may be kept if the policy permits; record the decision in the source policy matrix.
- AI extraction (M9) proposes `ContentFactProposed` with citations; it cannot verify.
- Do not train on real user data beyond the local instance without consent.

## Acceptance criteria (mapped to §18.1)

| ID | M8 behaviour |
| --- | --- |
| A08 | Null flows from the provider stay null in features; they are never zero. |
| A09 | Stale or missing data lowers confidence or suppresses the forecast; no unqualified price. |
| A15 | Release rescheduled or DST change: agenda recomputed from UTC; affected plans and forecasts flagged; old forecast metadata auditable. |
| A18 | Walk-forward forecast at a historical cutoff uses no future data; metrics compared with baseline. |
| A29 | Provider TTL expires: forecast rows and backtest inputs evicted per policy; scorecard shows reduced window. |

Proposed additions:

| ID | Given/When | Then |
| --- | --- | --- |
| A45 | Announcement proposes a release date | Fact is `Tentative` until verified; timeline shows status and source link; unverified facts do not drive plans |
| A46 | Reschedule fact accepted | Prior forecast rows keep their original content-version pointer; new forecasts use the new one |
| A47 | Model loses to naive on a horizon | Scorecard records it; the UI does not present the model as an improvement |
| A48 | Fewer observations than the model's minimum | No forecast returned; reason shown |
| A49 | Backtest cancelled mid-run | Job stops; partial results are not reported as complete |
| A50 | Content fact verified | Impacted plans show `NeedsRecalculation`; old plans unchanged |

## Risks

| Risk | Mitigation |
| --- | --- |
| Short and regime-changing history | Baselines only; minimum-history rules; confidence drops after patches. |
| Rights over history retention | Policy-driven TTL; scorecards state the window; no event payloads with restricted prices. |
| Review queue becomes a bottleneck | Keep manual scope narrow (releases, hotfixes that affect recipes, drops, skills); auto-verify nothing. |
| Backtest load | Bounded item sets, cancellable job, run in the background with job status. |
| Misreading scenarios as predictions | Label every scenario, show downside first, keep it out of the Today ranking unless the user opts in. |
| Index construction bias | Publish the basket, weights, base period and policy; version baskets. |

## Ordered slice backlog

1. `Catalog/Versions/ActivateCatalogVersion`: if not built in M7, build here.
2. `Content/Timeline/IngestAnnouncement`: manual link entry first, then permitted feed job; `ContentTimeline`.
3. `Content/Facts/ReviewContentFact`: propose, verify, reject, audit; review queue screen (A45).
4. `Content/Releases/RescheduleRelease`: UTC and regional rule, agenda integration (A15, A46).
5. `Content/Impact/ContentImpactGraph`: impact projection, `NeedsRecalculation` flag on plans (A50).
6. `Content/Corrections/KnowledgeCorrections`: propose, review, audit.
7. `Content/Search/GlobalSearch`: index and top-strip search.
8. `Forecasting/Baselines/BaselineForecasts`: naive, rolling median, robust log return, EWMA; forecast store and `ForecastView` (A48).
9. `Forecasting/Backtests/RunBacktest`: walk-forward engine with leak-check spec, job, scorecard (A18, A47, A49).
10. `Forecasting/Seasonality/HourOfWeek`: gated on history length.
11. `Forecasting/Evaluation/ForecastEvaluation`: compare past forecasts with realized prices; calibration badges.
12. `Forecasting/Index/PriceBaskets`: basket definition and index screen.
13. `Forecasting/Simulation/SimulateInvestment`: scenarios, downside, save.
14. `Advisor/Planning/ContentAwareCandidates`: let M5 flag candidates affected by upcoming content; forecasts stay out of ranking by default.
