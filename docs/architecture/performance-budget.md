# Large workspace performance budget (B-390)

Status: targets set, **nothing measured**. The first CI baseline and the reference-machine measurements are pending. See [ADR 0197](../decisions/0197-large-workspace-performance-budget.md) for the targets and [ADR 0284](../adr/0284-performance-and-connector-ci.md) for CI coverage.

## The stress workspace

The budget is measured against one generated workspace, the `full` profile of the stress fixture (`ForeverAtlas/Accounts/Import/Stress`). All of it is synthetic (ADR 0023): no value comes from a game client.

| Dimension | `full` | `smoke` |
|---|---|---|
| Characters | 60 | 4 |
| Stacks (bags and bank) | 300,000 (2,500 per section) | 400 |
| Distinct items | 2,000 | 40 |
| Holdings after grouping stacks per character, location and item | about 150,000 | about 200 |
| Earlier weekly imports (currency per character) | 104 weeks, 6,240 character observations | 4 weeks |
| Market price observations | 365,000 (500 items, 730 days, daily) | 140 |
| Ledger entries | 5,840 (8 per day, 730 days) | 28 |

`smoke` only proves the generator works. Budgets are stated for `full`.

How the workspace is labelled and kept apart:

- Its name is "Synthetic stress workspace (not real data)", its characters are "Stress 001" to "Stress 060", its account alias is `synthetic-stress-account`, its source is `forever-atlas-stress-fixture`, and its items are "Synthetic stress item 00001" and up, with item ids from 9,700,001.
- It is created as a demo workspace and its characters are demo characters, so every screen shows the existing demo marker and the existing demo refusals apply (connector imports, addon exports, sell hints).
- Its identity is fixed and reserved (`StressWorkspace.Id`). The generator writes to that identity only.
- The generator refuses to run in a store that holds any non-demo workspace, and refuses to run twice in one store.
- A SavedVariables import into the stress workspace is refused, and the workspace cannot be exported to a file.
- Prices go to their own market, "Synthetic stress market (not real data)", as fixture facts. No provider discovers that market. **Limit:** markets are shared by all workspaces in a store, so that market is selectable from any workspace in the same store. This is why the stress workspace belongs in a disposable store.

## Generating it

The generator is an HTTP endpoint that answers 404 unless all three hold: the host environment is `Development`, the setting `ForeverAtlas:StressFixture:Enabled` is `true`, and the request comes from the local machine. The compose deployment sets `Production`, and any environment other than `Development` keeps the endpoint off whatever the setting says. No screen calls it.

1. Start from an **empty, disposable** development store. Never use a store that holds your own data.
2. Start the app host with the setting on: `ForeverAtlas__StressFixture__Enabled=true dotnet run --project ForeverAtlas.Composition`.
3. Find the backend address in the Aspire dashboard, then: `curl -X POST "http://localhost:<port>/api/dev/stress-workspace?profile=full"`.
4. The answer lists the workspace id and the generated counts. Wait until the read models have caught up before measuring (the Chronicle workbench shows observers as caught up).
5. Discard the store afterwards. There is no cleanup command.

## Budgets

Reference conditions: the `full` stress workspace, a release build, one local user, a warm process (each screen opened once before timing), the reference machine recorded with the results. Times are the 95th percentile of 20 runs unless stated.

| Action | What is timed | Target | Measured |
|---|---|---|---|
| Open Today | Navigation to the account summary being shown | 1.0 s | TBD |
| Open Today | Navigation to the advisor's suggestions being shown | 2.5 s | TBD |
| Open Inventory | `InventoryForWorkspace` server time | 1.5 s | TBD |
| Open Inventory | Navigation to the first holdings rows being interactive | 3.0 s | TBD |
| Open Inventory | Response size | 5 MB | TBD |
| Inventory search | Keystroke to the filtered table being drawn | 150 ms | TBD |
| Open Market | Navigation to the screener rows being interactive (500 priced items) | 1.5 s | TBD |
| Market screener sort or filter | Click to the table being redrawn | 150 ms | TBD |
| Global search | `SearchWorkspace` server time for one term | 300 ms | TBD |
| Import | One SavedVariables import of 60 characters and 300,000 stacks: command accepted | 10 s | TBD |
| Import | The same import: Inventory shows the new observation time | 60 s | TBD |
| Projection rebuild | All observers caught up after a full replay of the stress store | 15 min | TBD |
| Any measured screen | Rendered table rows in the document at one time | 200 per table until "Show more rows" | TBD |

