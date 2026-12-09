# M7 - Progression

Design for MASTER_SPEC §11.11 (progression hub and gear), §11.12 (leveling, training and quest guide), §11.13 (raids, dungeons, reputation, attunements). Status: design only.

Principle: factual, build-specific, provenance-carrying data and original algorithms. No paid-guide text or routes (RestedXP, Zygor), no fixed best-in-slot list, no combat advice, no auto-equip, no talent swaps.

## Scope

1. Gear: target builds, item comparison with transparent weights, per-slot upgrade plan with acquisition paths, raid-ready checklist.
2. Leveling and training: versioned quest/activity graph, constrained route of next steps, trainer and riding assistant, leveling investment analysis.
3. Raids, dungeons, reputation, attunements: content journal, lockout status, prep checklists, reputation goals, ICS export of user-chosen events.
4. Integration into the M5 advisor as new candidate sources (no engine change).

Out of scope: simulation of DPS, raid roster with other players, combat timing, waypoint automation. Waypoints only via supported game or TomTom APIs, later.

## User journeys

| Journey | Outcome |
| --- | --- |
| Set a target build | Pick role (tank/heal/caster/melee/PvP), encounter or content goal and stage. Build stored with a model version and game build label. |
| See cheapest meaningful upgrades | For each slot: current vs candidates, effective stat change under the chosen weights, source (drop, recipe, quest, reputation, vendor), time, cost, probability where known, ownership across alts. Items without verified acquisition show "source unknown". |
| Raid prep | Checklist for a raid: attunement state, gear thresholds the user set, enchants, consumables with confidence label, lockout, missing training. Resistance gear only appears if the encounter's mechanic is verified. |
| Leveling next steps | Choose style (fastest, dungeon quests once, zone completion, avoid PvP danger, solo or group). App gives the next 5-10 meaningful steps with why, prerequisites, duration estimate, reward, alternatives and confidence. Complete manually or by observed completion. |
| Reputation goal | Track current standing, repeatable sources and estimated time, marked uncertain where evidence is thin. |
| Calendar export | Select raid events and resets, download ICS with correct time zones; nothing is posted to an external calendar. |

## Event model

Static game facts (items, quests, NPCs, drops, reputation tables) live in `catalog.db` versioned by game build (ADR 0001 keeps catalog separate from the operational event store). Facts about the player and the user's decisions are events.

### Events

| Event | Event source | Payload |
| --- | --- | --- |
| `TargetBuildSelected` | `BuildId` | `WorkspaceId`, `CharacterId`, role, content goal key, stage key, weight set id and version, `GameBuild` |
| `TargetBuildRetired` | `BuildId` | reason enum |
| `CustomStatWeightsSaved` | `WeightSetId` | `WorkspaceId`, name, weights map (stat key to decimal), source label (manual, imported profile name) |
| `GearUpgradeGoalSet` | `GoalId` | `CharacterId`, slot, candidate `ItemKey`, planned acquisition path key |
| `GearUpgradeGoalClosed` | `GoalId` | reason (acquired, abandoned, superseded) |
| `QuestStateObserved` | `CharacterId` | `ImportBatchId`, `SectionCompleteness`, `ObservedAt`, completed set (compressed id list), active list. One event per section, like inventory. |
| `QuestMarkedCompleteManually` | `CharacterId` | quest key, `MarkedAt`. Distinct from observed (§8.3, §11.12). |
| `LevelingPreferencesSet` | `CharacterId` | style enum, avoid-PvP flag, solo/group, horizon |
| `LevelingStepSkipped` / `LevelingStepDeferred` | `CharacterId` | step key, until |
| `LockoutObserved` | `CharacterId` | already planned in M4 Agenda; M7 consumes it |
| `ReputationObserved` | `CharacterId` | `ImportBatchId`, completeness, `ObservedAt`, factions with standing and value |
| `AttunementStateObserved` | `CharacterId` | completeness, observed attunement keys with state (`Complete`, `InProgress`, `Unknown`) |
| `ReputationGoalSet` / `ReputationGoalClosed` | `GoalId` | faction key, target standing |
| `RaidPlanCreated` | `RaidPlanId` | `WorkspaceId`, content key, planned UTC instant, character set |
| `RaidPlanRescheduled` / `RaidPlanCancelled` | `RaidPlanId` | new instant or reason; UTC authoritative |
| `PrepChecklistItemAcknowledged` | `RaidPlanId` | item key, `Done` or `WontDo` (user-marked) |
| `CalendarExportCreated` | `ExportId` | selected event ids, created-at (no file contents) |

