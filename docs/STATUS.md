# M0–M1 branch status

Forever Atlas is on `m0-m1-foundation`. The goal is to prove a local loop from demo or manual SavedVariables import to the roster and account overview, including replay safety and persistence. Implementation is not evidence that the loop works.

| Work | Branch status |
| --- | --- |
| M0 scaffold and verification foundation (WP0) | Cratis Aspire scaffold with SQLite; solution and executable spec project are present. See verification results for run status. |
| Workspace, import and character domain slices (WP1) | In progress; includes guarded import idempotency, section merge, read models and demo data. |
| Lua data parser and normalization (WP2) | In progress; includes bounded literal parsing, addon v1 normalization and manual import preview. |
| App shell and renderer (WP3) | In progress; includes navigation, theme and Cratis Components renderer integration. |
| Addon, packaging, CI and docs (WP4) | The addon source, packager, Linux workflow and format documentation are present. The addon is unverified in a live Forever client. CI configuration is not a recorded CI run. |
| Account and character screens (WP5) | In progress; includes Today, roster, detail, import and Settings screens. |

## Baseline versions

| Tool or dependency | Version |
| --- | --- |
| Cratis / Arc EF integration | 25.20.1 |
| Chronicle client | 19.208.0 |
| Cratis CLI / templates | 3.167.0 / 1.9.2 |
| Target framework / local SDK | `net11.0` / `11.0.100` |
| CI Node.js | 24 with the Yarn version in `ForeverAtlas/package.json` |

## Verification results

**Pending — parent integration verification.** Record commands, exit codes and manual observations here before describing the branch as working.

- Release build, generated proxy drift check, executable specs, frontend build and lint.
- Addon package, archive contents, checksum, Lua syntax and workflow lint.
- Aspire startup with Docker. Prove demo load, manual fixture preview and confirm, duplicate import without new events, and persistence across a restart.
- Verify observed/unknown section behavior, live Chronicle-backed queries and the SQLite read-model layout during the manual run.

## Blockers and next slice

Verify the placeholder TOC interface number and guarded API behavior in a live Forever client; test a consented export without committing real player data. Windows CI is deferred. CurseForge publication is out of scope for this branch and requires approval and confirmed game-version metadata.

Finish M1 verification before starting M2 (market provider and separate analytics database). Workshop (M3), agenda/timers and farming (M4), an Alts Forever adapter with a pinned upstream schema, the companion file watcher, and AI/MCP (M9) are out of scope now.

## M7 — Progression

**Not built, not tested, not verified.** Branch `track/progression` was written without running a build, specs, generated proxies or the UI. Treat it as unverified code.

**What exists (code under `ForeverAtlas/Progression/`):**

- A static, synthetic fixture catalog with provenance ([ADR 0060](decisions/0060-progression-fixture-catalog-and-scoring.md)) and a `CatalogStatus` read model. All catalog data is fixture data; none describes the real game.
- Gear: custom stat weight sets, target build selection/retirement, upgrade goals, gear plan, upgrade candidates and slot comparison (weighted-sum score, buckets, unknown stays null), and an acquisition graph.
- Quests and attunements: quest journal and log, manual completion, attunement progress and chains.
- Reputation goals and progress; leveling route with preferences, skip and defer; training needs.
- Raids: plans (create, reschedule, cancel), prep acknowledgement, readiness, content journal; hub overview.
- `ProgressionPage` with hub, gear, leveling, quests, reputation, raids and training tabs (unbuilt).
- Additive import: optional `quests`, `reputation` and `attunements` sections in the addon v1 normalizer, three observation events, and demo fixture data.

**Gaps:**

- No real catalog data or catalog store; no permitted data source chosen.
- The addon does not yet export the three new sections; only the importer reads them. Not tried against a live Forever client.
- Scores omit set bonuses, enchants and gems, talents, caps, weapon skill, conditional effects and simulation.
- No specs recorded as run, no generated TypeScript proxy refresh, no UI check, no CodeScene result recorded here.
- Event and read-model storage layout on SQLite is unverified.
