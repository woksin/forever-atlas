# Forever Atlas integration status

This page describes the code on `integration`, not a release. The foundation covers the local loop from demo or manual SavedVariables import to the roster and account overview. Later milestone features and their gaps are listed below. Verification of an earlier revision does not cover the current combined branch.

| Foundation work | Source present on integration |
| --- | --- |
| M0 scaffold and verification foundation (WP0) | Cratis Aspire scaffold with SQLite, solution and executable spec project. |
| Workspace, import and character domain slices (WP1) | Guarded import idempotency, section merge, read models and demo data. |
| Lua data parser and normalization (WP2) | Bounded literal parsing, addon v1 normalization and manual import preview. |
| App shell and renderer (WP3) | Navigation, theme and Cratis Components renderer integration. |
| Addon, packaging, CI and docs (WP4) | Addon source, packager, Linux workflow and format documentation. Live Forever client compatibility is unverified. |
| Account and character screens (WP5) | Today, roster, detail, import and Settings screens. |

## Baseline versions

| Tool or dependency | Version |
| --- | --- |
| Cratis / Arc EF integration | 25.20.1 |
| Chronicle Aspire / testing packages | 19.210.0 / 19.208.0 |
| Cratis CLI / templates | 3.167.0 / 1.9.2 |
| Target framework / local SDK | `net11.0` / `11.0.100` |
| CI Node.js | 24 with the Yarn version in `ForeverAtlas/package.json` |

## Verification results

**Current combined integration is unverified.** The following checks remain outstanding for this revision:

- Release build, generated proxy drift check, executable specs, frontend build and lint.
- Addon package, archive contents, checksum, Lua syntax and workflow lint.
- Aspire startup with Docker. Prove demo load, manual fixture preview and confirm, duplicate import without new events, and persistence across a restart.
- Verify observed/unknown section behavior, live Chronicle-backed queries and the SQLite read-model layout during the manual run.

## Blockers and next slice

Verify the placeholder TOC interface number and guarded API behavior in a live Forever client; test a consented export without committing real player data. Windows CI is deferred. CurseForge publication is out of scope for this branch and requires approval and confirmed game-version metadata.

Implementation has continued across the later tracks below. Their presence in the integration branch is not evidence of a passing combined build or a releasable alpha.

### Track D — in-game addon

The standalone addon source now includes guarded own-character observations, a bounded v1 extension, manual farm sessions, in-game views, coexistence-aware tooltips and a scoped data-only advice reader. The shipped advice file is empty. Today can display the Connector's scoped item recommendations after a manual write and reload; this does not provide guide steps, tooltip prices or a delivery receipt. CurseForge metadata and release instructions are staged only. The Interface, API/event variants, tooltip behavior, performance and addon-manager update loop still require live Forever verification.

The [cached Agenda export](integrations/addon-agenda-v1.md) adds a per-character app download, guarded Connector write, and addon tab with the recorded times and provenance. It excludes guessed resets. The login count is opt-in. Build and live-client verification are pending.

The [cached Shopping export](integrations/addon-shopping-v1.md) adds the in-game handoff for Workshop's B-316 shopping list. Export a character or workspace plan, write it with Connector, and reload manually. The Shopping tab shows what remains after net gains in the current character's bags; it never queries or buys from the auction house. Catalog data is still fixture-based. Build, packaging and live Forever verification are pending.

The [cached Raid prep export](integrations/addon-raidprep-v1.md) adds the Agenda-page download, guarded Connector write and an in-game checklist for one character. The tab displays live item shortages when the client can count them and shows manual check states read-only. The six-hour cache uses existing assignments and observations; no new game data is inferred. Build, packaging and live Forever verification are pending.

Atlas hub summarizes the Agenda, Shopping, Raid prep and Sell caches (including age and expiry for matching caches) and the last local SavedVariables export generation. A toggleable, draggable minimap launcher opens the hub or Settings, using LibDataBroker and LibDBIcon when both are already available and the built-in button otherwise. The existing item tooltip hook shows bounded, configurable raid prep and shopping needs plus Keep/Post/Vendor actions from current caches; hover with Shift to expand raid prep needs. The [Sell export](integrations/addon-sell-v1.md) writes schema 2 with compact Keep reasons and Post/Vendor reason codes; the Connector and addon can still read schema 1. Live Forever behavior is unverified.

The opt-in merchant Sell helper displays live Vendor and Keep bag matches from a valid, character-matched Sell export (no fixture values). It shows cached per-unit Vendor values and highlights a slot for manual inspection; it cannot transact. Keep takes precedence when cache actions disagree, since the export has no slot identity. Atlas hub now also reports Route cache status, age and expiry. Merchant events, bag slot highlighting and legacy API fallbacks still need live Forever verification.

Classic talent snapshots flow from the [addon SavedVariables export](integrations/addon-savedvariables-v1.md) to the character hub and data coverage matrix. Unknown points stay unknown and ranks are never inferred. Build, import, and live-client verification are pending.

### Observed item catalog