Addon-side observations (quests, reputation, attunements) arrive through the M1 import path as new sections. The addon exports only what supported APIs return (§13.2); unobserved stays unknown.

### Commands

`SelectTargetBuild`, `RetireTargetBuild`, `SaveCustomStatWeights`, `ImportStatWeightProfile` (permissible, validated data only; no executable content), `SetGearUpgradeGoal`, `CloseGearUpgradeGoal`, `ImportQuestSection` (extends the existing import), `MarkQuestCompleteManually`, `SetLevelingPreferences`, `SkipLevelingStep`, `DeferLevelingStep`, `SetReputationGoal`, `CreateRaidPlan`, `RescheduleRaidPlan`, `CancelRaidPlan`, `AcknowledgePrepItem`, `ExportCalendar` (query-like command returning ICS).

### Read models

| Read model | Source |
| --- | --- |
| `EquipmentProfile` | extends M1 `CharacterDetail` equipment with computed effective stats (query) |
| `UpgradeCandidates` | query over catalog + holdings (all alts) + weights; ranked per slot; each row carries acquisition evidence refs |
| `GearPlan` | projection of goal events; per-slot progress |
| `RaidReadiness` | query: attunements, lockouts, gear thresholds, enchants, prep checklist state per character and plan |
| `QuestJournal` | reducer over `QuestStateObserved` and manual completions with a provenance flag per quest |
| `LevelingRoute` | query: constrained route from the quest graph and preferences; not stored as events; steps have stable keys |
| `TrainingNeeds` | query: available spells, skills, riding by level and gold with cost and benefit |
| `ReputationProgress` | reducer plus catalog; estimates labeled |
| `ContentJournal` | catalog view with confirmed release/unlock state per ruleset and region (data from M8 when available; before that, manually curated entries with source link) |
| `AgendaRaidEvents` | projection of raid plans and lockouts for the Agenda and ICS export |

## Algorithms

### Gear score

`Score(item) = sum(weight[stat] * value[stat]) + sum(conditional effect terms)`. Weights come from a visible weight set. Rules:

- Compute the delta against the item currently in that slot after applying set bonuses, unique-equipped limits, weapon skill and type, enchants, talents that change stat value, and requirement checks. Unverified mechanics (hit cap, resistance caps) are used only if the catalog marks them verified for this build; otherwise omitted and listed under "not modeled".
- No universal weights. A weight set is labeled with its source and game build. Imported profiles are data with allowlisted keys.
- Upgrade significance = delta score as a fraction of the slot's score; a threshold bucket (minor/meaningful/major) is shown with the raw numbers.

### Acquisition cost

For each candidate and path (drop, recipe, quest, reputation vendor, vendor, auction): expected time and cost as ranges.

- Drops: only with drop evidence records (sample count, source). Unknown chance gives "chance unknown", never a guess. Lockout limits cap attempts per week.
- Auction: depth-aware price from M2, with freshness.
- Recipe: Workshop craft cost via M3.
- Reputation: remaining reputation divided by an estimated rate with uncertainty.
- Prerequisite graph (attunement, level, reputation, profession) resolved to the shortest unlock chain with cost.
- Ownership: if another character of the workspace owns the item or can make it, mark eligibility per transfer rules (bound, faction, mail restrictions). No cross-account bank assumption.

### Leveling route

Graph of quests and activities with prerequisite expressions, faction/class/level eligibility, rewards and travel links, versioned by game build and unlock phase. Route generation is a constrained search over the next N steps: maximize style-weighted value (xp per minute, reward value, chain completion, attunement progress) subject to eligibility and observed completion; deterministic tie-breaks as in M5. Steps carry confidence and evidence. Skipping or deferring does not invalidate the graph; the route recomputes from state. Detours are recovered by recomputing from observed state.

Leveling investment analysis compares time now against future cooldown or farm benefit for an adjustable horizon, reporting a range and labeling projected value as such.

## Screens and routes

| Route | Surface |
| --- | --- |
| `/progression` | Hub: per-character readiness card, goals, next steps |
| `/progression/gear/:characterId` | Slots, build selector, weights editor, upgrade table, acquisition drawer |
| `/progression/leveling/:characterId` | Route list, preferences, quest graph view (canvas only if it earns its place), step detail |
| `/progression/training/:characterId` | Trainer and riding needs |
| `/progression/raids` | Content journal, raid plans, readiness matrix, prep checklist, ICS export |
| `/progression/reputation` | Standing, goals, repeatable sources |
| `/content/:key` | Linked content detail (shared with M8) |

