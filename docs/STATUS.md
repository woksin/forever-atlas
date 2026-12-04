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

## M8: content intelligence and forecasting (track G)

Design: `docs/design/milestones/m8-content-forecasting.md`. ADR: `docs/decisions/0070-forecasting-price-source-decoupling.md`. Not built or run in this track; the parent integration build is the first compile.

**Implemented (unverified):**
- Content backend: announcements, facts with propose/verify/reject, release reschedule/cancel, audit trail, live timeline, impact graph on read, fixture loader.
- Forecasting backend: baseline models, forecast view per series and horizon (q10/q50/q90, confidence reasons, withheld reason, naive comparison), walk-forward `RequestBacktest` with live `BacktestRun` list.
- `/content` page with Timeline (filters, fact panel with audit, review actions, impact), Forecasts (SVG band chart, model table) and Backtests tabs.

**Demo/fixture:** all price series, content facts and impact relations are synthetic and labelled as fixture. There is no real price source yet (needs Market, M2).

**Gaps:** screens use generated proxies that do not exist until the first build; no specs; audit action is shown as a number; reviewer name is a fixed local label; no scenario simulation, inflation index, global search or cancel for backtests; backtests run within the request.