**Expected misses.** From reading the code, two targets are unlikely to be met by what is in place now, and they need a contract change rather than a tweak:

- Inventory response size. The query returns every holding of the workspace in one response, about 150,000 rows for `full`. The 5 MB target needs server-side paging of that query (follow-up 1).
- Projection rebuild and import catch-up have never been timed at this size. Their targets are a first estimate.

A missed target is recorded as missed, with the measured value. Targets are changed only by a new ADR.

## Measurement procedure

Run this at the integration build, on the reference machine, and write the results into the table above with the date, commit and machine.

1. **Prepare.** Build in release configuration. Generate the `full` stress workspace as described above in an empty store. Record the event count from the generator's answer and the size of the store on disk.
2. **Rebuild time.** Stop the app. Reset all read models (replay every observer from the Chronicle workbench, or start against the same event store with empty read model storage). Start the app and time from process start until every observer reports caught up. Run 3 times, record the slowest.
3. **Server times.** With the app warm, call each query endpoint 20 times with `curl -w "%{time_total} %{size_download}\n" -o /dev/null -s` and take the 95th percentile and the size: the account summary and advisor queries of Today, `InventoryForWorkspace`, `PricesInMarket` for the stress market, and `SearchWorkspace` with the terms `stress`, `00042`, `9700042` and `zz` (many hits, few hits, an id, no hits). The endpoint addresses are in the generated proxies beside each query.
4. **Screen times.** In a Chromium browser with the performance panel recording and no CPU throttling, select the stress workspace, then for Today, Inventory and Market: navigate from another screen and read the time from navigation start to the element named in the budget table. Do this 20 times per screen. Then repeat 5 times with 4x CPU throttling and record those separately as "throttled".
5. **Interaction times.** On Inventory, type `stress item 00042` into the search field one character at a time and record the longest interaction in the performance panel. On Market, click a column heading to sort and toggle each filter once; record the longest.
6. **Row count.** On Inventory (Bags tab and Totals tab) and the Market screener, count rendered body rows with `document.querySelectorAll('tbody tr').length` before and after one "Show more rows".
7. **Import.** Importing into the stress workspace itself is refused by design. In the same disposable store, with the stress workspace already present, time one ordinary SavedVariables upload into a second, empty workspace. Use only synthetic data. The current 60-character import fixture has 120,000 stacks; record it separately from the full 300,000-stack targets as described below.
8. **Record.** Fill in the "Measured" column only for a like-for-like reference measurement, mark each row met or missed, and list the three slowest steps of any missed row.

## CI measurements (B-404)

The [performance workflow](../../.github/workflows/perf.yml) runs on pushes to `main` and on manual dispatch, using the existing Aspire development host and a fresh GitHub-hosted Ubuntu x64 runner. The full stress endpoint seeds the screen-query workload. It does not time seeding against a projection-rebuild target.

`node scripts/generate-perf-fixture.mjs <output-directory> 390404` writes synthetic SavedVariables, a matching workspace export and a manifest. The generated files have a fixed observation time and 60 characters with 1,000 stacks each in bags and bank (120,000 stacks in all). Each Lua stack uses at least four parser entries; 300,000 stacks would exceed the 500,000-entry cap. CI uses the real preview and confirmation commands in separate synthetic destinations, never the reserved stress workspace or an existing user store. Only `measurements.json` is retained as an artifact, not source files, logs, or store contents.

- The Today summary and advisor, Inventory, Market and all four global search terms are timed from request start to the last decoded response byte. Each exact query shape gets one warm-up and 20 sequential samples; use nearest-rank p95. Inventory response bytes are measured with identity encoding; 5 MB means 5,000,000 bytes.
- Today and Market API timings are compared with the respective navigation targets as API-only proxies, not browser timings. Inventory and search API timings include HTTP and response transfer, not just server work. Browser navigation, interaction, DOM row counts and projection rebuild remain manual.
- Imports have one sample each. SavedVariables confirmation and first matching Inventory observation are compared with the 10 s and 60 s targets using the **reduced fixture**, not as evidence that a 300,000-stack import meets them. Both previews and the workspace export confirmation and visibility timings are report-only. The visibility interval includes polling and the Inventory response.
- Record every target crossing; annotate a warning above 120% of target and fail above 200%. Missing or incomplete results fail independently of the thresholds. Inventory response size is expected to miss until server-side paging lands; the job does not exempt it.

