# M5 - Today advisor

Design for MASTER_SPEC §11.2 (Command Center / Today), §12.6 (recommendation and planning engine) and §13.4 (export to addon). This is the broader design, with [the recorded farm-session evidence follow-up](#recorded-farm-session-evidence) noted separately below. Module and type names for M2-M4 are proposals; reconcile them with what those tracks actually merged before building (see [Data dependencies](#data-dependencies)).

Event conventions follow [the M0-M1 event model](../../architecture/event-model.md) and ADRs [0003](../../decisions/0003-import-idempotency-and-section-merge.md) and [0004](../../decisions/0004-live-queries-via-chronicle-readmodels.md): past-tense facts, one event per decision, staleness computed at read time, live queries through `IReadModels.Observe<T>`, flat snapshot queries through the read-only EF context.

## Scope

Turn the workspace's observed state, market data and goals into a ranked list of activities and one deterministic session plan for a time budget (default 30/60/120 minutes). Every item has an evidence drawer. The plan can be exported as a data-only file for the addon.

In scope:

- Planning preferences: objective preset, time budget, liquid budget and reserve, exclusions, pins.
- `ActivityCandidate` contract implemented by M3/M4 modules, plus a candidate source for gaps in data ("log into alt B and open bank").
- Ranking, Pareto marking, session scheduling, replan, feedback and calibration data.
- Today hero, action list, evidence drawer, agenda strip, source health strip.
- Addon recommendation export (`Generated/Recommendations.lua`) and last-advice acknowledgement.

Out of scope: AI text (M9), forecasts as inputs (M8; M5 uses last observation and robust current price only), gear/quest/raid candidates (M7 registers new candidate sources later without engine changes), combat advice, automated actions, any one-click in-game action.

## Goals and constraints

1. Answer "what is worth doing now?" in under five seconds of reading (§11.2). Hero shows the next action, expected outcome as a range, minutes, constraints, risk and one-line reason.
2. Deterministic: same inputs (state snapshot, market snapshot, preferences, clock) give the same plan, byte for byte. The clock and the tie-break are injected. This makes replay and Given/When/Then specs possible.
3. Unknown is a state. Unknown eligibility becomes a "verify first" step, never a valid activity. Unknown price or probability gives a null expected return and an explanation, not zero (A04, A08, A12).
4. No double counting of value across components (crafted item vs its sale, raw material vs crafted item, personal gear vs auction).
5. No fabricated conversion of subjective goals to gold. Objectives mix normalized components with visible, editable weights.
6. Stale or blocked plans are marked, not rewritten. Replan creates a new plan that references the old one (§8.2, §12.6).
7. Works with no AI key, no OAuth, offline (cached values labeled, A09).
8. No derived-fact feedback loops: recommendation events are never the input of the reactor that creates them.
9. No forbidden retained price fields in events. Events carry copper totals the user is entitled to see for their own plan, plus references to evidence. Provider-restricted raw prices stay in the analytical store and are resolved only while retention allows (§9.4, §12.6 note).

## User journeys

| Journey | Outcome |
| --- | --- |
| First plan from demo workspace | Choose "balanced", 60 minutes. Plan shows 3-5 steps, ranges, a stale-market warning if the demo market is old. Demo labeled. |
| Real workspace with one observed market | Plan uses own inventory, professions and market. Missing sections produce verify steps at the top, not guessed values. |
| Insufficient gold (A17) | User sets reserve of 500g with 300g liquid. Plan excludes purchases that breach the reserve and offers feasible alternatives (sell/vendor first, cheaper batch). |
| Pin and exclude | User pins "collect cooldown on alt A" and excludes farm route X. Pinned item is always step 1-N in the plan; excluded never appears, even as alternative. |
| Stale data | Market refreshes while plan is open. Plan banner "inputs changed" with Replan button; old plan stays readable with its evidence. |
| Mark complete and calibrate | User marks done, optionally enters outcome. When an observed outcome arrives (ledger sale, farm session), the recommendation links to it and the calibration view compares expected vs realized. |
| Addon handoff | After planning, "Send to addon" prepares an export. Connector writes the file. Next `/reload` shows advice with timestamp; addon displays "Last export / import / advice". |

## Activity ranking algorithm

Implemented as pure C# in `Advisor/Planning`. It has no I/O, no clock, no random source. All inputs arrive in a `PlanningContext`.

### Inputs (`PlanningContext`)

- Scope: `WorkspaceId`, optional `CharacterId` set, `MarketId`.
- `AvailableMinutes` T, `LiquidBudgetCopper` B (observed liquid, nullable), `ReserveCopper`.
- `Objective` preset: `LiquidGold`, `RaidReadiness`, `Balanced`, `Leveling`, `Professions`, `LongTermInvestment`, `Collection`, `Custom`. Each maps to a weight vector; `Custom` uses stored weights.
- Pins, exclusions, snoozes with `until`.
- State snapshot: version stamp of each read model used (character sections with observed-at and completeness, market snapshot id and time, catalog version, agenda timers).
- `Now` (UTC) and the regional reset rules (from Agenda).
- Source freshness per input class, from `SourceHealth`.

### Step 1: generate candidates

Each module exposes `IActivityCandidateSource` returning `ActivityCandidate`:

```
ActivityKey            stable string: "<module>:<kind>:<ids>", e.g. "workshop:craft:{recipe}:{character}"
Title, ReasonCodes[]   reason codes are enumerations; text is rendered from them
Prerequisite           expression tree (character, level, skill, item, lockout, reputation, unlock)
Requirements           character set that can perform it; location; group size
Cost                   distribution: copper q25/q50/q75 or null; reserved copper
Reward                 distribution per component (see step 3), or null with reason
Time                   setup, travel, execution, waiting minutes; fixed or distribution
Effects                typed progression effects: skill points, xp, reputation, goal progress keys
Window                 earliest start, deadline (cooldown expiry, reset, listing expiry)
Dependencies           ActivityKeys that must precede it (transfer before craft)
ClaimKeys[]            outcome keys this activity claims value for (step 4)
Risk                   0..1 class plus text reason code (PvP, death, competition)
Evidence               EvidenceRef[] (source, observed-at, build, model version, confidence class)
```

Sources for M5, from the modules that exist by then:

| Candidate source | Examples |
| --- | --- |
| Workshop | craft for profit, craft for skill, vendor/AH/disenchant disposition of held items (`compare_item_dispositions` logic) |
| Professions | collect ready cooldown, learn available recipe |
| Farming | route from ranked farms with accessible prerequisites |
| Agenda | lockout expiring, repeatable quest reset, auction expiring |
| Ledger | collect pending mail/proceeds, reconcile unmatched sale |
| Inventory | log in to alt to refresh unobserved bank, transfer materials |
| Market | refresh stale market, watchlist item crossed a threshold |
| Advisor (own) | "data gap" candidates: unknown section blocks another candidate |

### Step 2: eligibility

Evaluate each prerequisite expression with three values: `Satisfied`, `Unsatisfied`, `Unknown`.

- Any `Unsatisfied` -> `Blocked`. Listed in a separate "Unlock paths" group with the shortest unlock chain and its cost. Never ranked as zero.
- Any `Unknown` (and none `Unsatisfied`) -> `VerifyFirst`. The engine emits a data-gap candidate (for example "open bank on character B") and keeps the original candidate in a "pending verification" group with its potential value shown as unverified.
- All `Satisfied` -> `Eligible`.
- Excluded, snoozed or insufficient-budget candidates are removed before ranking and counted in a "hidden because" summary so the user can see why (A17).
- Unknown observation of a lockout or cooldown is never "ready" (§8.3). An inferred-ready timer is eligible only with `Inferred` confidence and shows last observation.

### Step 3: value vector

For every eligible candidate compute components in their own units. Components are never summed across units without a weight.

| Component | Unit | Notes |
| --- | --- | --- |
| `Gold` | copper net, as q25/q50/q75 | Revenue after fees, minus inputs bought at ask for the needed quantity (depth-aware; A10), minus consumed reserved items valued at their best alternative disposition (opportunity cost). Null when price, quantity depth, probability or eligibility is unknown. |
| `Progress` | points per goal key | Skill points, reputation, attunement steps, goal checklist progress. Normalized per goal by remaining need. |
| `Xp` | xp | Only from observed or verified quest/activity data. |
| `FutureIncome` | copper | Unlock value: only when an explicit effect maps it (for example cooldown profession unlock) and tagged `Projected`. Reported, not added to `Gold`. |
| `Risk` | 0..1 | Higher is worse. |
| `Preference` | -1..1 | From user's liked/avoided activity kinds and feedback; local only. |
| `Minutes` | minutes | Sum of setup, travel, execution, waiting; waiting that can overlap with other steps is marked `Overlappable`. |

Confidence class from evidence: `Observed`, `Inferred`, `Estimated`, `Manual`, `Community` (matches §9.3 fact types). Weakest-link rule: candidate confidence is the lowest class among its load-bearing evidence. Freshness penalty: each evidence item has a freshness horizon per source class (configurable, defaults in the design below); beyond horizon the candidate is flagged `StaleInputs` and its `Gold` uses q25 only.

Default freshness horizons (to be tuned on real data, recorded as `ModelVersion` parameters): market snapshot 3 h, own inventory section 24 h for planning crafts, cooldown observation until `readyAt`, community farm benchmark 14 days before marked experimental.

### Step 4: claim de-duplication

Each candidate lists `ClaimKeys` naming the outcomes whose value it claims, e.g. `item:{id}:disposition:{character}`, `cooldown:{group}:{character}`, `skill:{profession}:{character}`, `goal:{id}`. Rules:

- Within one plan, a claim key counts once. When two candidates claim the same key, the higher-scoring one keeps the value; the other is rescored without it, or dropped if its value falls under the minimum threshold. This covers crafted output vs its sale, a raw material sold vs crafted, and shared cooldown groups (A13).
- Materials claimed by an earlier step reduce the quantities available to later candidates (a plan-local ledger of reserved quantities and copper).
- Cooldown groups are one claim key, so only one transmute-style craft is schedulable per group, and the margin per cooldown is the comparison shown.

### Step 5: normalize and score

Per objective preset, weights `w` over: `GoldRate`, `Progress`, `Xp`, `LowRisk`, `Preference`, `FutureIncomeHint` (the last defaults to 0).

1. `GoldAdj = q25 + c * (q50 - q25)` where `c` is the confidence factor: `Observed` 1.0, `Inferred` 0.75, `Estimated` 0.5, `Manual` 0.5, `Community` 0.25. This is a documented risk adjustment, not a probability.
2. Rate components: divide by `Minutes` (non-overlappable) to get per-hour values. Wait time that overlaps with other scheduled steps is excluded from the rate but still constrains the schedule.
3. Normalize each component across the eligible set by robust percentile rank in [0,1]. Components with fewer than 3 non-null values get 0.5 for everyone (no information) and the reason `InsufficientSpread`. Ties use average rank.
4. `Score = sum(w_k * norm_k) - w_risk * risk`. A candidate with a null `Gold` contributes 0 to the gold term and carries the label `ReturnUnknown`; it is still rankable by other components.
5. Deterministic tie-break: higher `Score`, then lower `Gold` spread (q75-q25), then shorter `Minutes`, then `ActivityKey` ordinal.

Weights are stored per workspace, visible in a "Why this order" panel and editable. Presets are data, versioned with `ModelVersion` (for example `advisor-rank/1`). Changing a preset's definition bumps the version.

### Step 6: Pareto marking

Over dimensions (`GoldAdj/hour` higher, `Progress/hour` higher, `Risk` lower, `Minutes` lower) mark non-dominated candidates as `OnFrontier`. The list can be filtered to the frontier. The hero is the highest `Score` among frontier members. "Why this over the next two" is generated by diffing component values and weights of the top three (structured diff, rendered text).

### Step 7: deterministic session plan

Goal: select and order steps for T minutes.

1. Discretize time to 5-minute slots. Step duration is rounded up.
2. Pinned candidates and their dependency closure are placed first (the user's choice outranks the score). If pinned steps exceed T, the plan reports `OverBudgetByPins`.
3. Deadlines: steps with a deadline inside the session horizon (cooldown expiring before logout, reset) are scheduled before their deadline or listed as `MissedIfNotDone`.
4. Remaining slots: if the eligible set has at most 24 candidates after claim de-duplication, solve the knapsack exactly (dynamic programming over slots, maximizing total `Score`, subject to budget check run along the path). Otherwise greedy by `Score` per slot with dependency closure, followed by one deterministic 2-swap improvement pass. Both paths are deterministic.
5. Budget: running balance starts at `B - reserve`. A purchase step needs enough balance at its position; proceeds from earlier steps count only when marked `Realized` (cash in hand, such as vendor sale), not when listing on the AH.
6. Order: dependencies, then deadline, then waiting steps first (start the cooldown or listing, do other work meanwhile), then by score.
7. Totals: show conservative low (sum of q25), mid (sum of q50) and high (sum of q75) for `Gold`. These are labeled "sum of per-step ranges, not a probability interval". Unknown steps are excluded from totals and counted ("2 steps without estimate").
8. Fallbacks: for each step, the next best substitute that fits the same time slot and does not use the same claim keys; shown when the step is blocked or dismissed mid-session.
9. Replan: same algorithm with a new context. The new plan has `SupersedesPlanId`. The old plan and its evidence stay readable.

### Plan validity and staleness

`ValidUntil` = earliest of: each step's input freshness horizon, earliest cooldown/lockout state change that invalidates a step, and plan horizon (default 6 h). Staleness is evaluated at read time: the read model compares the plan's recorded input version stamps with the current stamps. No event is appended for staleness. States: `Fresh`, `InputsChanged` (newer data exists), `Expired` (past `ValidUntil`), `Superseded`. A stale plan is never edited in place.

### Evidence drawer content

Opening a recommendation shows, resolved server-side by `EvidenceView`:

- Inputs table: source, fact type, observed-at, retrieved-at, market, game build/catalog version, completeness.
- Assumptions (fees, reserve, quantity, sell strategy) and which ones the user can change; changing one triggers a local replan preview, not an event.
- Component values with ranges, weights, and normalized contributions.
- Top two alternatives with the diff.
- Conflicts between sources shown side by side, not averaged.
- Expired evidence rendered as "this evidence is no longer available (retention policy)" and the original event data that remains; never reconstructed (§8.2).
- Outcome section: expected vs observed once linked.

### Recorded farm-session evidence

On a saved farming recommendation's Recorded evidence page, choose a finished Farming journal session and confirm the link. The session must be non-sample and in the same non-demo workspace. It must match the character if the recommendation names one, and the recommended route if the session records a route. A missing route is shown as unknown, not inferred from the recommendation. The link is a player's assertion, not proof that a session followed the plan or occurred within its validity window.

`RecommendationFarmSessionLinked` appends the workspace and farm session IDs to the recommendation's event source. `SavedFarmSessionLink` projects the reference without changing the original decision. Chronicle uniqueness constraints allow one link per recommendation and reserve each farm session ID to one recommendation. This does not reconcile the same real-world session recorded under two different journal IDs. There is no unlink or reassignment in this slice.

The page shows the original estimate alongside the current journal's active time, recorded net cash and, separately, any estimated unsold loot. Later journal sales or revaluation may change the outcome display, not the original estimate. Addon net purse movement is retained only in journal notes (see [Farm session import](../../integrations/farm-session-import.md)); Today points to the journal instead of parsing notes or counting the movement as cash. The link is evidence only: there is no automatic matching, combined gold total, cross-link aggregation, calibration or change to rankings.

## Event model

Event source IDs: workspace-level preferences use `WorkspaceId`; plans use `SessionPlanId`; recommendations use `RecommendationId`. Events carry model/rule versions and no free text from AI or providers.

### Events

| Event | Event source | Payload (summary) |
| --- | --- | --- |
| `PlanningPreferencesSet` | `WorkspaceId` | `Objective`, weights (named components), default minutes, reserve copper, `ModelVersion`. One event per change; last wins in the reducer. |
| `ActivityPinned` / `ActivityUnpinned` | `WorkspaceId` | `ActivityKey`, optional `CharacterId` |
| `ActivityExcluded` / `ActivityExclusionLifted` | `WorkspaceId` | `ActivityKey` or kind pattern enumeration |
| `SessionPlanGenerated` | `SessionPlanId` | `WorkspaceId`, scope (characters, `MarketId`), `AvailableMinutes`, budget, reserve, objective, `ModelVersion`, input version stamps, `EvaluatedAt`, `ValidUntil`, `SupersedesPlanId?`, ordered step list of `RecommendationId` and slot offsets, totals low/mid/high copper (nullable) |
| `RecommendationGenerated` | `RecommendationId` | As in §12.6: `WorkspaceId`, `CharacterId?`, objective, `ActivityKey`, `ExpectedNetCopper?` (q50), minutes, `ConfidenceClass`, `ModelVersion`, `EvidenceReference`, `EvaluatedAt`, `ValidUntil`. Plus `SessionPlanId?` and `ReasonCodes`. |
| `RecommendationDismissed` | `RecommendationId` | reason code (enumeration) |
| `RecommendationSnoozed` | `RecommendationId` | `Until` UTC |
| `RecommendationCompleted` | `RecommendationId` | `CompletedBy: User`; optional entered outcome copper (labeled manual) |
| `RecommendationOutcomeObserved` | `RecommendationId` | link to observed fact (ledger entry id, farming session id, craft observation id), observed copper or counts, `ObservedAt`. Distinct from user completion (§8.3). |
| `RecommendationFeedbackGiven` | `RecommendationId` | thumbs/enumerated reason; feeds local `Preference` only |
| `AddonRecommendationsExportPrepared` | `ExportId` | `WorkspaceId`, device id, scope, schema version, `IssuedAt`, `ExpiresAt`, item count, content hash |
| `AddonRecommendationsDelivered` | `ExportId` | connector-reported write time, file hash |
| `AddonAdviceObserved` | `ExportId` | imported from addon SavedVariables: `LastAdviceLoadedAt`, `Status` (`Loaded`, `RejectedExpired`, `RejectedScope`, `RejectedVersion`) |

Notes:

- Outcome observation is produced by a reactor listening to M3/M4 facts (sale reconciled, farm outcome reconciled, craft completed) that already reference an `ActivityKey` or `RecommendationId`. Matching rule is deterministic: recommendation `ActivityKey` equals the activity key on the observed fact and observation time is within the plan window. Ambiguous matches are left unlinked and shown as aggregate (§12.4).
- Snapshots of price inputs are not in events. `EvidenceReference` points at a `RecommendationEvidence` record in the analytical store with a retention deadline from the source policy.
- Delete/erasure: no player free text in these events. Notes entered with completion are stored in the deletable store, not the event.

### Commands

| Command | Notes |
| --- | --- |
| `SetPlanningPreferences` | Validates weights >= 0, minutes within 5..480, reserve >= 0. |
| `GenerateSessionPlan` | Loads the context, runs `SessionPlanner`, appends `SessionPlanGenerated` + `RecommendationGenerated` events in one unit of work, writes evidence record. Idempotent on `(workspace, input stamp hash, preferences version)`: returns the existing plan if identical. |
| `ReplanSession` | `SessionPlanId`; same as above with `SupersedesPlanId`. |
| `PinActivity`, `UnpinActivity`, `ExcludeActivity`, `LiftExclusion` | |
| `DismissRecommendation`, `SnoozeRecommendation`, `CompleteRecommendation`, `GiveRecommendationFeedback` | Complete requires the recommendation to be in a non-superseded, non-dismissed state. |
| `PrepareAddonRecommendations` | Builds the export dataset from the current plan, validates against the schema and caps, appends the prepared event. Does not write files. |
| `AcknowledgeAddonRecommendationsDelivered` | Connector command, authenticated by device pairing. |
| `ImportAddonAdviceStatus` | Part of the account import path: maps addon `lastAdvice` section to `AddonAdviceObserved`. |

### Read models and projections

| Read model | Source | Access |
| --- | --- | --- |
| `PlanningPreferences` | reducer on `PlanningPreferencesSet`, pins and exclusions | live by workspace |
| `CurrentSessionPlan` | projection of `SessionPlanGenerated` + recommendation state events; staleness computed in query against current input stamps | live by workspace/scope (`Observe<T>`) |
| `ActiveRecommendations` | reducer over `RecommendationGenerated`, dismissed, snoozed, completed, outcome | live; filters per §11.2 (solo/group, character, PvP risk, time, capital) |
| `RecommendationEvidence` (`EvidenceView`) | analytical store record plus resolved evidence refs | by id; resolves only while permitted |
| `RecommendationCalibration` | reducer joining generated and outcome events | query: expected q25-q75 vs realized, by activity kind and model version |
| `AddonExportStatus` | reducer over prepared, delivered, advice observed | live; drives "Last export / import / advice" |
| `TodaySummary` | query only | scalar cards (observed liquid gold, pending proceeds, ready cooldowns, time budget used, completeness). Uses EF snapshot reads per ADR 0004; inventory liquidation estimate is a separate card and never added to liquid gold. |

Reactors:

- `OutcomeLinker`: listens to reconciled-sale, farm-outcome and craft facts; appends `RecommendationOutcomeObserved` when the deterministic match succeeds. Does not listen to its own events.
- No reactor regenerates plans. Input change only changes read-time state; the user triggers replan. (A later opt-in "auto replan on open" is a command invoked by the UI, still not a reactor.)

## Screens and routes

| Route | Surface |
| --- | --- |
| `/today` | Top strip (workspace, character, market, build, last market and addon observation, next regional reset), key metric cards, hero card, action list, plan timeline, agenda strip, source health. Filters in URL query. |
| `/today/plan/:planId` | Saved plan with step timeline, fallback per step, totals, state banner (`Fresh`, `InputsChanged`, `Expired`, `Superseded`). |
| `/today/evidence/:recommendationId` | Evidence drawer as a deep-linkable route (also opens as a drawer from `/today`). |
| `/today/preferences` | Objective preset, weights, time, reserve, pins, exclusions, snoozed. |
| `/settings/addon` | Export status, "Send to addon", file path set by connector, history of exports. Reuses Settings page. |

Empty and error states: no data shows explicit collection steps and safe default guidance, no numbers. Provider down shows cached values with age and no unqualified price recommendation (A09). Mobile: hero and list as cards, evidence as full-screen sheet.

## Addon export contract (§13.4)

Server builds a strictly typed dataset; the connector renders Lua literals. The addon never receives executable text.

```
schema            integer, increments on breaking change
exportId, issuedAt, expiresAt   UTC instants (integers)
scope             { workspaceKey, marketKey, characterKeys[] }  opaque ids, no account names
gameBuild         string
items[]           max 25: { rank, activityKind (enum), itemId?, qty?, copper? (integer), minutes?,
                            reasonCode (enum), text (sanitized plain, <= 120 chars, ASCII-safe subset) }
timers[]          max 25: { characterKey, kind (enum), readyAt, status (enum) }
hash              content hash of the canonical form
```

Rules:

- Caps on counts and string length enforced on the server and again by the connector. Invalid datasets are rejected, not truncated silently.
- Text is generated from reason codes by the server; no provider text, no AI text, no player-entered notes.
- The connector writes `Generated/Recommendations.lua` atomically to the addon directory it was configured for, only while the game process is not running if that can be detected; it never touches SavedVariables or other addons' files.
- Packaged fallback file is an empty valid table. Addon validates version, expiry, scope and build on load, then shows reason or falls back to local functions (A22).
- No auto reload, no input events. UI shows last export, last import, last advice as three separate timestamps.
- Remote mode: the dataset is pulled by the connector over authenticated HTTPS; the server never pushes to a device.

## Data dependencies

M5 consumes what the parallel tracks deliver. Names below are the contract M5 needs; confirm against merged code.

| Module | Needs | If missing |
| --- | --- | --- |
| Accounts/Characters (M1, exists) | Roster, observed sections with completeness and times, liquid copper, demo flag | Hard requirement |
| Market (M2) | Latest price per item with depth and quantity, snapshot time, source health, market selection, fees assumption | Plan limited to non-market candidates; market candidates absent with a visible reason |
| Inventory (M3) | Holdings per character/location with unknown vs empty bank, bound/transferable flags, reserved quantities | Craft and disposition candidates become `VerifyFirst` |
| Workshop / Professions (M3) | Recipe graph, known recipes per character, disposition comparison, skill-up candidates, cooldown groups | No craft candidates |
| Farming (M4) | Route performance distributions and sample counts, prerequisite expressions | No farm candidates |
| Agenda (M4) | Timers with status (`ready`, `soon`, `unknown`, `stale`, `manual`), regional reset rules, DST-safe instants | Timers shown as unknown; no cooldown candidates |
| Ledger (M4) | Pending proceeds, reconciled sales, outcome facts carrying `ActivityKey` | Outcome linking disabled; calibration empty |
| Addon/Connector tracks | `lastAdvice` section in the SavedVariables schema, connector write path for `Generated/Recommendations.lua` | Export prepared but not delivered; UI says so |

Requested contract additions to other tracks: each module's activity-producing fact should carry an optional `ActivityKey`/`RecommendationId` (so outcomes link deterministically), and each should publish a freshness stamp (a monotonic version or hash) that the planner records as an input stamp.

## Provenance and rights constraints

- Recommendations show only data the user is allowed to see under the source policy. Evidence records carry the retention deadline of the strictest contributing source. When it passes, the price details are deleted; the recommendation and its copper totals remain.
- Community farm benchmarks and guide-derived values are labeled `Community` and never raise a candidate above `Estimated` confidence.
- No paid-guide content, no copied text. Activity titles come from catalog names and reason-code templates.
- Calibration data stays local. No telemetry.

## Acceptance criteria (mapped to §18.1)

| ID | M5 behaviour |
| --- | --- |
| A01 | Today and plan work on the demo workspace with no key; no live claims. |
| A04 | Transfer or craft plan using an unobserved bank shows a `VerifyFirst` step, not an empty bank. |
| A09 | Stale or offline market: cached values labeled with age; plan flagged `StaleInputs`; no unqualified price recommendation. |
| A10 | Plan quantity limited to observed depth; remainder shown unknown; no margin on the unknown part. |
| A12 | Unknown DE probability or untradeable output: no best-value claim; reason names the missing evidence. |
| A13 | Two transmutes in one cooldown group: only one scheduled; comparison by margin per cooldown. |
| A14 | High-variance farm ranks with spread and sample count; expected vs realized shown separately. |
| A15 | Plan involving a weekly reset uses UTC instants and the regional rule; DST shift handled; old plan remains auditable. |
| A17 | Reserve and insufficient gold: planner respects the constraint and lists feasible alternatives. |
| A22 | Export, `/reload`, advice loaded with correct timestamps; expired or invalid export ignored with reason. |
| A25 | Addon package from this milestone contains the empty fallback `Generated/Recommendations.lua` and no personal data. |
| A30 | Demo plans and exports are isolated and labeled; never mixed into real workspace. |

Proposed new matrix rows (add to §18.1 when built):

| ID | Given/When | Then |
| --- | --- | --- |
| A31 | Same inputs and clock run twice | Identical plan, identical export hash |
| A32 | Two candidates claim the same item value | Value counted once; the weaker is rescored or dropped |
| A33 | Input data changes after a plan was generated | Plan reads as `InputsChanged`; no event appended; replan creates a new plan referencing the old one |
| A34 | Recommendation completed by the user, later a reconciled sale appears | User completion and observed outcome are separate facts; calibration uses the observed one |
| A35 | Export dataset exceeds caps or contains disallowed characters | Rejected by server and by connector; no partial file |

## Risks

| Risk | Mitigation |
| --- | --- |
| Percentile-rank normalization hides absolute magnitude | Show raw values next to normalized contributions; keep `ModelVersion` so presets can change; consider absolute scales if feedback shows confusion. |
| Confidence factors are arbitrary | Version them; calibration view compares expected and observed per class; do not present them as probabilities. |
| Other tracks name or shape candidates differently | Keep `ActivityCandidate` as the only seam; adapters live in the owning module. |
| Plan generation latency on large inventories | Candidate sources return bounded top-N per kind (default 50); exact DP only up to 24 candidates. |
| Export file races with game or addon managers | Atomic write, empty fallback, hash and expiry check in the addon; document manager behavior after testing. |
| Evidence expiry makes old recommendations unexplainable | Show the expiry message and keep structured non-restricted facts. |
| Reason-code text feels robotic | Templates reviewed in UI copy pass; text is not part of any event. |

## Ordered slice backlog

Naming follows `<Module>/<Feature>/<Slice>`. Each slice is vertical: events, command or query, read model, screen, specs.

1. `Advisor/Planning/ActivityCandidate`: contract types, eligibility evaluation (tri-state prerequisites), pure unit specs. No UI.
2. `Advisor/Preferences/SetPlanningPreferences`: command, reducer, `/today/preferences` form, objective presets as versioned data.
3. `Advisor/Planning/RankActivities`: scoring, claim de-duplication, Pareto marking; candidate sources from Workshop and Professions first, then Farming, Agenda, Ledger, Inventory (data gaps), Market (refresh). Specs for A10, A12, A13, A14, A31, A32.
4. `Advisor/Sessions/GenerateSessionPlan`: scheduler, budget path, pins and exclusions, `SessionPlanGenerated` and `RecommendationGenerated`, `CurrentSessionPlan` read model. Specs for A17, A31.
5. `Today/Overview/ActionList`: hero, ranked list, filters, plan timeline on `/today` (extends existing `Today/Overview`). Live query via `Observe<T>`.
6. `Advisor/Evidence/EvidenceDrawer`: `RecommendationEvidence` record, `EvidenceView` query, drawer and deep link; expiry rendering. Specs for A09 and evidence expiry.
7. `Advisor/Sessions/ReplanSession`: staleness query, `InputsChanged` banner, `SupersedesPlanId`. Spec A33.
8. `Advisor/Feedback/RecommendationLifecycle`: dismiss, snooze, complete, feedback commands and reducers.
9. `Advisor/Outcomes/LinkRecommendationOutcome`: `OutcomeLinker` reactor, `RecommendationCalibration` read model and a small calibration view. Spec A34.
10. `Advisor/Export/PrepareAddonRecommendations`: dataset builder, caps, schema, hash; server-side validation specs (A35).
11. `Advisor/Export/DeliverAddonRecommendations`: connector pull endpoint, delivered acknowledgement, `AddonExportStatus` and `/settings/addon` panel. Cross-track with the connector.
12. `Accounts/Import/AddonAdvice`: import `lastAdvice` section, `AddonAdviceObserved`. Cross-track with the addon (A22).
13. `Today/Overview/TodaySummary`: scalar cards, completeness indicators, no net-worth claim.
14. Manual browser and accessibility check for `/today` at 1440, 1024 and 390 px, light and dark; A01 and A30 browser checks.
