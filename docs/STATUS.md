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

## Track B: Inventory, Professions and Workshop (M3)

Branch `track/workshop`. **Not built, not run and not specified yet**: written to the "no builds" rule of the parallel tracks. The React screens are written against the proxy names the generator will produce; expect compile fixes at integration.

What is implemented:

- **Inventory** (`/inventory`): holdings per character and location with known, stale and unknown states; bags, bank, equipped and mail views; account totals with lower-bound marking; currency per character; observation state per location; reserve and earmark per item (`SetItemReserve`).
- **Professions** (`/professions`): matrix of imported and manual skills; catalog recipes with skill-up colour and assumed chance; mark a recipe known; record a cooldown; record a profession manually; skill path optimizer v1 with segments, materials, candidates, assumptions and gaps.
- **Workshop** (`/workshop`): craft or buy per recipe with reagents and who can craft; production plan with craft steps, transfers, shopping list, blockers and assumptions; shared cooldown choice; vendor, auction or disenchant comparison.
- **Demo**: `LoadWorkshopDemo` creates a "Workshop demo" workspace with four synthetic characters, one manual profession, one reserve and one waiting cooldown. It is also offered from Settings and from each empty screen.

What is demo or fixture data:

- Item names, vendor prices, recipes, thresholds, cooldown lengths and disenchant rates come from `SyntheticCatalog` (`synthetic-fixture-v1`), invented and labelled on every screen (ADR 0023).
- The skill-up chance between yellow and grey is an assumed linear model (ADR 0025).
- No market source is registered on this branch, so auction prices are unknown and every cost is vendor-based (ADR 0024).

Known gaps:

- Mail, auction escrow, account and guild storage are not observed and never counted.
- No stack splitting or transfer planner for single items, no market depth on the item detail.
- Specializations, trainers and recipe sources are not modelled; cooldowns are user-recorded only.
- Skill path: owned stock, reserves and market depth do not constrain the route; net and gross objectives only.
- Production plans are not stored and have no progress; reserves are per item, not per character or goal.
- No specs for the optimizer, costing, reserve rules or reducers.

Decisions: ADR 0020–0026.