Each item/quest/farm page shows provenance and game build. Search covers item, quest, NPC, content, character.

## Data sources, provenance and rights

| Data | Source | Constraint |
| --- | --- | --- |
| Items, spells, recipes | Blizzard API if permitted, wago.tools (confirm license), user client build observations | Facts only; no client asset redistribution |
| Quests | Questie data / public quest data / game APIs | Verify Forever-specific data and license; do not copy proprietary routes |
| Drop rates | Community measurements with sample counts, personal farm sessions | Labeled `Community` or `Observed`; no bulk copied guide text |
| Attunements, lockouts, reputation | Addon observation (supported APIs only) | Unknown stays unknown |
| Raid logs | Warcraft Logs, opt-in, P2 | Verify Forever support and terms |
| Content release facts | Blizzard news / patch notes (M8) | Links and structured assertions, not articles |

All catalog rows carry `source`, `retrievedAt`, `gameBuild`, `licenseLabel`. Rows with an unknown license are not shipped; link-out only. User-created notes stay local.

## Acceptance criteria (mapped to §18.1)

| ID | M7 behaviour |
| --- | --- |
| A04 | Gear plan, quest journal or readiness with an unobserved section shows unknown and flags it as blocking where relevant. |
| A09 | Acquisition costs with stale market data are labeled and flagged. |
| A12 | Unknown drop chance or untradeable item: no fabricated best value; missing evidence listed. |
| A15 | A rescheduled raid and a DST shift: UTC instants and regional rule authoritative; readiness and ICS recomputed; old advice auditable. |
| A17 | Gear goal with insufficient gold or reserve: feasible alternatives shown. |
| A21 | Addon meets a secret or protected value for a quest or reputation field: reports unavailable; no bypass. |
| A30 | Demo progression data isolated and labeled. |

Proposed additions:

| ID | Given/When | Then |
| --- | --- | --- |
| A40 | Item with unique-equipped conflict or unmet requirement | Not recommended; reason shown |
| A41 | User marks a quest complete manually, later an observation says incomplete | Both shown with provenance; observed wins for eligibility, conflict visible |
| A42 | Content build changes the catalog version | Route and plan recompute against the new version; prior plan stays auditable |
| A43 | ICS export for a raid plan across a DST change | Correct local times; UTC instant preserved in the file |
| A44 | Imported weight profile contains unknown keys or executable-looking content | Rejected; nothing applied |

## Risks

| Risk | Mitigation |
| --- | --- |
| Thin Forever-specific quest and drop data | Build the factual catalog gradually, manual corrections with evidence (M8 knowledge correction flow), show coverage metrics, never fake completeness. |
| Weights seen as universal truth | Always show model, source, build and "not modeled" list. |
| Quest graph size and licensing | Import only permitted facts; measure coverage per zone; start with a thin slice (one zone range). |
| Completion not observable through addon APIs | Manual completion distinct from observed; evidence label on every step. |
| Calendar timezone bugs | Instants in UTC plus regional rule; tests across DST. |

## Ordered slice backlog

1. `Catalog/Versions/ActivateCatalogVersion`: versioned catalog store, build label, provenance columns (shared with M8; build the minimum here).
2. `Progression/Gear/SelectTargetBuild` and `SaveCustomStatWeights`: build and weights, validation of imported profile.
3. `Progression/Gear/CompareItems`: score, deltas, constraints (unique, set, weapon), "not modeled" list. Specs A40.
4. `Progression/Gear/UpgradeCandidates`: per-slot table with ownership across alts, acquisition drawer using Market and Workshop.
5. `Progression/Gear/GearPlan`: goals, progress, cost-effectiveness view, candidate source for M5.
6. `Accounts/Import/QuestsReputationAttunements`: new import sections (with addon), events, completeness (A04, A21).
7. `Progression/Quests/QuestJournal`: observed vs manual completion (A41).
8. `Progression/Leveling/LevelingRoute`: graph query, preferences, skip/defer. Start with one level range.
9. `Progression/Training/TrainingNeeds`: spells, skills, riding with cost and benefit.
10. `Progression/Reputation/ReputationGoals`: goals and estimates.
11. `Progression/Raids/RaidReadiness`: raid plans, readiness matrix, prep checklist with verified-only rules (A15).
12. `Progression/Raids/ExportCalendar`: ICS (A43).
13. `Advisor/Planning/ProgressionCandidates`: gear, leveling, reputation and raid prep candidate sources for M5; objective presets `RaidReadiness` and `Leveling` gain real candidates.
14. `Progression/Leveling/InvestmentAnalysis`: time now vs future benefit, labeled projection.