### Recorded CI baselines

Record the first complete run here with its UTC date, commit, runner image and hardware, and a link to its job summary or `large-workspace-measurements` artifact. Include p95s, response bytes and single import samples, including misses. Compare like fixture sizes and machine classes only; do not copy API proxy values into the browser or full-size import rows above.

| UTC date | Commit | Machine class / image / hardware | Measurements and run |
| --- | --- | --- | --- |
| Pending first complete run | — | GitHub-hosted Ubuntu x64 / TBD / TBD | TBD |

## Hot paths reviewed

Fixed in B-390:

| Path | Problem | Change |
|---|---|---|
| Inventory totals (`InventoryOverview.TotalsOf`) | For every item, a scan of all holdings (`BreakdownOf`) and of all reserves: holdings times items | Breakdown from the already grouped holdings; reserves looked up from a dictionary |
| Inventory sources (`InventoryOverview.StatusOf`) | For every character and location, a count over all holdings: 300 scans for 60 characters | Counts grouped once |
| Inventory rows (`InventoryOverview.RowFrom`) | The catalog's recipes were searched once per row | Once per distinct item |
| Global search items and quests (`WorkspaceSearch`) | A hit, with its sorted distinct holder names, was built for every item and quest before the term was applied | The term is applied first; only matches become hits |
| Inventory holdings and totals tables, Market screener | Every row was put in the document | At most 200 rows per table, with a visible count and "Show more rows"; search, filters, sorting and totals still use the full list |

Left as they are, with the reason:

| Path | Problem | Why it is left |
|---|---|---|
| `InventoryForWorkspace` | Returns every holding in one response; the screen filters in the browser | Paging changes the query contract and its generated proxy, and the screen's filters, item detail and totals would have to move to the server. That is a design change to do with a build at hand (follow-up 1) |
| `AccountSnapshot.Load` | Reads every character with all its stacks. 17 callers, several of them on Today, each load it again | A shared or cached snapshot needs a decision on freshness and invalidation (follow-up 2). Each call is one batch of reads, not one per character |
| `PricesInMarket` | Sends each item's 7-day price window to the browser although no screen was found reading it; the screener sorts and filters in the browser | Dropping the field changes a stored read model's contract and proxy (follow-up 3). Chronicle `Observe` has no paging, so the list cannot be paged without a different read path |
| Global search quests and reputation | `Current<QuestJournal>()` and `Current<ReputationState>()` read every workspace's rows, then keep this workspace's | These models carry no workspace id; filtering in the store needs a model change or an untested predicate. Rows are one per character, so the cost grows with characters, not stacks |
| Global search, every query | Loads the whole account snapshot and item catalog per term | Needs a search index or the cached snapshot of follow-up 2. The palette already waits 250 ms after the last keystroke |
| Today advisor | Reads the workspace's entire ledger to build the statement | Bounding it by date would change the figures the advisor reports. Needs a rolled-up ledger read model |
| `AccountSnapshot.ReserveFor`, `AvailableTo` | Linear scans per call | Reserves are a short, player-entered list; callers ask per plan line, not per holding. Not changed without a measurement |
| Inventory sources and currencies tables, item detail | Not row-limited | One row per character and location (300 for `full`), or one item's rows |
| True list virtualization | The repository has no virtualization component, and adding a dependency cannot be verified without an install and build | The row limit above bounds the document instead. Revisit if the 150 ms interaction target is missed |

## Follow-ups

1. Server-side paging and filtering for Inventory holdings (new query contract, regenerated proxy).
2. One account snapshot per request scope or a short-lived cache, shared by Today's signals and global search.
3. A slim screener read model without the price window.
4. Record the first complete CI run and the reference-machine measurements. The CI job and synthetic import file are described above.
5. Verify reference-size import and projection rebuild separately; the reduced import fixture does not establish the full import budget.
6. Specs for the stress generator (profile counts, determinism, every event marked demo or fixture) and for the import and export refusals.