The [item-info section](integrations/addon-savedvariables-v1.md#observed-item-information-section-version-2) captures bounded `GetItemInfo` results for item IDs already exported by the addon. Account imports retain the newest observation per item ID in the workspace. Inventory, Farming bag gains, Raid prep and Market ID-only labels can use the observed name and quality colour; missing names fall back to `Item #id` where no other label is available. Synthetic fixtures and profession recipes are unchanged. Client API behavior, import/replay and generated proxies have not been verified. Vendor sell copper is retained as metadata only; a distinct workspace-scoped vendor-floor quote would need a pricing contract that does not treat it as a market ask or reference price.

### Workspace lifecycle audit

- **Deletion:** Workspace-keyed models use the workspace tombstone event; character- and batch-keyed models share their indexed stream removals (including third-party import receipts and observations). Deletion now also removes remaining instance tracking, reminders/timers, planning and activity rows, watchlist and dismissals, portfolio/ledger and reconciliation, reserves, raid plans, stat weights, farm sessions, backtests, corrections and advisor state. Existing indexes cover saved production plans, item info and fired alerts; market prices, provider health, price baskets and published content are shared, not workspace data. Deletion does not erase Chronicle history or backfill cleanups for workspaces already deleted. Child IDs discovered from projections can lag writes that are not indexed on the workspace stream; not all independent slice commands are coordinated with the tombstone.
- **Portable snapshot:** The workspace download now wraps canonical v1 payloads in a v2 envelope and includes the latest item catalog rows in bounded catalog pages. The browser still accepts v1 envelopes and standalone v1 payloads; demo envelopes remain non-importable. Import remains a preview/confirm per page, with a 64-page and 16 MiB upload limit; downloads over those limits require the offline backup instead. This is not a complete workspace backup: re-import original addon or third-party files for observed recipes, imported instance entries, mail and auction observations/invoices, lockouts, talents, build/provenance, quests, reputation, attunements, All The Things, GatherMate and Journalator. Original import history and overwritten observations are not reconstructed from the portable file.
- **Full backup only:** User-entered state has no canonical restore contract for preserving references or histories. This includes alert history and dismissals, watch thresholds, sell preferences/keep-lists and inventory reserves, availability policy, saved production/session plans, raid prep and goals, manual instance logs and cap settings, other agenda/planning/progression preferences, stat weights and gear goals, portfolio/ledger/reconciliation and farm sessions, corrections, backtests and advisor state. Use the [offline volume backup](operations/backup-restore.md) for this state; credentials and host configuration are never in portable JSON.
- **Demo isolation:** Sell stock and portable roster exports match character and workspace demo flags. The demo watchlist inbox uses fixture evidence only; the browser notification and persisted history paths already excluded demos and the notification source excludes fixture prices. Deletion replay, old/new portable restore (including proxy serialization), and mixed demo/real behavior are not runtime-verified.

## Track A — Market (M2)

The original Market slice built in an earlier integration round. Subsequent changes, including the alert inbox and the Forecasting adapter, have not been built or run.

Implemented (ADR 0010–0012, `docs/architecture/market-event-model.md`):

- Provider abstraction, registry and source policy; classified failures; validation of provider rows.
- Offline fixture provider: 57 synthetic items, two houses in the `EU` / `Demo` ruleset (`eu/demo/alliance`, `eu/demo/horde`), eight days of two-hourly snapshots, ask book on the latest snapshot. **All fixture prices are invented** and labelled as fixture on every screen.
- AuctionHouse.tk.gg adapter skeleton, disabled by configuration. Its response shapes are assumptions and its terms are unreviewed; it has never been called.
- Events for observations and refresh outcomes; reducers for current price, price history and source health.
- `/market`: screener (all, watchlist, materials, consumables, gear, recipes; search; filters; sorting; freshness and confidence chips), a Portfolio tab and a Sources tab (health, registry and policy).
- `/market/items/:itemId`: current price, SVG history chart with open gaps, depth, provider coverage, watch toggle and alert threshold.
- Watchlist commands and manual trade recording with weighted-average cost basis; realized and unrealized kept apart.
- **Trading P&L** on Portfolio groups counted auction sales by item and market over 7/30/90 browser-local dates, with CSV export. It shows gross and recorded cut/returned deposit separately from net mail proceeds. Counted manual buys and won invoices can supply weighted-average cost; unknown quantities or insufficient basis leave cost and margin unknown. The existing sale importer accepts only invoices with both cut and returned deposit; no fee is estimated. Retained listings past their scheduled end are hints, not confirmed expirations or a sell-through rate. Current unrealized marks still use manual holdings, with fixture reference prices labelled. No new events; auction item IDs on older ledger projections may need reducer replay. Build, proxies and live import/UI behavior are unverified.
- `IItemPriceLookup` registered in DI, backed by the current price read model.
- **Vendor floor** is NPC sell copper per unit from the latest [observed item catalog](decisions/0108-e-observed-item-catalog.md) row in the selected workspace, with the row's observation time. It never substitutes for an auction ask/reference or for recorded proceeds. Server consumers (including Sell or keep) can inject `ForeverAtlas.Economy.Pricing.IVendorPriceLookup` and call `GetQuotes(workspaceId, itemIds)`; missing entries mean unknown, while observed zero is retained. The live item query is `VendorFloorForItem`; Market Sources lists observed floors and the item page shows its own floor independently of auction data. Workshop uses the floor for output and disposal valuation; its screen uses explicitly labelled synthetic sell prices only in demo workspaces. The legacy comparison used by Today remains synthetic. Production previews and saved plan pages show a current floor for the planned quantity, not part of the saved snapshot. Farming and Ledger show a separate minimum for priced, recorded unsold loot, with unpriced lines excluded and counted; realized cash and reference estimates are unchanged. No new events or migrations. See [ADR 0111](decisions/0111-e-vendor-floor.md). Build, proxy generation and runtime behavior are unverified.
- **My auctions** lists potentially active imported stacks and compares unit buyouts with the latest retained minimum ask in each listing's matching region, ruleset and house. Both observations must be no more than four hours old; inferred and fixture asks never drive comparisons. The minimum ask may be the user's own. Manual relist suggestions and copy/download TSV use a browser setting per workspace (default: 1 copper below the minimum unit ask, with a 1 copper floor). No new events or automatic posting. Not built or run.

- **Sell or keep** classifies observed workspace stacks (optional character filter) using the shared bags/bank/counted-mail rule. Saved production plans, raid prep, reserves and a workspace keep-list protect stock. Prices, confidence, freshness, fees and reasons are visible; estimated proceeds with evidence and stacks with unknown proceeds are separate. Vendor values and auction fees require player-entered evidence; fixture quotes are excluded by default. The filtered table exports CSV. A separate [private addon cache](integrations/addon-sell-v1.md) supplies Keep/Post/Vendor advice with live bag presence and no automation. See [ADR 0107](decisions/0107-market-sell-evidence.md). Build, proxy generation, Connector packaging and live addon behavior are unverified.

The local alert inbox supports acknowledgement and snooze. Forecasting can read retained asking prices, not sales. Gaps: no verified live market source, refresh scheduler, rate limiting or retry, large-market paging, separate analytics database, or automatic screener market selection per character.

Settings → Browser notifications provides opt-in per browser and workspace, with separate switches for Agenda, Market alerts and Undercuts. The app watches while a tab is open, on any page, and skips demo and fixture data. Market notifications start after the initial read: new triggered alerts across real markets and listings that become undercut on a fresh comparison, at most once per listing and ask snapshot. Browser delivery and generated proxy compatibility are unverified.

### Local addon price snapshots (B-325)

Settings previews player-selected files for [Auctioneer Classic Era v1.15.9.2](integrations/auctioneer.md) and [Auction House DataBase WoW Forever v2.8.3](integrations/auction-house-database.md). After explicit version and market confirmation, the adapters record dated asks under their own provider and schema labels via the existing pricing contract. Other Auctioneer builds are unsupported. [ADR 0114](decisions/0114-local-addon-price-sources.md) records the source pins and why TradeSkillMaster is blocked: permission and provenance for local output are unclear, and the desktop/API terms could not be verified. No polling or raw file retention. Schemas were reviewed from source; no build, tests, player-file validation or runtime check. The two Arc command proxies still need generation.

### Price source comparison and workspace order

Market item detail compares retained asks and dated references by source, including provenance, age, confidence and a warning for real minimum asks more than 20% apart. Workspace own listings and vendor sell values are separate evidence. Market Sources shows item counts and observation date bounds, and lets a workspace opt in to first-fresh-provider selection for Workshop and skill paths. The previous implicit lookup remains the default; fixtures must be explicitly ranked in custom mode. Deleting a workspace removes its settings, not the shared market feed. See [ADR 0118](decisions/0118-market-price-source-preferences.md) for the exact default and scope. Builds, tests, generated proxies and replay against existing data are pending.

### Alert history (`/alerts`)

Alert history records Agenda, Market and Undercut browser alerts after the browser accepts them for delivery. Existing dedupe keys are scoped to the workspace and category; repeated records do not replace the original. The newest-first list filters by kind, character and acknowledgement. Acknowledging an entry does not change its source or future notifications. Workspace deletion removes the history from reads using the same removal events as other workspace data; it is not physical event-store erasure.

There is no backfill, server-side delivery or offline write queue. An alert can be displayed but not saved if the app cannot complete the write. Demo and fixture notifications are not recorded. The normal build still needs to generate the new command and query proxies; browser delivery, persistence and workspace removal have not been run or tested.

## Track C: Farming, Agenda and Ledger (M4)

**Addon import follow-up not built or run.** The Farming panel uses the Arc command contracts. The normal backend build still needs to generate the `PreviewingAddon.ts` and `ImportingAddon.ts` proxies before the frontend build; neither proxy was written by hand.

What is implemented:

- **Farming** (`/farming`): session journal with start, pause, resume, end, loot, raw gold, costs, sales, notes and repricing; logging a finished session with deduplication; realized and provisional value kept apart; gold per hour on active time; route ranking that blends the catalog benchmark with measured sessions and shows confidence. The [addon import panel](integrations/farm-session-import.md) previews completed sessions, confirms one at a time, and shows accepted imports in the live journal. ADR 0030, 0031.
- **Personal loot log** (`/farming/loot-log`): the addon captures a bounded, opt-out log of visible loot windows. Settings imports workspace-scoped records once, with provenance. Farming shows filtered history and observed items by map; shopping lists, raid-prep shortages and item details can show personal sources and rates. No fixture drop table or third-party data. Rates omit incomplete captures and cannot count unobserved kills or opens. [ADR 0113](decisions/0113-personal-loot-observations.md). Not built, tested or verified in a live client.
- **Drop attempts** (`/farming/drop-attempts`): pick items you are hunting and count attempts from your own imported or hand-logged instance entries, ended farm sessions on a route or area, or attempts added by hand. Shows attempts per character and account, a timeline, and the chance of having seen the item by now (`1 − (1 − p)^n`) only when you enter your own estimate; without one the chance stays unknown. No drop rates are shipped. A target is marked obtained by hand or when the loot log shows the item, which is labelled as visible loot rather than a pickup and can be reopened. Included in the workspace export (`dropTargets`, not re-imported) and in workspace deletion; Today shows an optional hint for open targets. No demo fixture: sample farm sessions never count. Gaps: unrecorded runs and entries without an instance name are not counted, each character is counted from its fullest instance source only, no cap on targets, no addon support. [ADR 0119](decisions/0119-drop-attempt-targets.md). Not built, tested or verified; proxies are not generated yet.
- **B-317 farm-session adapters**: LootAppraiser Reloaded v2 history imports as source-labelled, deduplicated journal entries. Addon estimates per active hour appear separately in the notes; cash, owned loot and Atlas character links are not inferred. Gathering and Kiwi Farm are blocked because their pinned SavedVariables do not retain individual finished sessions. Settings shows the adapter coverage and blockers; see [ADR 0035](decisions/0035-c-pinned-farm-session-imports.md) for source pins and fields. Not built or tested.
- **GatherMate2 zone ranking (B-319):** Farming accepts the base SavedVariables file pinned to [GatherMate2 1.52.7](integrations/gathermate2.md). Reimporting identical node data is a no-op. The live ranking uses recorded node counts by map ID and node type ID, filtered by recorded character professions when available; it is separate from the synthetic route estimates. [ADR 0102](decisions/0102-gathermate2-node-snapshot-and-zone-ranking.md). No connector sync, live Forever check or build; Arc proxies need generation.
- **TomTom waypoint export (B-212):** Farming uses the latest GatherMate2 import to preview a nearest-neighbour route from a selected map, node types and starting node. Copy bounded `/way` chunks or download the ordered text. [TomTom syntax and licence](integrations/tomtom.md) are source-verified at v4.5.0-release; see [ADR 0115](decisions/0115-tomtom-waypoint-export.md). Manual route coordinates are not supported. Arc proxy generation, build and live Forever verification are pending.
- **Cached route handoff:** [Send to addon](integrations/addon-route-v1.md) downloads up to 300 ordered waypoints for the guarded `write-route` Connector command. The 24-hour Route cache can be viewed without TomTom; a click adds temporary pins only when TomTom is loaded, and Clear tracks only pins created by Atlas. The API is source-verified at v4.5.0-release; build, packaging and live Forever validation are pending.
- **LootAppraiser finality fix blocked at the pin**: manual saves and resets write identical history fields, with no persisted completion marker ([ADR 0035](decisions/0035-c-pinned-farm-session-imports.md#finality-is-blocked-at-the-lootappraiser-pin)). First accepted snapshot still wins. Finish the session in the addon and let it write the file before importing.
- **Agenda** (`/agenda`): manual cooldowns and lockouts per character with ready / inferred / not ready / unknown / stale states, shared cooldown groups, reminders with snooze and complete, regional resets, grouping by time or character. The timeline also shows cooldown groups recorded in Professions, with their provenance; only an explicit shared group can suppress a duplicate Agenda timer. [ADR 0032](decisions/0032-agenda-timers-status-on-read-and-unverified-resets.md).
- **Ledger** (`/ledger`): manual realized cash flows with categories and void, farm session cash included, account and per-character totals, unsold loot estimate shown apart. ADR 0033.
- **Recap** (`/recap`, unverified): read-only retrospective for the last seven local dates or a selected ISO week, with Markdown clipboard export. Includes realized ledger cash, completed farm sessions, AutoBiographer moments and quest turn-ins, retained gold observations, recorded browser alerts, manual profession timer records and account imports. The alert block uses firing time, including acknowledged alerts. Missing history is explicit: the sources do not preserve a full gold comparison, overall quest completion delta or cooldown-use history.

What is fixture or placeholder data:

- Reference prices (`ReferencePriceTable`) and the loot picker are synthetic. Imported addon bag gains can show observed item names (falling back to item ID) and are not priced.
- The route catalog and its benchmarks (`FarmRouteCatalog`) are synthetic.
- The regional reset schedule (`ResetScheduleFixture`) is an unverified placeholder for US and EU and is flagged "verify" in the UI.

Gaps:

- No specs for these modules.
- No bulk or automatic addon session import. The workspace must already contain the character's account observations.
- No automatic cooldown import; Agenda reads manual entries from Agenda and recorded cooldowns from Professions.
- Ledger reconciliation (A16): suggested duplicate pairs across manual entries, farm-session cash and Market manual trades (same direction and amount, compatible character, within 48 hours). The user links a pair (choosing the counted line) or dismisses it; nothing merges automatically. Lines can be marked as internal transfers between owned characters and leave income and expense totals. Two specs were added but not run.
- Auction invoices: while the mailbox is open the addon logs auction-house sale and purchase invoices (`auctionMail`, at most 100, no counterparty, sender or subject). They import once per character and record as ledger lines from auction mail: a sale is the cash the mail delivers (price plus returned deposit minus cut), a purchase is the price. Pending sale notices are listed but not totalled, and suggested duplicates of manual entries go to reconciliation. Posting deposits, expired or cancelled auctions and the exact sale time are not observed. Not verified in a live client.
- No reconciliation of the ledger against observed gold.
- Reminders do not notify outside the open page.
- Instance entries and lockouts (B-314): Agenda retains manual logs and existing observed lockouts. The Forever Atlas addon now exports a versioned party/raid entry log; Agenda estimates instances in the past hour and the next slot per imported source account. The configurable default is 10 per account, **unverified**, based on the Alts Forever README. Read-only SavedVariables upload supports entries and lockouts from source-pinned [Nova Instance Tracker](integrations/nova-instance-tracker.md) and [Alts Forever](integrations/alts-forever.md), and lockouts only from [AltStable](integrations/altstable.md). No live-client verification; the build must generate the Arc query and refreshed import proxies. See [ADR 0103](decisions/0103-instance-entry-import-and-estimates.md) for evidence and limitations.
- `/agenda/week` shows seven local days in a chosen IANA time zone, combining timers, reminders, regional resets (still unverified placeholders) and raid plans from their owning features. It can download the week as an `.ics` snapshot; no sync.
- Addon compatibility center (B-312): the connector `addons` command scans an approved AddOns folder for TOC metadata (title, version, author, Interface, declared SavedVariables) and SavedVariables file timestamps and sizes, never file contents. It sends no paths and no realm or character names, and reports accounts as "Account N". The scan has hard limits and marks the report truncated when it hits one. The app sanitizes the report again and judges it against `Addons:TargetInterface` (16001). Settings > Addons shows Interface match, data age, catalog category, overlap, adapter status and recommendations. The preferred Forever TOC suffix is unverified. Not compiled; proxies need generation.

- Mail expiry reminders (B-324): the addon `mail` section may carry up to 100 `mails` rows (attachment count, `expiresAt` from days left, money, COD), never sender or subject, and omits the list when any header read fails. Agenda, its week view and the browser notification source share one item composition (`useAgendaItems`), so mail, gold goal deadlines and repair needs notify alike. Agenda shows each character's earliest expiry as "Mail expires", with the observation time and COD. It is stale after 3 days or once the expiry passes, and also appears on `/agenda/week`. Browser notifications are opt-in through the button in Settings and stored per browser and workspace. What happens to returned mail on Forever is unverified. Not compiled; proxies need generation.

- Auctionator prices (B-311): a user-chosen Auctionator SavedVariables file is previewed, then imported as aged asking-price snapshots (item id and minimum ask only) through the existing market validation and events. The format detector is labelled `unverified-0`. Rejected rows and skipped keys are counted. The user maps each realm key to region, ruleset and house, and nothing is inferred from the key. When scan days cannot be dated reliably, the file time is used and marked `inferred`, never fresh, and never alerts. Not compiled; two command proxies need generation.

- Journalator Ledger import (B-102, partial): Settings previews and maps uncompressed legacy `JOURNALATOR_LOGS` v1 from a user-selected file. The Ledger shows attributed sale and purchase cash or evidence; Atlas auction mail takes precedence on overlap. Postings and failures are evidence only. Current archives, vendor/mail/loot data and Auction P&L/sell-through are not imported. See [Journalator](integrations/journalator.md). Source schema verified; not built or run.

- AutoBiographer journey import (B-323): a user-chosen AutoBiographer SavedVariables file is previewed, then imported into a per-character timeline of level-ups, deaths, first zone and subzone visits, quest turn-ins and boss kills. Event kinds were checked against pinned upstream source commit 527bee0. Other kinds are skipped and counted. Re-importing is idempotent because each moment has a key from its content hash and occurrence index. Players and pets are never named, and the addon's player GUID is stored only as a hash. Upstream has no licence, so the parser is our own and copies no code. Not compiled; proxies need generation.
### Gold goals

**Not built or run.** `/ledger` has a Gold goals panel (code under `ForeverAtlas/Goals/Gold/`, [ADR 0034](decisions/0034-gold-goals-composed-on-read.md)). A goal is a player-entered target for all characters or one, with an optional deadline, a pace window (1–90 days) and an optional daily play time. Progress uses the gold last observed by imports; missing observations make the sum a lower bound, and a scope with no observations stays unknown. Pace is the counted, non-sample ledger net over the window. The projected date and needed gold per day or hour are arithmetic, not a forecast. `GoldGoalBook` is keyed by workspace, where `GoldGoalSet` and `GoldGoalClosed` are appended.

- `/ledger` shows a history table per character from `GoldHistoryInWorkspace`. `CharacterGoldHistory` is keyed by the character event source where imports append `CurrencyObserved`. It keeps the latest dated value per UTC day and the 30 most recent days with values.
- The goal panel separately shows the median realized hourly rate of ended, non-sample farm sessions in the goal's scope and pace window. It estimates active farming hours to the target where possible and never adds the rate to ledger pace.
- `/agenda` and `/agenda/week` show tracked deadlines as on track, behind or unknown using ledger-based goal progress. Gold goal deadlines within 24 hours also notify through the Agenda browser notification category.
- Today gives a small ranking boost to eligible positive-return activities in scope of a future goal that is behind, when gold has been observed for every character in that scope. The advisor's existing gold weight controls the boost.

The TypeScript proxies under `Goals/Gold/` are hand-written stand-ins to be replaced by generation. Proxy generation, import replay and the new screens and ranking are unverified; no specs were added.

- Diagnostics (`/settings/diagnostics`): health checks and a redacted support bundle, previewed before saving; the saved file is exactly the previewed bytes. Both endpoints accept only direct loopback requests with no forwarding headers. Bundle creation is a same-origin POST that records `DiagnosticsBundleCreated` server-side; if recording fails, the bundle is still returned and marked unrecorded. Redaction allowlists import sources and versions, bounds input, uses non-backtracking patterns, masks on timeout, and makes a final pass over the serialized bundle. That pass covers account and home paths, URL queries, connection-string tails, and known character names and aliases (up to 2,000 per projection; beyond that, free text is suppressed). Reviewed twice (sol-reviewer, then reviewer on the fix). Compose bridge ingress is unverified. Not compiled or run.

## M8: content intelligence and forecasting (track G)

Design: `docs/design/milestones/m8-content-forecasting.md`. ADR: `docs/decisions/0070-forecasting-price-source-decoupling.md`. Not built or run in this track; the parent integration build is the first compile.

**Implemented (unverified):**
- Content backend: announcements, facts with propose/verify/reject, release reschedule/cancel, audit trail, live timeline, impact graph on read, fixture loader.
- Forecasting backend: baseline models, forecast view per series and horizon (q10/q50/q90, confidence reasons, withheld reason, naive comparison), walk-forward `RequestBacktest` with live `BacktestRun` list.
- `/content` page with Timeline (filters, fact panel with audit, review actions, impact), Forecasts (SVG band chart, model table) and Backtests tabs.
- Forecasts and backtests can explicitly select retained Market (M2) minimum asks, not sales. One series selects exactly one region, ruleset, house, provider and item. The views show the source; missing asks and empty or short history do not fall back to synthetic prices. This only reads stored data and does not enable or refresh a provider.

**Demo/fixture:** the standalone `Fixture market` remains selectable with no Market load. Market's `Offline fixture (synthetic)` is a separate selectable source once loaded and stays labelled as fixture. Forecast content markers are only enabled for the standalone fixture series; Market prices do not yet have a scoped, verified join to content facts.

**Gaps:** Market history keeps up to 1,500 points per market item and collapses overlapping provider observations at the same instant; Forecasting cannot recover dropped points. Backtests use observation time, not point-in-time ingestion or revision history. The series picker enumerates retained histories and is not paginated. Third-party provider ingestion is unchanged; the `AuctionHouse.tk.gg` adapter remains disabled by default and per-item provider history is not implemented. Compilation and proxy verification are pending; no specs were added or run. Audit action is shown as a number; reviewer name is a fixed local label; no cancel for backtests; backtests run within the request.

**Later additions (unverified):** workspace search across existing read models; an unsaved investment what-if on the Market item page. It shows the source and age of the latest scoped ask and compares user-entered downside, base and upside exits after expenses and fees. It does not model market depth or sale likelihood and does not affect Today. Knowledge corrections (`/content/review`): workspace-scoped proposals against fixture catalog rows with link or observation evidence, manual accept/reject with reasons and audit. Accepted values show beside the original; no catalog or feature recomputes from them yet. Fixed-basket price index (`/market/index`): app-wide versioned baskets of up to 20 weighted items, base period of at most 31 days set to 100, daily median asks for up to 90 days, explicit missing-data policy and coverage per point; asks, not sales.
## Track B: Inventory, Professions and Workshop (M3)

Branch `track/workshop`. **Not built, not run and not specified yet**: written to the "no builds" rule of the parallel tracks. The React screens are written against the proxy names the generator will produce; expect compile fixes at integration.

What is implemented:

- **Inventory** (`/inventory`): holdings per character and location with known, stale and unknown states; bags, bank, equipped and mail views; account totals with lower-bound marking; currency per character; observation state per location; reserve and earmark per item (`SetItemReserve`).
- **Professions** (`/professions`): matrix of imported and manual skills; catalog recipes with skill-up colour and assumed chance; mark a recipe known; record a cooldown; record a profession manually; skill path optimizer v1 with segments, materials, candidates, assumptions and gaps.
- **Workshop** (`/workshop`): craft or buy per recipe with reagents and who can craft; production plan with craft steps, transfers, shopping list, blockers and assumptions; shared cooldown choice; vendor, auction or disenchant comparison. Save a named plan for the selected workspace and reopen it from **Saved plans**. Detail shows manual checklist progress, blockers recorded at snapshot time and current bags/bank observations on purchase and reagent rows. Preview the diff before replacing the snapshot; replacement clears manual checks. Plans can be renamed or archived.
- **Demo**: `LoadWorkshopDemo` creates a "Workshop demo" workspace with four synthetic characters, one manual profession, one reserve and one waiting cooldown. It is also offered from Settings and from each empty screen.

**Observed recipes (B-318, unverified):** Opening your own Classic Trade Skill or Craft window records partial recipe books with rank, quantity, reagents, difficulty and cooldown expiry when exposed. Imported recipes form a workspace union with character/time provenance and positive per-character knowledge. Professions and Workshop label observed and synthetic recipes and prefer unambiguous observations (ADR 0104). Production estimates use the observed minimum yield and refuse missing recipe details; skill paths still require fixture skill-up thresholds. No item-name catalog, inferred cooldown duration or shared cooldown group was added. Build, generated proxies and in-client API behavior have not been verified.

What is demo or fixture data:

- Synthetic fallback recipes, vendor prices, skill-up thresholds, cooldown lengths and disenchant rates come from `SyntheticCatalog` (`synthetic-fixture-v1`), invented and labelled (ADR 0023).
- The skill-up chance between yellow and grey is an assumed linear model (ADR 0025).
- No market source is registered on this branch, so auction prices are unknown and every cost is vendor-based (ADR 0024).

Known gaps:

- Availability of non-bag stock follows one per-workspace policy (ADR 0027, set in Inventory; removed with the workspace on deletion; also used by raid prep readiness). By default a fresh, non-COD mailbox snapshot counts as available to its own character ("in mailbox (snapshot)") in Workshop, comparison, shopping list, Inventory totals and Today, never to other characters without a transfer step. Own auction listings are never available; an optional toggle shows unsold listings as a separate lower-confidence recoverable quantity in Inventory totals that no plan uses. COD is judged per character (any COD row excludes its mail); mail expiry is not considered. Older snapshots without mail or auction sections leave them unknown. Auction escrow, sold-auction proceeds, account and guild storage are not observed. Not built, not run: written to the no-builds rule.
- In Inventory, select an item, a recipient and 1–10,000 additional copies to plan a manual move. The planner sets the full reserve aside once from fresh bag/bank stock on other characters with matching account alias, faction, region and ruleset. Stale, unknown-age and scope-blocked sources are shown but not allocated. Shortage is against observed stock, not proof that no more copies exist. At most 50 source locations are shown; the shortage includes all matching sources.
- Matching scope is a prerequisite, not permission: per-copy binding, recipient restrictions, realm/mail eligibility, travel time, delivery delay and postage are not verified. No stack splitting, sending, or market depth on the item detail.
- Specializations, trainers and recipe acquisition sources are not modelled; cooldowns can be recorded by hand or imported when the addon observes an expiry.
- Skill path: owned stock, reserves and market depth do not constrain the route; net and gross objectives only.
- Reserves are per workspace/item only; they do not allocate stock to saved plans, characters or goals. Holdings hints are observations, not proof of completion or stock allocation.
- Computed and saved shopping lists export as text, CSV (max unit price only from an ask no more than 24 hours old at export time) or an Auctionator import string whose format is assumed and unverified for Forever. Names come from observed reagent text when available, otherwise item IDs on observed recipes or fixture labels on synthetic recipes; no purchase automation.
- No specs for the optimizer, costing, reserve rules or reducers.

Decisions: ADR 0020–0027. Saved plans were source-reviewed only; proxy generation, SQLite replay/deletion and the browser/export flow have not been verified.

### Secondary and class professions (B-211, unverified)

`/professions` has a **Secondary professions and class skills** panel: an account-wide matrix of who has Cooking, First Aid and Fishing, then per character the skill and maximum, trainer rank, and next training step. It is computed from the same imported and manual profession records as the matrix; there are no new events or stored read models. See [ADR 0120](decisions/0120-secondary-and-class-professions.md).

- Rank caps Apprentice 75, Journeyman 150, Expert 225, Artisan 300 are labelled "Classic Era rule, unverified on Forever". The rank comes from the reported maximum only; without it the rank and next step are unknown.
- Class skills (Lockpicking, Poisons) appear only when a source or manual entry reported that key. They show skill and maximum only.
- Today can suggest "Train <rank> <skill>" (kind `profession-training`) when a currently known skill is within 10 points of its cap. Trainer, cost and requirements are an unknown prerequisite.
- Gaps: the addon reports a skill only from its own Trade Skill or Craft window, so it never reports Fishing or Lockpicking; record them manually. Names are matched in English only. BagSync professions are not read. Which skills Alts Forever includes is not verified. No trainer, cost, requirement or recipe data. The demo fixtures have no secondary profession. Not built or tested.

## Track E — M1 connector and setup

Implemented the Alts Forever SavedVariables adapter against [pinned public source](integrations/alts-forever.md), synthetic Lua fixture, detected-format preview, and [local companion](integrations/connector.md). The setup wizard is at `/welcome`; Settings shows source history, unknown character mappings, canonical download and confirmed workspace removal. Remote pairing is disabled. Removal is not historic event erasure; see [ADR 0050](decisions/0050-e-connector-and-workspace-retention.md). No build, tests, client check or app run on this track; verify proxies, import/deletion replay, CLI pairing/watcher/permissions and browser flows during integration.
### Syndicator inventory import (B-313)

A user-chosen `Syndicator.lua` is previewed, then imported in Settings ([integration notes](integrations/syndicator.md)). The layout (`SYNDICATOR_DATA` Version 2, also accepting 1) was read from the published Syndicator release 294 package, because the GitHub repository is not reachable; the licence is All Rights Reserved, so the parser is our own and copies no code. Bags, bank, mail, own auctions and money go through the existing `InventorySectionObserved`, `AuctionListingsObserved` and `CurrencyObserved` events onto characters the workspace already has. The importer confirms which character each Syndicator character is; a single same-name character is only pre-selected. Syndicator stores no observation time, so its sections are partial and undated: the existing section merge lets them fill a container nothing is known about, and never replace a dated observation. Section events now carry an optional `Source` (`syndicator`, `forever-atlas-addon`, `alts-forever`; null on older events) and the inventory read models keep it per container; `SectionProvenanceMerge` lets an undated observation replace an undated one only from the same source, so a newer Syndicator import refreshes Syndicator data. Inventory, the character page and data coverage show the source. `CurrencyObserved` carries an optional list of named currencies (id, name when provided, quantity), imported from Syndicator (ids and quantities only; it stores no names) and shown in the Inventory currency view; the addon's currency section is exported but not yet read by the normalizer. Guild bank, account-wide bank and equipped items are skipped and counted; guild names and item links are not read. The connector's `discover` lists the file and addon version but does not sync it. BagSync is not started. Not compiled, no specs run; the page imports proxies that the next build generates.

### BagSync inventory import (B-313)

A user-chosen `BagSync.lua` is previewed, then imported in Settings ([integration notes](integrations/bagsync.md)). The layout (`BagSyncDB`, database generation `forceDBReset§ = 3`) was read from the public repository at commit `f9c72bc7c6c19ff7bd40258b04c1bfbcbeed0c0c` (v20.52); the licence is All Rights Reserved, so the parser is our own and copies no code. Bags, bank, mail, own auctions, money and named currencies go through the existing `InventorySectionObserved`, `AuctionListingsObserved` and `CurrencyObserved` events with `Source = "bagsync"` onto characters the workspace already has; the importer confirms each character, and a single same-name character is only pre-selected. BagSync's realm label ("Forever PvE" and similar) is shown, never used as a ruleset. Only own auctions are dated, by BagSync's stored `auction.lastscan`; every other section is partial and undated, so it fills unknown containers and is refreshed only by a later BagSync import. Skipped and counted: equipment (BagSync stores no slot), equipped bags, reagent bank, void storage, guild banks, account-wide bank, battle pets. `discover` lists `BagSync.lua`; it is not a sync source. Fixture: `fixtures/savedvariables/BagSync.gen3.lua` (synthetic). **Not compiled, no specs run, no real BagSync file from a Forever client seen.**

BagSync now imports verified attachment expiry timestamps as undated `MailExpiriesObserved` events (no Agenda reminders without an observation time). Workshop shopping downloads now reuse the preview's optional crafter selection. Neither change has been built or tested.

### Altoholic Forever / DataStore inventory import

Settings previews `DataStore.lua` with any of the five supported module files. It shows blank- and named-realm records separately and requires explicit mapping to existing characters. Bags, character bank, mail attachments, own auctions, copper and currency IDs use the existing per-section events with `Source = "datastore"`; these partial, undated snapshots never replace dated data or undated data from a different source. Verified the layouts in the pinned upstream writers only; copied no addon code. Professions, recipes, reputation, quests and the other DataStore modules are not imported. No released package or live Forever files verified; not built, tested or run. See [integration notes](integrations/datastore.md) and [ADR 0117](decisions/0117-datastore-inventory-import.md).

## M9 — AI advisor and application MCP (track H)

Track implementation pending integration verification. Advisor chat stays off until a workspace provider is configured. It previews the selected observations for explicit consent, then returns an AI interpretation with deterministic evidence. Application MCP is independently opt-in, read-only by default and scoped to one workspace; see [local client setup](integrations/mcp.md). Tools read existing workspace projections; demo rows retain their demo flag. Later-module capabilities are listed as planned, not stubbed. Streaming, conversation persistence/export, MCP client management and automated trust-boundary coverage are deferred. No builds, tests or live provider/MCP calls were run on this track.

B-303 adds **Assistant proposals** in `/advisor`: separately opt in to local MCP proposals for one Agenda reminder or manual collection goal at a time. Approve the exact preview to run the existing command, reject it, or let it expire after 24 hours. See [ADR 0081](decisions/0081-h-mcp-write-proposals.md). Build, protocol, SQLite replay and approval behavior are unverified.
## M7 — Progression

**B-322 (blocked)**: The pinned AllTheThings addon code is MIT, but redistribution rights for the proposed item-source extract were not established. No dataset or lookup ships. See [ADR 0110](decisions/0110-att-item-source-licence.md).

**Not built, not tested, not verified.** Branch `track/progression` was written without running a build, specs, generated proxies or the UI. Treat it as unverified code.

**What exists (code under `ForeverAtlas/Progression/`):**

- A static, synthetic fixture catalog with provenance ([ADR 0060](decisions/0060-progression-fixture-catalog-and-scoring.md)) and a `CatalogStatus` read model. All catalog data is fixture data; none describes the real game.
- Gear: custom stat weight sets, target build selection/retirement, upgrade goals, gear plan, upgrade candidates and slot comparison (weighted-sum score, buckets, unknown stays null), and an acquisition graph.
- Quests and attunements: quest journal and log, manual completion, attunement progress and chains.
- Reputation goals and progress; leveling route with preferences, skip and defer; training needs.
- Raids: plans (create, reschedule, cancel), prep acknowledgement, readiness, content journal; hub overview. Selected plans download as a local `.ics` snapshot with UTC start times, stable event IDs and cancellation status. It does not sync later changes or include resets; calendar-client import is unverified.
- Raid prep (`/raid-prep`): workspace-defined item and manual templates, per-character assignments with optional raid-plan links, and readiness from the shared availability rule (ADR 0027): fresh bags/bank plus a fresh, non-COD mailbox for its own character when the workspace policy counts mail (labelled separately), auction listings never counted, stale or unknown observations flagged. Confirmed shortages can be copied as a Workshop-style list; no Workshop state is changed. Agenda/week shows linked prep counts and Today flags incomplete upcoming linked plans. Source only; not built or verified. See [ADR 0061](decisions/0061-raid-prep-assignments-and-observed-readiness.md).
- `ProgressionPage` with hub, gear, leveling, quests, reputation, raids and training tabs (unbuilt).
- Additive import: optional `quests`, `reputation` and `attunements` sections in the addon v1 normalizer, three observation events, and demo fixture data.

**Gaps:**

- No real catalog data or catalog store; no permitted data source chosen.
- The addon exports `quests` (visible log plus completed-quest history) and `reputation`. It does not export `attunements`: attunement quest IDs are unverified, and deriving attunements from completed quests needs a verified catalog. Not tried against a live Forever client.
- Scores omit set bonuses, enchants and gems, talents, caps, weapon skill, conditional effects and simulation.
- No specs recorded as run, no generated TypeScript proxy refresh, no UI check, no CodeScene result recorded here.
- Event and read-model storage layout on SQLite is unverified.

### Forever-only progression (B-321)

Source-only: the addon exports versioned partial Legacy points, Well Rested rank, character challenge completion, and positive library-book quest evidence. Import preview, character detail, Progression and Data Coverage expose these observations with their recorded source and freshness. Original-account Alts Forever points and rank are accepted without a capture time. New-in-Forever classification is blocked on a verified list cleared for redistribution ([ADR 0109](decisions/0109-forever-progression-observers.md)). Live client capture, compilation, generated proxies, specs, frontend, replay and addon packaging are unverified.

### Addon reputation and client build (B-315, B-326)

The addon exports partial, visible reputation standings, including rows without a faction ID. Progression lists those observations by standing without inferring identities or caps. Data coverage shows the observed client version, build date, Interface, realm, normalized realm, portal, project ID and raw Hardcore/season values when reported. Settings > Addons links to those observations. No probe result assigns a ruleset or flavor. Source only: compilation, generated proxies, replay, UI and live Forever, Classic Era and Anniversary APIs remain unverified.

### Quest observations and SavedVariables adapters (B-315)

The existing addon v1 quest export now records visible titles when available and separate observation times for the active log and completion history. Progression lists the per-character client data (including uncatalogued IDs), plus separate undated Questie flags and RestedXP leveling-tracker turn-ins from confirmed, idempotent imports in Settings. Coverage separates the active log and completed history. Guidelime is blocked: checklist and account-wide guide recordings do not establish per-character quest state. No attunement chains were named in the design; fixture chains remain fixture-only. See [ADR 0101](decisions/0101-quest-progress-and-savedvariables.md) for pins, licences and fields. No build, tests, replay or live-client checks were run.

### Track I — alpha delivery

Added single-machine Compose packaging, publish profiles, a local launcher, stopped-volume backup and isolated restore, opt-in app readiness, release workflow and [operator guides](operations/README.md). The static site is not deployed. Tag builds stage a draft prerelease; CurseForge is separate and off until authorized and verified. No build, app, release workflow, fresh install or restore drill was run for this track. Demo data remains synthetic. The package is a developer preview with public security, platform and live-client verification still outstanding.
## Track J: Today advisor (M5)

Today now uses observed NPC sell floors in Workshop advice and Skill Path recovery, with synthetic floors only in demo workspaces and fixture recipe/reagent assumptions still labelled. Live sell advice uses Sell or keep protections and groups known post/vendor estimates above 1g per character, item and outlet; auction estimates include recorded fees and possible lost deposits. Today also shows fresh weighted bag/bank upgrades (alt transfers require verification), separate rolling instance estimates for upcoming raid plans or dungeon/raid lockout times, ready imported recipe cooldowns, and unacknowledged alert counts. Rank/plan preferences and kind filters apply; the app's separate JSON and Markdown downloads include the ranked advice and its uncertainty labels across kinds. The item-only Connector/addon contract is unchanged. Forever progression remains observation-only: a Well Rested reading does not establish a next action. This integration has not been built or tested.

`/today` now composes Workshop, Professions, Agenda, Farming, Inventory, Ledger and Market data with the observed workspace summary. Includes editable goals, time and cash reserve, tri-state eligibility, deterministic ranking/frontier and session scheduling, explainable evidence and URL filters, duration overrides, bookmark/dismiss/snooze/manual completion and explicit regeneration. The previous generated plan is compared with the preview. Realized cash, estimated loot, fixture catalog values and synthetic farm benchmarks stay separate. For the connector JSON endpoint and key matching, see [ADR 0100](decisions/0100-j-today-ranking-and-export.md).

Candidates reached by a confirmed or rescheduled content fact (effective from 7 days ago to 14 days ahead) get an "Affected by content change" chip and an evidence entry with the source link. Tentative, rejected and cancelled facts are ignored, and forecasts are never read. Scores are unchanged; an opt-in planning preference (default off) orders affected candidates after unaffected ones within a tier. Only fixture impact relations exist.

Recorded evidence can explicitly link one compatible finished, non-sample farm session to a saved farming recommendation. It shows the original estimate separately from recorded cash and estimated loot; no ranking calibration or automatic attribution is performed. Historical provider payloads are not retained. Saved decisions have plan and recommendation permalinks; historical source payloads are not retained. Connector delivery receipts, imported addon advice status and the Settings panel need cross-track integration. No builds, specs, UI runs or accessibility checks on this worktree per track brief; validate generated proxies, replay and endpoint binding in the integration build.

## Track K — Collections and Guide (M10)

**B-320 (adapter only)**: Guide previews and imports the supported Era/Forever AllTheThings collection caches. It shows the latest accepted file per user-entered account alias, with character/account category counts, saved IDs, and observation time. The MIT pin and exact fields were verified from upstream source; live client files, persistence, the generated Arc proxies and the UI are not built or tested. Catalog evaluation remains open. See the [integration notes](integrations/allthethings.md) and [ADR 0105](decisions/0105-att-collection-observations.md).

`/guide` tracks workspace collection goals with manual acquisition, offers a labelled demo-only collectible source catalog, and plans shared runs against a single-session or seven-day time budget. The weekly plan uses user-selected dates and a time zone; each run is charged once and each goal is credited at most once. It fills days in order rather than optimizing the whole week.

Guide also shows positive mount journal observations from compatible addon snapshots, grouped by account alias and observing character. Journal IDs are not mapped to goal IDs, so manual progress and the planner are unchanged. Live Forever client support remains unverified. Reset, cooldown, lockout, and deadline data do not inform the planner. Verified catalog sources, multi-character scheduling, broader progression and profession coverage, localization, accessibility auditing, and community contributions remain open. Not compiled or run; new Arc proxies still need generation.

### Accessibility (M10)

`/settings/accessibility` stores per-workspace reduced motion (system/on/off), contrast (standard/high), text scale (100–200% in 25% steps) and time format. The theme applies them app-wide; with no workspace or no saved choice, the app follows the OS. The shell has a skip-to-content link and visible focus outlines. English is the only UI language; localization is not implemented. No screen-reader, keyboard or 200% zoom audit has been run.

## Character hub (`/characters/:id`)

The character page now composes compact sections from existing read models: Today recommendations, holdings (bags, bank, mail, auctions), professions and cooldowns, completed quests, observed lockouts, hand-logged instance entries, mail expiry and ledger cash flows, above the existing AutoBiographer journey. Each section shows its top few rows, an explicit "No data imported" or "Stale" (over 7 days) state, and a link to the owning page. Progression (`?character=<id>`), Today (`?character=<name>`), Agenda and Agenda week, Inventory, Professions and Ledger (`?character=<id>`, shared `Characters/Filter` select and removable chip) filter by character on the client; absent, they show everything. Workspace-wide parts stay unfiltered: inventory totals and reserves, ledger account totals and categories, week resets and raid plans, agenda instance tracker and regional resets. Sections read the workspace-wide queries and filter on the client; no backend query, event or proxy was added. Not built, run or accessibility-checked: the sections import proxies that the next build generates (for example `ObservedLockoutsInWorkspace`), and field names follow the C# records.

### Equipment audit

The character hub shows lowest observed durability, slots below the repair threshold, confirmed empty slots, and missing enchants only for selected slots with a known zero enchant ID. Available raw item levels and enchant IDs are shown per equipped slot. The threshold defaults to 25%; it and the enchant slot list are browser-local preferences for the workspace. Agenda and its week view surface a character's observed “Repair needed” without scheduling a date, marked stale after seven days. Audit inputs come from the extended `EquipmentObserved` import; older snapshots leave the extra fields unknown. Not built, tested or verified in the live Forever client.

### Observed gear upgrades

The character hub shows the top scored deltas and links to Progression → Upgrades. Create an empty workspace scale or edit an explicitly labelled example, then assign a scale to a character. The advisor compares base stat scores per slot against observed bags/bank and other characters’ equipped gear; other characters’ rows are marked “May be soulbound.” Slot and level must be known to compare a holding; missing stats, uncertain variants and unobserved equipment stay unknown. The detailed view shows holding and stat observation ages. Addon item catalog v3 carries client stat tokens and available armor, and still imports v2. The demo includes synthetic vest and robe observations. This is not a class, proficiency, trade, enchant, set-bonus or whole-loadout check. No build, tests or live Forever verification yet. See [ADR 0112](decisions/0112-observed-gear-upgrade-advisor.md).

### Gear sets (ItemRack, Outfitter)

Progression → Gear shows a read-only Gear sets panel for the selected character and imports that character's `ItemRack.lua` or `Outfitter.lua` after a preview. Each set keeps its name, slot → item id pairs and source addon; the files record no save time, so it is shown as unknown beside the import time. Items are matched by id against the character's observed equipment, bags, bank and mail, and otherwise marked “Not found in observed bags/bank”. The Sell advisor keeps any stack whose item is in a gear set of the workspace (“In gear set <name>”), and Progression → Upgrades names the selected character's sets on matching items. The workspace export carries the sets; portable import does not restore them. Workspace deletion removes them. Outfitter outfits flagged as stored in the game's equipment manager are skipped. Formats verified from pinned source only; no fixtures, specs, build, tests or live-client verification. See [ADR 0122](decisions/0122-gear-sets-from-itemrack-and-outfitter.md), [ItemRack](integrations/itemrack.md) and [Outfitter](integrations/outfitter.md).

### Pawn scale tags

Progression → Upgrades can preview and paste a Pawn v1 tag as a new workspace scale, or copy an existing scale's mapped weights back out. Unmapped stats and template metadata are listed and ignored; missing weights are not inferred. The addon compatibility catalog records text exchange only, with no Pawn SavedVariables or connector adapter. Verified from pinned source, not built, tested or exercised in game. See [ADR 0116](decisions/0116-pawn-scale-tag-exchange.md) and the [Pawn mapping](integrations/pawn.md).

### Data coverage

`/settings/coverage` (linked from Settings, Today and the character page) shows characters × observed sections (bags, bank, mail, auctions, equipment, professions, lockouts, quests, reputation, currency, client build, mounts) with completeness, age, the character's latest import source and the seven day stale rule from `freshness.ts`, a workspace summary, and per-gap in-game guidance in the addon README's wording. It composes existing queries client-side; no backend change. Auction mail is shown as not exposed (only per-invoice records are kept, not the section's completeness or time). Alts Forever, Syndicator and AutoBiographer have no observation data; Auctionator shows market-feed freshness only. Inventory, auction and currency cells show the per-container source recorded with the observation (null for events recorded earlier); other sections still show the latest import batch's source. Not built, tested or verified.

## Setup checklist

A setup checklist on the last `/welcome` step and in Settings > Setup lists each step as done, to do or not applicable, with why and the next action. It is derived from existing reads only (workspace, addon compatibility report, import history, character directory, notification state, directory section times). Per detected third-party addon it shows the adapter status from `AddonCatalog` and an import link (`ImportPath`) or a no-adapter note. Auctionator, AutoBiographer and Syndicator / Baganator are now marked `Supported` there. It can be dismissed per workspace in this browser. Not built, linted or run; the generated `KnownAddon.importPath` proxy field is expected from the next proxy generation.

## Accessibility audit (B-214)

Static audit of shell, design components and Today/Characters/Agenda/Economy/Settings; the shell was already largely compliant. Added live-region roles in `QueryState`, an OS reduced-motion CSS fallback, and a few missing names. Token contrast passes AA, so no values changed. Not verified in a browser or with a screen reader. Farming, Progression, Market and Workshop remain follow-ups. See `docs/design/accessibility.md`.

## Restock targets (Inventory → Restock)

Per character, the player sets target quantities for any items (reagents, ammunition, food, potions, anything) with an optional note, and can apply the same list to several characters. Atlas ships no item lists: items are picked from the observed item catalog or the observed inventory, or entered by ID. The Restock tab shows target against bags and bank separately, the age and completeness of each observation, and the shortfall; it is unknown unless bags and bank are both completely observed. "Add shortfall to shopping list" opens the existing text/CSV/Auctionator export for the known shortfall, and the Workshop addon shopping export has a checkbox that adds the selected character's shortfall to the same document. The Sell advisor keeps stacks up to the target ("Restock target"). Today shows an optional hint, naming the next linked raid plan when there is one. Profiles are in the workspace export and removed with the workspace. Gaps: no restock-only addon export, no demo fixtures, exported profiles are not imported back, no character hub section. Not built, tested or verified in the live client. See [ADR 0125](decisions/0125-restock-targets.md).
