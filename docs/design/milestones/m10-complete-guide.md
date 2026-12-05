# M10 - Complete guide

Design for MASTER_SPEC §11.16 (collections and long-term account goals, P3) and the remainder of the M10 row in §20: secondary and class professions, richer routes, multi-goal scheduling, accessibility and localization, optional community contributions. Status: milestone design; bounded mount evidence slice below.

M10 extends what M5 and M7 built. It adds no new engine: new goal types and activities arrive as typed `ActivityCandidate` sources and typed effects, not special-case scoring (§11.16). Coverage is measured, not asserted: a feature is "supported" only to the extent the catalog covers it, and the UI shows that coverage.

### Implemented boundary: observed mount journals

Guide displays the latest positive partial journal snapshot separately for each workspace/account alias/source character. See the [v1 mount observation contract](../../integrations/addon-savedvariables-v1.md#optional-v1-mount-journal-evidence). Goals carry workspace-scoped `(kind, collectibleId)` keys, not journal keys or account owners. In particular the sample glider (`990001`) is an invented fixture. No verified crosswalk exists: equal numbers do not establish agreement or disagreement. Manual marks and scheduling therefore remain unchanged. No negative ownership, pets, client compatibility or account-wide coverage is inferred.

## Scope

1. Collections: pets, mounts, cosmetics, achievements, rare collectibles, exploration, completion; versioned availability and sources; account-wide goals.
2. Goal tree: economic, progression, leveling-alt and user-defined challenge goals, with opportunity planning (nearby objectives, reset deadlines, shared dungeon runs, travel cost).
3. Secondary professions (cooking, first aid, fishing, as the game offers them) and class-specific professions or skills, added only when current rules and API evidence are verified for Forever.
4. Richer routes: multi-zone and multi-character routes using the M7 graph, optional TomTom/waypoint handoff through supported APIs, existing-leveling-addon link.
5. Multi-goal scheduling across characters and days (extension of the M5 planner).
6. Accessibility, localization, additional timezones/regions.
7. Optional community contributions (P3): corrections and farm reports with licensing, moderation and quality scoring. No required social service.

Out of scope: additional game flavors before Forever is reliable (§11.16), automated navigation, paid-guide content, hosted multi-tenant service without review.

## User journeys

| Journey | Outcome |
| --- | --- |
| Track a collection | Pick a collection (for example mounts). See owned, missing, and per missing item: source, availability window, cost, difficulty, and whether the account scope assumption is verified. Unknown account scope is shown as unknown. |
| Create a goal tree | "Epic mount" decomposes into gold, reputation, level and profession sub-goals, each with progress and an owner character. The user can add custom challenges. |
| Opportunity plan | "I have 90 minutes in zone Z": the planner proposes items that share a location or run (collect two goals on one dungeon visit), with travel cost and reset deadlines. |
| Add a secondary profession goal | Skill goal with recipes, route, material costs and cooldowns through the M3 optimizer; same evidence rules. |
| Multi-day scheduling | "Finish three goals by Friday reset" yields a week view allocating sessions to characters, respecting lockouts and cooldowns. |
| Accessible and localized use | Full keyboard navigation, screen-reader labels, reduced motion, high contrast, text scaling to 200%, language selection with localized item names where the data supports it. |
| Share a farm report (optional) | The user reviews an anonymized export of their own session data and chooses to share it to a configured community destination. Nothing leaves by default. |

## Event model

New domains reuse existing patterns. Catalog data (collectibles, sources, availability) is versioned content in `catalog.db`. Player facts are observed sections or user decisions.

### Events

| Event | Event source | Payload |
| --- | --- | --- |
| `CollectionsObserved` | `CharacterId` or account scope id | `ImportBatchId`, completeness, `ObservedAt`, collection kind, owned keys, `ScopeKind` (`Character`, `Account`, `Unknown`). Only what supported APIs return. |
| `AchievementsObserved` | `CharacterId` | same shape, achievement keys with completed time if available |
| `CollectionGoalSet` / `CollectionGoalClosed` | `GoalId` | `WorkspaceId`, collection kind, target keys or rule, owner character or account scope |
| `GoalCreated` | `GoalId` | `WorkspaceId`, goal type enum, parent `GoalId?`, title key or user title (user-entered text is stored in the deletable notes store, event keeps a reference), target spec, deadline UTC? |
| `GoalProgressMarkedManually` | `GoalId` | amount or state, `MarkedAt` (distinct from observed progress) |
| `GoalCompleted` | `GoalId` | `CompletedAt`, `Basis` (`Observed`, `Manual`) |
| `GoalAbandoned` | `GoalId` | reason enum |
| `ChallengeDefined` | `GoalId` | rule spec (typed criteria, no scripts) |
| `ProfessionRecipesObserved` | extension of `ProfessionsObserved` | secondary/class skill and known recipes, with completeness |
| `RoutePlanCreated` | `RoutePlanId` | scope, style, horizon, `ModelVersion`, catalog version |
| `MultiDayPlanGenerated` | `PlanId` | scope, horizon dates (UTC instants), `ModelVersion`, input stamps, per-day session plan ids |
| `WaypointExportCreated` | `ExportId` | target (`TomTom`), step keys, count; contents not stored |
| `LocaleSelected` / `AccessibilityPreferencesSet` | `WorkspaceId` | locale, reduced motion, contrast, text scale |
| `CommunityDestinationConfigured` | `DestinationId` | label, host, license accepted flag, terms version |
| `CommunityContributionPrepared` | `ContributionId` | kind, content hash, anonymization ruleset version |
| `CommunityContributionSent` | `ContributionId` | `SentAt`, destination id (no content) |
| `CommunityContributionReceived` | `ContributionId` | for inbound, moderated flow: source, license, quality score, moderation status |
| `ContributionModerated` | `ContributionId` | status, moderator, reason enum |

Observed vs manual stays distinct everywhere (§8.3). A collection observed at account scope is never assumed to apply per character, and vice versa.

### Commands

`ImportCollectionsSection` and `ImportAchievementsSection` (extend the M1 import), `SetCollectionGoal`, `CloseCollectionGoal`, `CreateGoal`, `DecomposeGoal` (adds child goals from catalog dependencies), `MarkGoalProgress`, `CompleteGoal`, `AbandonGoal`, `DefineChallenge`, `PlanOpportunities`, `GenerateMultiDayPlan`, `ExportWaypoints`, `SelectLocale`, `SetAccessibilityPreferences`, `ConfigureCommunityDestination`, `PrepareContribution` (shows full preview), `SendContribution`, `ReceiveContribution`, `ModerateContribution`.

### Read models

| Read model | Source |
| --- | --- |
| `Collections` | reducer over observed sections with scope and completeness; join with catalog for missing items and sources |
| `CollectionProgress` | query: owned, missing, with availability at the current catalog version |
| `GoalTree` | projection over goal events; progress rolled up from children; observed and manual progress tracked separately |
| `OpportunityMap` | query: missing items grouped by location, dungeon or reset window, with travel cost |
| `MultiDayPlan` | projection of plan events; staleness by input stamps (as in M5) |
| `ProfessionCoverage` | query: coverage of secondary and class skills per catalog version |
| `CoverageReport` | query over the catalog: percentage of quests, collectibles, recipes with verified sources per zone and category |
| `ContributionQueue` | outbound and inbound states |
| `LocaleAvailability` | which languages have catalog name coverage |

## Algorithms

### Typed activity effects

A new content type implements `IActivityCandidateSource` and declares effects (for example `GoalProgress(goalId, amount)`, `Collectible(key, chance)`, `Reputation`, `Skill`). The M5 ranker normalizes effect classes generically. No scoring code is added per content type. If a candidate needs a new effect class, add the class and its normalization rule once, covered by specs.

### Opportunity planning

Candidate set = missing goal items with eligible sources. Group by location, instance, reset window and travel zone (using catalog travel links). A group's value is the sum of distinct goal claims it covers (claim keys prevent double counting, M5 step 4), cost is travel + setup + execution time. Rank groups with the M5 scoring and weights. Chance-based collectibles show per-attempt probability only when evidence exists; otherwise "chance unknown".

### Multi-day scheduling

Horizon of days (default 7) bounded by the regional reset. Slots per day come from the user's time budget by weekday (preferences). The scheduler allocates M5 session plans across days with constraints: cooldowns (ready-at), lockouts, deadlines, budget carry-over from realized proceeds only, per-character time limits. Deterministic algorithm as in M5: dependency closure and deadlines first, then exact DP for small sets or greedy plus 2-swap. DST-safe: slots are UTC instants; day boundaries use the regional time zone rule.

### Community contributions (P3)

Opt-in only, no default destination. Anonymization removes names, aliases, ids and exact times beyond day granularity; the user sees the final payload before sending. Inbound community data requires a license record, moderation, quality score and source trace; it is `Community` confidence, never above `Estimated` in the ranker, and is never merged into verified catalog facts automatically. The existing correction flow (M8) is the path into the catalog.

## Screens and routes

| Route | Surface |
| --- | --- |
| `/progression/collections` | Collection overview and progress per kind, coverage badge |
| `/progression/collections/:kind` | Missing items, sources, availability, owner scope |
| `/progression/goals` | Goal tree, add custom challenge, manual progress |
| `/progression/opportunities` | Opportunity map and plan for a time budget |
| `/agenda/week` | Multi-day plan and calendar integration (ICS and timers from M7/M4) |
| `/professions` (extended) | Secondary and class skills where verified |
| `/settings/language` and `/settings/accessibility` | Locale, reduced motion, contrast, text scale |
| `/settings/community` | Destination, preview, history of contributions |
| `/content/coverage` | Coverage report so users see what the catalog does and does not know |

## Data sources, provenance and rights

| Data | Source | Constraint |
| --- | --- | --- |
| Collectible sources and availability | Blizzard API where permitted, permitted community facts with link, user observations | Versioned by game build; license label per row; no copied guide text |
| Account scope of collections | Verified by testing on the actual client | Unknown until verified; show unknown |
| Localization | Blizzard localized names where the API provides them, project-authored UI strings | Mark untranslated; no machine translation presented as official names |
| Waypoints | TomTom or supported game APIs only | Export data only, no automation |
| Community data | User-contributed under an explicit license | Moderated, quality-scored, source-traced; not required |

Do not copy proprietary route or collection guides. Do not redistribute Blizzard assets. All rows carry source, retrieval time, build and license label.

## Acceptance criteria (mapped to §18.1)

| ID | M10 behaviour |
| --- | --- |
| A04 | Collections or goals relying on an unobserved section show unknown, not zero progress. |
| A15 | Multi-day plan across a reset or DST change is correct in UTC and regional rule. |
| A17 | Goal plans respect reserves and offer feasible alternatives. |
| A21 | Unavailable or protected API values for collections are reported as unavailable; no bypass. |
| A28 | New screens meet the 390 px and keyboard-only criteria. |
| A30 | Demo goals and collections are isolated and labeled. |

Proposed additions:

| ID | Given/When | Then |
| --- | --- | --- |
| A59 | Collection observed at account scope | Owned state applies account-wide; a character-scope observation never fills other characters |
| A60 | Two goals claim the same source run | Run value counted once per distinct claim; opportunity plan shows both goals served |
| A61 | Manual progress later contradicted by an observation | Both visible; observed wins; conflict flagged |
| A62 | Locale without catalog names | Falls back to the default language per item with a marker; no mixed machine-translated names |
| A63 | Screen reader and keyboard traversal of goal tree | Tree semantics exposed; all actions reachable; focus visible |
| A64 | Community payload preview differs from what would be sent | Send blocked; preview must equal payload hash |
| A65 | Inbound contribution without a license record | Rejected; nothing enters the catalog |
| A66 | Multi-day plan with a lockout and a shared cooldown | Respected; the plan lists missed-if-not-done deadlines |

## Risks

| Risk | Mitigation |
| --- | --- |
| Collection coverage is thin or scope rules unclear | Coverage report; verify scope on the client before claiming it; unknown is a state. |
| Scope creep into many content types | Typed effects and candidate sources; no custom scoring; a content type ships when its data is verified. |
| Localization quality | Locale fallback rules; mark untranslated; avoid machine translation as authoritative. |
| Community moderation load and legal exposure | Optional, off by default, licensing and moderation required before inbound data; start with outbound-only export to the user's own destination. |
| Planner explosion on multi-day, many-character plans | Bounds per horizon and candidate count; fall back to greedy plus 2-swap; surface truncation. |
| Waypoint integration rules | Only supported APIs; export data; no automation. |

## Ordered slice backlog

1. `Accessibility/Audit/KeyboardAndScreenReaderPass`: audit existing screens (M1-M9), fix blockers; shared accessible table and chart alternatives. Can start earlier and run in parallel; listed first because later screens build on it (A28, A63).
2. `Accounts/Import/CollectionsAchievements`: new import sections with scope and completeness (A04, A59).
3. `Collections/Catalog/CollectibleCatalog`: versioned collectible, source and availability data with coverage report.
4. `Collections/Progress/CollectionProgress`: owned and missing, sources, availability.
5. `Goals/Tree/CreateGoal` and `DecomposeGoal`: goal events, tree projection, manual vs observed progress (A61).
6. `Advisor/Planning/GoalCandidates`: goal and collection candidate sources with typed effects; objective `Collection` becomes real.
7. `Goals/Opportunities/PlanOpportunities`: grouping by location and run, claim de-duplication (A60).
8. `Professions/Secondary/SecondaryProfessions`: observation and goal support where verified; reuse the M3 optimizer.
9. `Progression/Leveling/RichRoutes`: multi-zone and multi-character routes, existing-addon link, TomTom export (`ExportWaypoints`).
10. `Agenda/Planning/MultiDayPlan`: week scheduler and `/agenda/week` (A15, A66).
11. `Settings/Locale/SelectLocale`: locale infrastructure, fallback rules, string extraction (A62).
12. `Content/Coverage/CoverageReport`: coverage metrics page.
13. `Community/Outbound/PrepareContribution` and `SendContribution`: preview-equals-payload guard (A64). Outbound to a user-configured destination only.
14. `Community/Inbound/ModerateContribution`: license, moderation, quality score, source trace (A65). Only after legal and policy review.
15. `Settings/Accessibility/AccessibilityPreferences`: contrast, motion, text scale.
