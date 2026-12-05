# 0197. Large workspace performance budget, stress fixture guard and row limits

Status: accepted (B-390). Not built, specced, run or measured.

## Context
Long-term alt collectors have dozens of characters and years of observations. Nothing in the repository was sized against that, and no fixture of that size existed. The demo workspace (three characters) cannot show a quadratic read or a table with a hundred thousand rows. This phase forbade builds, runs, tests and CI, so no number here is measured.

## Decision

### Budget
- The budget is defined against one generated workspace: 60 characters, 300,000 stacks, 104 weekly imports, 365,000 price observations and 5,840 ledger entries (`StressProfile.Full`).
- Targets (95th percentile, warm, release build, local user): Today summary 1.0 s and advisor 2.5 s; Inventory server 1.5 s, interactive 3.0 s, response 5 MB; Market screener 1.5 s; search server 300 ms; table interactions 150 ms; import accepted 10 s and visible 60 s; full projection rebuild 15 min; at most 200 rendered rows per long table. They are first estimates chosen so each screen stays within what feels immediate or brief; they are not derived from measurements.
- Targets, the procedure and the measured values live in `docs/architecture/performance-budget.md`. Measured values are TBD. A target changes only through a new ADR; a miss is recorded as a miss.

### Stress fixture and its guard
- The fixture is generated from existing events only (`WorkspaceCreated`, the import translation, item info, market snapshots, ledger entries). No new event types.
- It is deterministic arithmetic on indexes, and every name, alias, source and market says it is synthetic (ADR 0023). Item ids start at 9,700,001, apart from the demo fixture and the synthetic catalog.
- It lives in one reserved workspace identity, created as a demo workspace with demo characters, so existing demo markers and refusals apply unchanged.
- Synthetic rows cannot enter a real workspace: the generator writes to the reserved identity only, refuses a store that holds any non-demo workspace, and refuses a second run. The stress workspace cannot be exported to a file.
- Real rows cannot enter the stress workspace through the account import: `ImportAccountExport` refuses it.
- The generator is a controller endpoint, not an Arc command, so it has no generated proxy and no screen. It answers 404 unless the environment is `Development`, `ForeverAtlas:StressFixture:Enabled` is true and the request is local. The compose deployment sets `Production`, and any environment other than `Development` keeps it off.
- It appends in groups (one import, one character, one market week, one ledger month at a time) through the event log, because one command result cannot carry the whole workspace.

### Paging and row limits
- Chronicle `Observe` offers a filter but no paging, and a new query parameter changes a generated proxy that cannot be regenerated without a build. So no query contract changes in this phase.
- Server reads that were quadratic in holdings were made linear (Inventory totals, sources and rows; search hits). Results are identical.
- Long tables (Inventory holdings and totals, Market screener) render at most 200 rows and add 200 per request. Filtering, sorting and totals run on the full list before the cut, the footer states "first N of M rows", and nothing is dropped from any figure. This is a render limit, not virtualization: the repository has no virtualization component and a new dependency could not be verified here.

## Consequences
- The Inventory response is still the whole workspace; its 5 MB target is expected to be missed until the holdings query is paged server-side.
- The stress market is a shared fact like every market, so it is visible from other workspaces in the same store. The stress workspace belongs in a disposable store, and the generator enforces that at creation time only: a real workspace can still be created afterwards in that store.
- Other write paths into the stress workspace (workspace file import and merge, market scan imports, manual entries) are not individually refused. The reserved identity, the demo flag, the label and the disposable store are what keep it apart there.
- Ledger entries get random identities, so two runs differ in those ids only.
- Follow-ups, none done here: a CI job that generates the fixture and reports regressions against the budget; specs for the generator and the two refusals; server-side paging for Inventory; a shared account snapshot; a slim screener read model; a synthetic 60-character SavedVariables file for the import measurement.
