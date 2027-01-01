# Forever Atlas integration status

This page describes the code on `integration`, not a release. The foundation covers the local loop from demo or manual SavedVariables import to the roster and account overview. Later milestone features and their gaps are listed below. CI verifies each change on `integration` (see Verification below).

## Verification

`.github/workflows/ci.yml` runs on every pull request. It proves:

- Restore and Release build of the solution, which regenerates the Arc TypeScript proxies, and a check that the generated proxies have no diff.
- All .NET specs and the Node backup-restore specs.
- `yarn install --immutable`, `yarn build` and `yarn lint`, and the frontend behavior specs (`node --test`).
- The dependency license check, the Lua 5.1 syntax check, and addon packaging with ZIP verification.

A local Aspire run on 2026-12-10 against Chronicle kernel 19.224.3 loaded the Today page and its Summary and Advice queries successfully under load.

CI does not verify, so the notes below mark as unverified:

- Browser and UI behavior per screen; there is no browser test suite.
- Live Forever client and addon behavior in game.
- The Connector on real machines.
- Third-party and external integrations, such as the Blizzard API, Auctionator and DBM/BigWigs file layouts.
- Forever-specific game rules and fixtures.
- Release packaging on real user machines.

| Foundation work | Source present on integration |
| --- | --- |
| M0 scaffold and verification foundation (WP0) | Cratis Aspire scaffold with SQLite, solution and executable spec project. |
| Workspace, import and character domain slices (WP1) | Guarded import idempotency, section merge, read models and demo data. |
| Lua data parser and normalization (WP2) | Bounded literal parsing, addon v1 normalization and manual import preview. |
| App shell and renderer (WP3) | Navigation, theme and Cratis Components renderer integration. |
| Addon, packaging, CI and docs (WP4) | Addon source, packager, Linux workflow and format documentation. Live Forever client compatibility is unverified. |
| Account and character screens (WP5) | Today, roster, detail, import and Settings screens. |

## Main demo workspace

**Load demo** now seeds fictional currency, inventory and mail observations, progression and collections, Agenda and raid prep, farm and ledger history, Workshop, the synthetic deal market, read-only quiet hours, and the fixture content timeline. Storage now contrasts observed capacity and free slots with unknown capacity, and Recap can show a goal first seen reached separately from a manual completion. Sample historical auction listings and expired/cancelled return mail are seeded but remain excluded from outcome figures and sell-through estimates. Connector cache refresh requires a non-demo workspace. See the [route and Today advice coverage matrix](design/demo-coverage.md) for what each screen demonstrates and which flows still require user action or a real workspace. Existing demos are not backfilled; demo exports are still refused for real import, and demo notification delivery and history remain disabled. Browser behavior is not verified.

## Next raid at a glance (B-655, #403)

`/groups` opens an overview instead of redirecting to Loot rules. Four rows say whether a raid night is chosen, what the first open supply drive still needs, how many members have a current loot profile and how many splits are not closed; each links to its page. The rows read four existing queries separately, so a slow or failed one stays in its row. The demo workspace only says that a real workspace is needed. No C#, events or new packages. The row states have Node specs. Checked in a browser in English and Norwegian, at desktop and phone width.

## Five tabs in Market (B-649, #394)

Market's fifteen tabs are grouped into Prices, Sell, Buy, My trades and Sources and more, with a second row for the pages of a group; My trades has none. The price index and Higher or lower show the same two rows. The `?tab=` values and routes are unchanged. The chosen tab is now in the address, so Back returns to the previous one. A group opens the page last open in it until the app is reloaded. No C#, events, queries or new packages. The grouping and addresses have Node specs; type check and lint of the touched files pass. Checked in a browser in English and Norwegian at desktop and phone widths, including old links, Back and keyboard use.

## Fifteen sidebar rows (B-653, #399)

The sidebar has 15 rows instead of 21. Raid prep sits under Groups, Guide under Goals, Alert history under Today, Coach under Ledger, Professions under Workshop (now labelled Crafting, Håndverk in Norwegian) and the data-quality inbox under Settings. A moved page and its parent share a row of links at the top. Today has one link to Alert history at the bottom and Settings keeps its existing button, so neither has that row. The data-quality problem count is on the Settings row. Routes, shortcuts and search are unchanged. No C#, events, queries or new packages. The nesting and row highlighting have Node specs. Checked in a browser in English and Norwegian at desktop and phone widths.

## Send advice to the game with one command (B-646, #390)

`Connector play <name>` asks the local app for goals, targets, tooltip prices, farm pace and level splits for one character and writes them through the existing generated-file writers. The optional `playCharacter` setting does the same during sync. The Connector derives the app's character ID from the player's own `ForeverAtlas.lua`; the app stores nothing new and has no new endpoint. Demo workspaces, unclear names and documents for another character or workspace are refused, and the old file stays. Specs run against a stand-in app, and the command was tried against the running app with an invented character: goals, targets, farm pace and level splits were written, while tooltip prices were refused because that character's faction was unknown. It has not been tried in a live game client. See [ADR 0375](decisions/0375-connector-asks-the-app-for-one-character.md).

## Send to game on the character page (B-658, #406)

The character page shows the `Connector play` command for that character, with a copy button. A name shared by several characters gets the code the Connector prints; both sides take it from the same character ID. Names with spaces or `#` are quoted, and a name a shell could act on gives no command. The panel is left out for demo and retired characters. The app runs nothing and writes no files. Specs cover the command. Checked in a browser in English and Norwegian, at desktop and phone width.

## What the run still needs (B-659, #407)

An upcoming run sheet in Agenda → Run roster shows how many are confirmed and asked per role. The leader writes the wanted numbers and gets a text to copy with the run's name, the date and what is missing. Somebody who is only asked still counts as missing. This is the only thing that can be copied from the roster, and it never holds names or notes. The numbers are not saved. No C# or events changed. Checked in a browser in English and Norwegian, at desktop and phone width.

## Copy who got what (B-644, #387)

The loot rules page has a closed panel that writes one raid's awards as plain text to copy, in English or Norwegian: item, winner and loot rule, oldest first. Winners' names can be left out, and the private raid label is only included when chosen. Private reasons and candidates are never in the text. No event, command or query was added. Specs cover the text. Checked in a browser in English and Norwegian at desktop and phone widths.

## Search finds every view (B-656, #404)

Typing in the command palette also lists the views inside Inventory, Progression, Goals, Market and Professions, with the page name beside them; choosing one opens it in the same workspace. From three characters, other words work in English and Norwegian, such as `gdkp` for Group splits. An empty search looks as before. The addresses are built from the tab lists of the pages themselves, and a Node spec opens each one. No C#, events or new packages. Checked in a browser in English and Norwegian, at desktop and phone width.

## Fair draw (B-657, #402)

`/groups/fair-draw` orders names from the names and one word. The names are locked first and get a four-character code; then the word is typed and the order is shown, with a text to copy. The same names and word give the same order everywhere, whatever the capitals, spacing or order they were written in. Nothing is stored or sent and no award is recorded. The shuffle moved out of the bingo card to a shared file; one known card and one known draw are pinned in Node specs. No C#, events or new packages. Checked in a browser in English and Norwegian, at desktop and phone width.

## Raid night bingo (B-647, #389)

`/groups/bingo` builds a five by five card from 48 squares about harmless situations, in English and Norwegian, plus up to 60 own lines. The same word, name and list give the same card; square ids decide the places, and a four-character list code shows that two players use the same list. Word, name, ticks and own squares stay in browser storage per workspace. No C#, events, server calls or new packages. Card, storage and pasted-line rules have Node specs; type check and lint pass. Checked in a browser in English and Norwegian at desktop and phone widths.

## Guess the date (B-661, #410)

A character's journey panel offers a five round game: two moments from the imported AutoBiographer journey, which came first? The timeline is hidden while playing. Deaths are left out, a round never holds two levels, and the two moments are at least a day apart. With too few moments the page says how many are missing. The score is not kept. No C#, events or new packages. The pairing rules have Node specs. Checked in a browser in English at desktop width and Norwegian at phone width.

## Higher or lower price game (B-645, #388)

`/market/higher-or-lower` asks which of two items had the higher asking price, over ten rounds. It reads the existing screener query without paging and keeps only named, priced items from the player's own scan sources that are neither example data, older than seven days nor dated by the file time alone. A game needs 20 such items and pairs more than 10 % apart. Prices are fixed when a game starts, and the best streak stays in browser storage. No C#, events or addon changes. Specs cover the pair rules, exclusions, seeded order and stored streak. Checked in a browser in English and Norwegian at desktop and phone widths.

## Small fixes (B-648, #392)

Every in-page Market tab now opens from `?tab=`. The GDKP cash and gold goal forms line their buttons up with the fields, the week view is headed **Seven days**, and mail in transit sits below the holdings tables. Below 600 px the Groups section bar and the Market and Inventory tabs stay on one row, scroll sideways and show the current item. The demo names its mailed Silk Cloth, Inventory shows observed item names in demo workspaces, and a split with nothing ticked says that it starts empty. Covered by node and backend specs where there is behaviour to check. Checked in a browser in English and Norwegian at desktop and phone widths.

## Calm addon window (B-650, #395)

Addon 0.2.29 draws five tabs (Now, Bags, Goals, Session, More) in one row instead of sixteen in four, and gives the space to the page. A Lua script covers the page-to-tab mapping and the Now lines (no advice, old advice, another character). Unverified in a live Forever client: the layout, label widths in both languages, scrolling, and how Now behaves in combat.

## Who wants what tonight (B-643, #384)

The council page has a closed panel that lists, per item, which members' valid imported profiles ask for it, with each member's own rank, longevity and upgrade size. Unknown values stay unknown. Items are ordered by how many want them and then by name, and members by name; there is no score and no boss. Choosing an item opens it on the board without adding a second copy. Nothing is stored and no event types were added. Specs cover the query, the access boundary and the list logic. Checked in a browser in English and Norwegian at desktop and phone widths, including keyboard use, a full drop list, and profiles forgotten and imported while the panel is open.

## Start a loot split from a run (B-642, #381)

Group splits lists the 10 latest finished dungeon and raid runs. Choosing one fills in the instance and the run's local entry day, and only the ticked items reach the pot, with the recorded quantity and no estimate. Items that cannot be added are named. Repeating the start for the same run opens the existing split ([ADR 0374](decisions/0374-split-identity-from-a-run.md)). No new event types, addon change or backup format change. A restored split is not recognised as already split, and an open page may need a revisit to show newly imported runs. Checked in a browser with imported runs, in English and Norwegian at desktop and phone widths.

## Shorter explanations beside figures (B-641, #380)

Six panels (ledger, recent changes, seven-day agenda, mail routing plan, trade performance and shared quests) now show one short sentence, with the rest of the explanation under **About these numbers** or a similar line, closed until opened. Printed pages still include the full explanation. No new events or stored data. Checked in a browser in English and Norwegian at desktop and phone widths, including keyboard use and the printed copy.

## Links that land on their section (B-640, #378)

Links to a section now keep that section in view while the content above it loads, for up to 10 seconds or until you scroll, tap or type. Settings, Glossary, received loot, source comparison, committed gold, time capsules and calendar export use the same hook as the realm clock. Keyboard focus moves once, to sections that accept it. Sections stop below the top bar on every page. No new events or stored data. Checked in a browser at 1440 and 390 px for Settings, Glossary, realm clock, event prep, committed gold, time capsules and calendar export; received loot and source comparison are not browser-checked.

## Aligned form fields and buttons (B-639, #376)

Text, date and time inputs now use the Components control height, 44 px on phones, and date and time inputs share one style. A small `Design/FormRow` puts labels, controls, help text and buttons on shared lines in the instance tracker, the gear build selector and the gear target form. The layout of other forms is unchanged. Checked in Chrome at 1440 and 390 px with demo data: the edges of the controls and buttons in the instance tracker, the gear build selector and the gear target form match, and no checked page scrolls sideways.

## Norwegian upgrade comparison (B-638, #373)

With Bokmål selected, the gear page's upgrade comparison shows its blocking notes, reasons, not-modelled list and fixture catalog notice in Norwegian. The server sends a key with the unchanged English sentence ([ADR 0373](decisions/0373-translatable-server-explanations.md)). Class names, acquisition texts and other server text stay English. Checked in Chrome with the demo character at 1440 px and 390 px; explanations that character does not trigger were not seen, and a Bokmål speaker has not reviewed the wording. On phones, table cards now stack a cell's badge, text and notes instead of squeezing them side by side.

## Notification delivery log (R4-09, B-565 partial)

Alerts groups browser notification outcomes for the selected workspace by local day: shown (accepted by the browser), held for quiet hours, or blocked by browser permission. Held and blocked entries are recorded only for opted-in, non-demo workspaces, at most once per alert kind, key and reason per browser local day. Test notifications do not enter the log. Quiet-hour holds still appear in Alert History but appear only as held in the delivery log when both records exist on the same local day. OS Focus/Do Not Disturb, display or read receipts, and expiry after submission are not detectable.

“Missed while away” uses the same browser-local visit gap as Today and lists current Agenda reminder occurrences due in that gap without an alert-history record for that occurrence. The delivery log follows Alert History's workspace removal and erasure rules and is not in workspace backups or exposed to Advisor or MCP.

## Add-on error digest (B-556)

After logging out of WoW, run the paired Connector with `addons --send-errors`, then open Settings → Add-ons in an active local, non-demo workspace. The Connector reads only `WTF/Account/<ACCOUNT>/SavedVariables/!BugGrabber.lua` from the approved install. It sends the most recent 100 records grouped by add-on, with first/last recorded times, summed counters, available installed TOC versions, and bounded masked samples. Locals are excluded; the store is never written or cleared. Missing, empty, and unreadable stores are shown separately. Version-update correlation is deferred because B-441 does not record observed version transitions. Browser behavior is unverified.

## Welcome-back reconciliation (B-546)

Today offers a one-time, skippable checklist for stale workspace evidence (14 days by default); selected reminder and manual timer edits can be undone as a group. Recorded expiries and market age are advisory, and re-dating opens the existing goal editor. Undo/replay and browser behavior are unverified. [ADR 0343](decisions/0343-welcome-back-reconciliation.md).
## Compact companion strip (B-551)

Today opens `/companion` as a narrow browser window; the paired Connector's `open-strip` command opens the same local view. The strip shows up to three timed Agenda items across alts, the farm clock, up to three watched items tagged `strip` in the selected market, and item search. It reads existing data and stays silent during and outside quiet hours. Demo workspaces and fixture quotes are labelled; no new demo data, events, or addon behavior. Browser layout/keyboard/live refresh and Connector launching are unverified. See [ADR 0349](decisions/0349-companion-strip.md).
## Reputation turn-in recipes (B-549)

On a character's Reputation tab, define one repeatable hand-in per faction for the workspace. Enter the gain or confirm that two comparable standing observations bracketed exactly one hand-in. Bags, bank and mail show observed stock and ages; the goal shows the reputation shortfall and offers a shopping export when the item quantity is supported by current evidence. Recipes support undo, erasure and private backup/merge. No recipes are seeded or shipped, and nothing is handed in, bought or mailed. Browser behavior is unverified. See [ADR 0346](decisions/0346-reputation-turn-in-recipes.md).
## Automatic play-session receipts (B-544)

Addon 0.2.27 closes bounded character receipts at logout or UI reload from cached client readings. Agenda → Week shows per-session deltas and a combined total across alts by session end date, keeping missing readings unobserved. The shared app/Connector importer handles optional malformed receipt data; workspace backups and erasure include the observation streams. The demo uses fictional receipts on two alts. Browser, Connector and live Forever behavior are unverified. See [ADR 0350](decisions/0350-addon-play-session-receipts.md).
## Quest log triage (B-545)

Progression → Quests shows observed entries for the selected alt, turn-in readiness where the client reported it, and objective progress unchanged across readings for a locally chosen number of days. The unobserved-zone group offers private Copy as text. Client slot counts, quest levels and zone headings were not exported, so slot-pressure and zone-turn-in hints remain unobserved. A fresh demo has a fictional objective read and readiness example. Chronicle replay, erasure, browser and live-client behavior are unverified. See [ADR 0347](decisions/0347-farming-quest-log-triage.md).

## Realm clock and time-zone helper (B-542)

The header and Agenda show the estimated realm time, local difference and reading age from addon 0.2.16. Agenda converts pasted server times locally and reuses the unverified regional reset fixtures. New demos include a fictional clock reading. Browser behavior and Forever API behavior are unverified. See [ADR 0336](decisions/0336-realm-clock.md).
## Consumable substitution groups (B-540)

Inventory → Restock lets players define interchangeable consumables. Raid Prep, Restock (including class/role templates), and Vendor Run count one target and pool observed stock across its members. Fresh market asks show exact copper per use, source and age; substitutions require confirmation and never buy or consume items. Workspace backups and undo include group edits. New demos show a fictional recovery group with pooled stock and a sample vendor offer; market asks remain unknown in demo. Browser behavior and live evidence are unverified. See [ADR 0335](decisions/0335-consumable-substitution-groups.md).
## Encounter prep notes (B-537)

Raid Prep has private, searchable boss notes by raid or dungeon and game build. Group run prep and linked checklists show matching versions, and the Agenda download can include one short, build-matched excerpt for the compact panel. Undo, erasure and private backups cover notes. Browser, Connector and live addon behavior remain unverified. See [ADR 0339](decisions/0339-encounter-prep-notes.md).
## Addon setup vault (B-539)

Settings provides a capped, non-demo workspace vault for setup names, tags, notes, profiles and opaque import strings. It supports copy, undo and private backup/restore and merge; it excludes vault data from Advisor, MCP and support bundles. Runtime behavior is unverified. See [ADR 0340](decisions/0340-addon-setup-vault.md).

## Profession specialization notes and unlearn review (B-526)

Select a profession in the matrix to record an editable specialization note, with optional known trainer evidence. Observed recipes show retained trainer and pattern-merchant name matches, not verified acquisition rules. The drop review warns about recipe losses and opportunity cost and requires acknowledgment before showing advice; it cannot change anything in game. New demos have fictional source and difficulty evidence. Browser behavior and Forever specialization rules are unverified. See [ADR 0326](decisions/0326-profession-specializations-and-unlearn-review.md).
## Blizzard API capability and profile link (B-527)

Settings → Integrations offers an off-by-default public API probe and a separate consented profile link for read-only level suggestions. It does not replace addon observations. Browser OAuth and live Forever capabilities are unverified. See [ADR 0331](decisions/0331-blizzard-capability-and-profile.md).
## Own boss attempt statistics (B-534)

Explicitly mapped per-character DBM and BigWigs files can supply bounded own boss and difficulty statistics beside lockouts and raid attendance, with addon, file age and missing values marked not observed. Candidate layouts still need consented samples; browser and Connector sync are unverified. See [ADR 0334](decisions/0334-own-boss-attempt-statistics.md).
## Shopping-list import (B-536)

Implemented, unverified: Market → Wanted previews a chosen Auctionator SavedVariables file or pasted shopping-list export and confirms one item at a time for wanted items, the market watchlist (optionally in a group), or restock. Connector can print lists from an existing Auctionator mapping; TradeSkillMaster remains blocked pending B-325 ([ADR 0342](decisions/0342-auctionator-shopping-list-import.md)).

## Watchlist groups (B-520)

Market → Watchlist has named groups, item tags, individually confirmed suggestions, and market-scoped ask ranges and observed stock counts. Groups and tags participate in undo and workspace backups. Browser behavior is unverified. See [ADR 0332](decisions/0332-market-watchlist-groups.md).

## Personal performance history (B-535)

The Connector can read explicitly mapped per-character Details! candidate files and send only bounded own-character encounter metrics. Character details show the encounter trend, sample size, file age and available same-night gear, talent and consumable evidence. Consented layouts, Connector sync, browser and erasure replay remain unverified. See [ADR 0341](decisions/0341-own-details-performance-history.md).

## Addon market price tooltips (B-497)

Inventory exports a private, capped cache for the selected character's market. The Connector writes it for manual reload; an optional addon line shows observed ask, age, source and scan depth, and greys out stale asks. Schema 2 can add one best-use verdict and export age for held items; schema 1 still shows prices. A craft gain is extra copper per held unit over selling and is omitted if the comparison is unknown. The tooltip can differ from the web verdict because it uses only eligible scans owned by the workspace, not shared, third-party or demo prices. Real-client verification on WoW Forever is pending. See [ADR 0302](decisions/0302-addon-tooltip-prices.md).
## Vendor shopping run (B-503)

Inventory → Vendor run groups a character's known restock shortfalls and unchecked saved Workshop purchases by observed merchant, with estimated coin totals and temporary checkboxes. It puts mapped stops in known faction capitals first, then picks the nearest stop on each map; unmapped vendors stay on the checklist but not in the TomTom export. The demo shows fictional offers and cannot export a route. Browser, live Forever merchant and map APIs are unverified. See [ADR 0303](decisions/0303-vendor-shopping-run.md).

## Addon compact panel (B-523)

`/fatlas panel` opens a movable, scalable, read-only Agenda and Shopping view outside combat. It reads installed exports rather than demo fixtures, showing upcoming dates across exported alts, cache and evidence ages, and current bag counts for restock, purchase and craft item rows when available. The route export shows only stops, not vendor purchase lines. Live Forever behavior is unverified. See [ADR 0321](decisions/0321-addon-compact-panel.md).
## Market scan coach (B-519)

Market → Scan coach ranks watched and stocked items due for a manual rescan in the selected house, using a cadence chosen for the current visit. The checklist shows dated own-scan ages, history depth and supported historical stock value without replacing missing evidence with zero. In a newly loaded demo, choose a two-hour cadence to see ranked estimates from labelled fixture scans. The checklist never scans or refreshes a source. Browser behavior is unverified. See [ADR 0316](decisions/0316-market-scan-coach.md).

## Deal watch (B-501)

Market → Deals gives the player a manual checklist ranked against workspace buy rules, using only their own imported scan summaries (or the labelled demo market). Stale scans and unavailable quantity or listing age are explicit. No game actions, addon hooks or Connector output. Runtime behavior is unverified. See [ADR 0305](decisions/0305-market-manual-deal-watch.md).

## Workshop craft queue (B-500)

Saved production plans show intermediates before finals, assigned crafters, observed bag allocations and alt holding hints. App checkboxes use the saved revision's progress. The Connector writes a capped private export for one crafter, and the addon estimates check-off from bag gains without crafting calls or writing progress back. Demo plans can illustrate the flow but cannot export live data. Live Forever behavior is unverified. See [ADR 0299](decisions/0299-workshop-craft-queue.md).

## Talent build plans (B-502)

Character detail saves named observed-rank allocations, selects one target, compares known ranks, and estimates level points and reset costs under labelled Classic assumptions. Workspace backup and recent changes cover the authored plans. A fresh demo has a synthetic talent snapshot for Demo Aster. No third-party talent format or Forever tree data is inferred. Browser behavior is unverified. See [ADR 0304](decisions/0304-talent-build-plans.md).

## Raid night cost (B-510)

Progression → Recaps compares observed consumable uses at current replacement prices and recorded repair/GDKP expenses against observed loot coin and estimated vendor loot value. It groups owned raid entries by character and date and shows the known copper range with source labels, leaving unsupported amounts unknown. Repair quotes are separate from payments. Demo workspaces show no raid costs. Browser and live Forever observations are unverified. See [ADR 0313](decisions/0313-raid-night-cost.md).

## Export audiences (B-476)

Private exports are labelled for owner use. Shareable outputs preview the minimized payload; offline HTML uses character aliases unless the owner opts in to names. B-492 requires an explicit audience or an exact non-export allow-list entry in the route inventory spec, without changing runtime routing. See the [export inventory](decisions/0277-export-audiences.md). UI behavior is not verified.

## Repeatable quests (B-493)

Agenda → Repeatable quests shows current-reset quest evidence by alt and Today summarizes owed observations. The addon records bounded quest log, turn-in, completion-flag and daily-reset readings. `/fatlas repeatable` edits unverified cadence, flag behavior and reward assumptions. The demo uses fictional quests; live Forever behavior, regional reset rules and runtime verification are pending. See [ADR 0295](decisions/0295-repeatable-quest-evidence.md).
## Local workspace restore points (B-495)

Settings → Storage has local backup preferences, **Prepare for update**, and a list of timestamped restore points and failed attempts. Version changes attempt a backup before app imports or registration; restore on direct loopback uses the existing preview and explicit confirmation to import into a new workspace. Managed restore points are in the erasure repair set. Synthetic demo/stress workspaces and offline database/Connector backups are out of scope. Implemented, unverified; see [ADR 0297](decisions/0297-b-local-workspace-restore-points.md).

## Item paste resolver (B-512)

Wanted items, personal and template restock targets, and the market screener’s Watchlist view accept item links, itemstrings, IDs and exact names. The resolver previews the matched base item from the selected workspace's catalog. Unobserved IDs and ambiguous names remain unresolved; demo workspaces use their own observations, not a fallback catalog. UI behavior and live Forever link formats are unverified. See [ADR 0309](decisions/0309-item-paste-resolver.md).

## Multi-device import conflicts (B-529)

The Data-quality inbox and per-batch import diff explain differing whole-section observations: what the automatic merge kept, why, and when each observation and export was recorded and received. Future-dated evidence is warned about but does not change the merge. For retained alternate providers, review and pin the source on the character, then undo from Recent changes. Pins follow sources, not historical files or individual devices sharing one source. No addon changes, new events or demo fixtures. [ADR 0324](decisions/0324-import-conflicts.md); replay and UI unverified.
## Dungeon party builder (B-541)

Agenda compares two to five of the workspace's own alts against a named dungeon and player-entered level range, with dated readiness and shared quest evidence. It copies a private text plan and drafts an existing custom week block; it adds no fixtures or in-game actions. Implemented, unverified (browser and real evidence). See [ADR 0337](decisions/0337-dungeon-party-builder.md).

## Baseline versions

| Tool or dependency | Version |
| --- | --- |
| Cratis / Arc EF integration | 25.91.5 |
| Chronicle client / testing packages | 19.278.1 |
| Chronicle Aspire hosting package | 19.210.0 |
| Chronicle kernel | 19.278.1 |
| Cratis CLI / templates | 3.167.0 / 1.9.2 |
| Target framework / local SDK | `net11.0` / `11.0.100` |
| CI Node.js | 24 with the Yarn version in `ForeverAtlas/package.json` |

## Verification results

CI verifies the combined integration on every change (see Verification above). The following checks remain outstanding:

- Aspire startup with Docker. Prove demo load, manual fixture preview and confirm, duplicate import without new events, and persistence across a restart.
- Verify observed/unknown section behavior, live Chronicle-backed queries and the SQLite read-model layout during the manual run.
- B-022 is implemented, unverified. `node scripts/local.mjs package` publishes the app for `win-x64`, `osx-arm64` and `linux-x64`; Compose builds the production images with the Chronicle kernel pinned to `19.278.1`, named SQLite storage and a loopback-only host port by default. Clean-machine startup, Compose health and the [manual restart and duplicate-import check](operations/self-host.md#manual-restart-check) are pending. See the [self-hosting guide](user/self-hosting.md).

## Blockers and next slice

Verify the placeholder TOC interface number and guarded API behavior in a live Forever client; test a consented export without committing real player data. Windows CI is deferred. CurseForge publication is out of scope for this branch and requires approval and confirmed game-version metadata.

Implementation has continued across the later tracks below. Their presence in the integration branch is not evidence of a passing combined build or a releasable alpha.

### Progression — training and leveling investments

[ADR 0266](decisions/0266-training-and-leveling-investment.md) covers the per-character Training assistant and read-only Leveling investment panel. The former reports what retained trainer readings support; the latter compares eligible, evidenced costs with spendable gold and a conservative realized ledger pace. Trainer details, purchase prices and benefits can remain unknown. The legacy training catalog remains visible only for demo characters. Source only: Forever client verification is pending.

### Track D — in-game addon

[Addon quality of life](decisions/0137-addon-qol.md) adds four separate opt-in helpers: inbox totals with COD and expiry warnings, grey-item advice with Sell v2 and a local Never sell list, a repair estimate with a warning threshold, and base item level in tooltips. Loaded overlapping addons take precedence and are named in Settings. Mail collection, sales and repair are manual; the addon does not invoke transaction APIs. Client behavior and release verification are pending; no live-client runs were performed for the slice.

The standalone addon source now includes guarded own-character observations, a bounded v1 extension, manual farm sessions, in-game views, coexistence-aware tooltips and a scoped data-only advice reader. The shipped advice file is empty. Today can display the Connector's scoped item recommendations after a manual write and reload; this does not provide guide steps, tooltip prices or a delivery receipt. CurseForge metadata and release instructions are staged only. The Interface, API/event variants, tooltip behavior, performance and addon-manager update loop still require live Forever verification.

The [cached Agenda export](integrations/addon-agenda-v1.md) adds a per-character app download, guarded Connector write, and addon tab with the recorded times and provenance. It excludes guessed resets. The login count is opt-in. Live-client verification is pending.

B-385 adds `/atlas due [character]` (also `/fatlas due`) with English and Norwegian Bokmål chat output. On request it lists up to three future dates from the existing Agenda cache and shows the cache age, marking expired exports stale with an app refresh prompt. The single installed cache must match the current character or a uniquely named local alt, the active account and the client build. No new login output, game actions, sample data or schema changes. Recommendations and login-checklist-only rows are not part of this cache. Not run on a live Forever client.

[Addon command help](decisions/0317-addon-slash-help.md) (B-522) lists the same commands and cached-export requirements in `/fatlas help` and Settings, in English and Norwegian Bokmål. The existing `/atlas` alias still works when unclaimed. Unknown commands can suggest a close match without running it. Settings retains the launcher and login panel toggles; the B-339 feed has no addon setting. Live Forever behavior remains unverified.

The [cached Shopping export](integrations/addon-shopping-v1.md) adds the in-game handoff for Workshop's B-316 shopping list. Export a character or workspace plan, write it with Connector, and reload manually. The Shopping tab shows what remains after net gains in the current character's bags; it never queries or buys from the auction house. Catalog data is still fixture-based. Live Forever verification is pending.

Workshop, restock and transfer shortfalls also export a quantity-bearing Auctionator shopping list (B-316), source-checked against Auctionator 357; no TSM handoff. See [ADR 0268](decisions/0268-auctionator-shopping-export-and-journalator.md). Not verified in the live client.

The [cached Raid prep export](integrations/addon-raidprep-v1.md) adds the Agenda-page download, guarded Connector write and an in-game checklist for one character. The tab displays live item shortages when the client can count them and shows manual check states read-only. The six-hour cache uses existing assignments and observations; no new game data is inferred. Live Forever verification is pending.

Atlas hub summarizes the Agenda, Shopping, Raid prep and Sell caches (including age and expiry for matching caches) and the last local SavedVariables export generation. A toggleable, draggable minimap launcher opens the hub or Settings, using LibDataBroker and LibDBIcon when both are already available and the built-in button otherwise. The existing item tooltip hook shows bounded, configurable raid prep and shopping needs plus Keep/Post/Vendor actions from current caches; hover with Shift to expand raid prep needs. The [Sell export](integrations/addon-sell-v1.md) writes schema 2 with compact Keep reasons and Post/Vendor reason codes; the Connector and addon can still read schema 1. Live Forever behavior is unverified.

B-339 adds an optional **Forever Atlas** LibDataBroker data feed, separate from the minimap launcher. It shows the number of cached Agenda items due in the next 24 hours, falls back to cached Today item suggestions, and shows `?` when neither cache is usable for the active login. The tooltip shows cache age and up to three items; clicking opens the relevant addon tab or Atlas hub. There are no bundled libraries, fixture counts, cache writes or gameplay actions. Runtime library availability and display behavior on Forever are unverified.

The opt-in merchant Sell helper displays live Vendor and Keep bag matches from a valid, character-matched Sell export (no fixture values). It shows cached per-unit Vendor values and highlights a slot for manual inspection; it cannot transact. Keep takes precedence when cache actions disagree, since the export has no slot identity. Atlas hub now also reports Route cache status, age and expiry. Merchant events, bag slot highlighting and legacy API fallbacks still need live Forever verification.

The opt-in [auction-house Post helper](integrations/addon-sell-v1.md#manual-posting-at-the-auction-house) lists live bag slots from matched, unexpired Sell v2 Post advice, flags Keep conflicts, and shows exported unit value, cache age and reason code. Slot highlighting and a copyable unit price are optional aids; the helper never fills an auction field or transacts. It anchors to Blizzard's auction frame without reading Auctionator data. The events, frame, default bag highlight, price copying and layout with Auctionator are unverified on Forever.

The [cached Targets export](integrations/addon-targets-v1.md) adds **Send to addon** on Restock and Drop attempts for a matching non-demo character. The guarded `write-targets` command writes a private 24-hour cache with hub status and configurable item tooltips: saved restock targets with live bag counts when available, and selected-character attempts as exported for open drop targets. Any rate shown is the player's own estimate; no fixture targets or inferred rates are exported. Live Forever verification is pending.

Classic talent snapshots flow from the [addon SavedVariables export](integrations/addon-savedvariables-v1.md) to the character hub and data coverage matrix. Unknown points stay unknown and ranks are never inferred. Import and live-client verification are pending.

The [addon storage-budget audit](integrations/addon-storage-budget.md) documents observer bounds and cache limits. **Settings → Data** counts local records on entry and offers confirmed age pruning and per-section clearing without resetting import identities or affecting installed caches. The item writer enforces its existing cap on the next write to an oversized inherited catalog. Live dialog, import replay and login/reload measurements are pending.

### Players met and group history (B-423, unverified)

Settings → Players met offers a separate workspace opt-in, 30-day history, and deletion controls. Addon capture is independently off by default. The private history is kept outside exports, snapshots, backups and assistant tools; see [ADR 0256](decisions/0256-players-met-opt-in.md). The live group APIs still need verification.

### Soft reserves and trade chat (B-444, B-456)

[Raid prep soft reserves and Market trade chat](decisions/0230-d-soft-reserves-and-trade-chat.md) are implemented for imported workspaces, not demo fixtures. The group run card keeps per-character raid-week notes and marks only matching later own-loot receipts. B-418 loot-history import remains blocked. Market builds copy-only WTS/WTB lines from observed stacks and own asks or a typed price. Its browser-local maximum defaults to 255 UTF-8 bytes; the Forever limit is unverified. No browser or live addon checks have been run for these slices.

### Own addon cost and quest reward values (B-431, B-438)

- B-431: `/fatlas cost` (or `/atlas cost` when the alias is available) and logout sample Atlas's cached counters and a bounded SavedVariables size estimate. Data coverage and the redacted support bundle report the dated partial readings; workspace snapshots preserve them. The readings alone cannot say whether Atlas slows the game down.
- B-438: enable Quest reward values in addon Settings. The panel shows cached unit vendor values and scoped wanted-list status, without recommending or choosing a reward. Export Addon targets and write it with Connector to refresh wanted status. No reward data is saved. Known exact-name overlap defers the panel.
- B-439: ended addon sessions show confirmed item receipts and matched loot coin by source in **Farming → Session journal → Details**. The per-kind gold/hour estimate uses the whole session’s active time and dated asks or a vendor floor; it does not change realized cash. Optional source fields and capture flags survive v1 farm-session imports and workspace backups. B-431/B-438/B-439 were not verified on Forever. See [ADR 0225](decisions/0225-own-addon-cost-quest-rewards-and-farm-sources.md).

### Calendar sightings and API probe (B-428, B-429)

Guarded login calendar sightings appear as unverified dated reports on **Content → Timeline**, with the client-reported end and no schedule or prediction. Empty is unknown. **Settings → Data coverage** and the support bundle show the probe’s first/last observations by API group and state; the probe stores no achievement content. Both optional sections round-trip in workspace export, restore and merge. English and Norwegian Bokmål; MCP unchanged. Import replay and live Forever behavior remain unverified. See [ADR 0216](decisions/0216-calendar-and-capability-probe.md).

### Own addon diagnostics (B-451, B-452)

Connector doctor checks the approved Forever install for nested folders, wrong game flavor, duplicate or misplaced copies, missing TOC and a first SavedVariables write. The inventory report surfaces the same English and Norwegian Bokmål guidance in onboarding, Data coverage and the redacted support bundle. The addon guards its observers; a bounded per-character ledger of fixed failure summaries is imported into Data coverage, the Data-quality inbox and support bundles, and goes with portable workspace snapshots. Older exports and reports may lack the diagnostics. No MCP changes. Import/restore and live client behavior remain unverified. See [ADR 0227](decisions/0227-own-addon-diagnostics.md).

### Durability, repair quote and bag vendor floor (B-408, B-409)

[ADR 0211](decisions/0211-durability-repair-and-vendor-captures.md) records the guarded capture and comparison rules. The character equipment audit, group run prep and the login checklist's low-durability entry show the age and bracket of the last observed repair quote, or unknown. Inventory item detail and Market Deals compare owned bag and bank stacks' client-reported vendor floors with qualifying auction estimates and count stacks with unknown vendor price. The addon only reads. These are unverified client data; B-007 is pending for this slice.

### Observed item catalog

The [item-info section](integrations/addon-savedvariables-v1.md#observed-item-information-section-version-2) captures bounded `GetItemInfo` results for item IDs already exported by the addon. Account imports retain the newest observation per item ID in the workspace. Inventory, Farming bag gains, Raid prep and Market ID-only labels can use the observed name and quality colour; missing names fall back to `Item #id` where no other label is available. Synthetic fixtures and profession recipes are unchanged. Client API behavior and import/replay have not been verified. Vendor sell copper is retained as metadata only; a distinct workspace-scoped vendor-floor quote would need a pricing contract that does not treat it as a market ask or reference price.

### Workspace lifecycle audit

- **Deletion:** Workspace-keyed models use the workspace tombstone event; character- and batch-keyed models share their indexed stream removals (including third-party import receipts and observations). Deletion now also removes remaining instance tracking, reminders/timers, planning and activity rows, watchlist and dismissals, portfolio/ledger and reconciliation, reserves, raid plans, stat weights, farm sessions, backtests, corrections and advisor state. Existing indexes cover saved production plans, item info and fired alerts; market prices, provider health, price baskets and published content are shared, not workspace data. Deletion does not erase Chronicle history or backfill cleanups for workspaces already deleted. Child IDs discovered from projections can lag writes that are not indexed on the workspace stream; not all independent slice commands are coordinated with the tombstone.
- **Portable snapshot:** The workspace download now wraps canonical v1 payloads in a v2 envelope and includes the latest item catalog rows in bounded catalog pages. The browser still accepts v1 envelopes and standalone v1 payloads; demo envelopes remain non-importable. Import remains a preview/confirm per page, with a 64-page and 16 MiB upload limit; downloads over those limits require the offline backup instead. This is not a complete workspace backup: re-import original addon or third-party files for observed recipes, imported instance entries, mail and auction observations/invoices, lockouts, talents, build/provenance, quests, reputation, attunements, All The Things, GatherMate and Journalator. Original import history and overwritten observations are not reconstructed from the portable file.
- **Full backup only:** User-entered state has no canonical restore contract for preserving references or histories. This includes alert history and dismissals, watch thresholds, sell preferences/keep-lists and inventory reserves, availability policy, saved production/session plans, raid prep and goals, manual instance logs and cap settings, other agenda/planning/progression preferences, stat weights and gear goals, portfolio/ledger/reconciliation and farm sessions, corrections, backtests and advisor state. Use the [offline volume backup](operations/backup-restore.md) for this state; credentials and host configuration are never in portable JSON.
- **Demo isolation:** Sell stock and portable roster exports match character and workspace demo flags. The demo watchlist inbox uses fixture evidence only; the browser notification and persisted history paths already excluded demos and the notification source excludes fixture prices. Deletion replay, old/new portable restore (including proxy serialization), and mixed demo/real behavior are not runtime-verified.
- **Real-workspace markets:** `useSelectedMarket`, used by every market-scoped screen, offers fixture-only markets only when the selected workspace is a demo, and no markets until the workspace is known. A stored or URL fixture market is ignored in a real workspace and never saved. A real workspace with no real source shows the existing no-data text without the fixture-load button. No new events. Not browser-verified.

## Track A — Market (M2)

The original Market slice built in an earlier integration round.

Implemented (ADR 0010–0012, `docs/architecture/market-event-model.md`):

- Provider abstraction, registry and source policy; classified failures; validation of provider rows.
- Offline fixture provider: 57 synthetic items, two houses in the `EU` / `Demo` ruleset (`eu/demo/alliance`, `eu/demo/horde`), eight days of two-hourly snapshots, ask book on the latest snapshot. **All fixture prices are invented** and labelled as fixture on every screen.
- AuctionHouse.tk.gg adapter skeleton, disabled by configuration. Its response shapes are assumptions and its terms are unreviewed; it has never been called.
- Events for observations and refresh outcomes; reducers for current price, price history and source health.
- `/market`: screener (all, watchlist, materials, consumables, gear, recipes; search; filters; sorting; freshness and confidence chips), a Portfolio tab and a Sources tab (health, registry and policy).
- `/market/items/:itemId`: current price, SVG history chart with open gaps, depth, provider coverage, watch toggle and alert threshold.
- Watchlist commands and manual trade recording with weighted-average cost basis; realized and unrealized kept apart.
- **Trading P&L** on Portfolio groups counted auction sales by item and market over 7/30/90 browser-local dates, with CSV export. It shows gross and recorded cut/returned deposit separately from net mail proceeds. Counted manual buys and won invoices can supply weighted-average cost; unknown quantities or insufficient basis leave cost and margin unknown. The existing sale importer accepts only invoices with both cut and returned deposit; no fee is estimated. Retained listings past their scheduled end are hints, not confirmed expirations or a sell-through rate. Current unrealized marks still use manual holdings, with fixture reference prices labelled. No new events; auction item IDs on older ledger projections may need reducer replay. Live import/UI behavior is unverified.
- `IItemPriceLookup` registered in DI, backed by the current price read model.
- **Vendor floor** is NPC sell copper per unit from the latest [observed item catalog](decisions/0108-e-observed-item-catalog.md) row in the selected workspace, with the row's observation time. It never substitutes for an auction ask/reference or for recorded proceeds. Server consumers (including Sell or keep) can inject `ForeverAtlas.Economy.Pricing.IVendorPriceLookup` and call `GetQuotes(workspaceId, itemIds)`; missing entries mean unknown, while observed zero is retained. The live item query is `VendorFloorForItem`; Market Sources lists observed floors and the item page shows its own floor independently of auction data. Workshop uses the floor for output and disposal valuation; its screen uses explicitly labelled synthetic sell prices only in demo workspaces. The legacy comparison used by Today remains synthetic. Production previews and saved plan pages show a current floor for the planned quantity, not part of the saved snapshot. Farming and Ledger show a separate minimum for priced, recorded unsold loot, with unpriced lines excluded and counted; realized cash and reference estimates are unchanged. No new events or migrations. See [ADR 0111](decisions/0111-e-vendor-floor.md). Runtime behavior is unverified.
- **My auctions** lists potentially active imported stacks and compares unit buyouts with the latest retained minimum ask in each listing's matching region, ruleset and house. Both observations must be no more than four hours old; inferred and fixture asks never drive comparisons. The minimum ask may be the user's own. Manual relist suggestions and copy/download TSV use a browser setting per workspace (default: 1 copper below the minimum unit ask, with a 1 copper floor). No new events or automatic posting.

- **Sell or keep** classifies observed workspace stacks (optional character filter) using the shared bags/bank/counted-mail rule. Saved production plans, raid prep, reserves and a workspace keep-list protect stock. Plans protect stacks of reagents needed by unticked craft steps. Older plans protect the full snapshot reagent list while any step is open until they are recomputed or saved again. Prices, confidence, freshness, fees and reasons are visible; estimated proceeds with evidence and stacks with unknown proceeds are separate. Vendor values and auction fees require player-entered evidence; fixture quotes are excluded by default. The filtered table exports CSV. A separate [private addon cache](integrations/addon-sell-v1.md) supplies Keep/Post/Vendor advice with live bag presence and no automation. See [ADR 0107](decisions/0107-market-sell-evidence.md). Connector packaging and live addon behavior are unverified.

- **Observed auction outcomes (B-104 baseline)** on Selling and market item detail uses imported Journalator sales, expirations and cancellations over the last 30 days by log time. It shows sold divided by all outcomes and the sample size; the expired share requires at least 10 outcomes for an identified item. Sell advisor shows this history as evidence only. Atlas auction invoices cover sales and purchases but not expirations or cancellations, and are excluded to avoid overlapping Journalator sales. Posted and active listings are not outcomes. Demo workspaces show no estimates. The sample pools markets and prices; no reliable listing-to-outcome link or historical reference supports price-band estimates. Follow-up: verify typed AH return mail or localized subjects for expiry/cancellation, observe them without retaining raw subjects, and capture stable listing IDs for deduplication and price linkage. No addon or event changes. See [ADR 0142](decisions/0142-sell-through.md). Runtime behavior is unverified.

- **Auction outcomes follow-up (ADR 0142):** Atlas auction mail v2 now observes localized expired and cancelled returns, within the same 100-row cap, without retaining subjects or correspondents. New return events are workspace scoped and follow the existing per-character/mail-ID import deduplication. Over 30 days, prefer Journalator per character if it has any outcomes; otherwise count Atlas completed sales and returns if at least one return was observed. The table and advisor show contributing sources. The 10-outcome expiry floor remains; no price-band estimates or in-game actions. Live Forever return-mail detection is unverified.
- **B-101 (implemented, unverified):** Market item detail compares sources and ask references across independently scoped markets, with an informational neutral/faction spread only when eligible prices and a recorded destination cut exist. See [ADR 0269](decisions/0269-collections-progress-and-cross-market.md).

- **Sell-through by price band (ADR 0146):** Market item detail shows the item's outcomes by listing price relative to the lowest ask in the character's market at listing time (≤90%, 90–110%, >110%), with counts and a rate only from 10 outcomes per band. A new `ObservedListingLog` read model retains addon-observed own listings (auction ID and buyout required); Journalator outcomes use Journalator postings. An outcome is banded only if all candidate listings agree; otherwise it is counted as price unknown or no market value. No existing events or addon changes. Gaps: not shown in the Sell advisor, legacy clients without auction IDs/buyouts yield nothing, Atlas returns have no stack size. Reducer replay and live behavior are unverified.

- **Sell-through adjusted value ([ADR 0147](decisions/0147-sell-through-adjusted-profit.md)):** Workshop → Craft or buy and Market → Sell advisor show estimated recovery per listing attempt with a sample size and band/item source, or “Not enough outcomes.” The estimate weights after-cut sale proceeds against the recorded deposit lost on cancellation or expiry; an unknown deposit is explicitly omitted. No fixture values or default rates. Both tables offer opt-in sorting without changing existing margins, proceeds or default order. Production plan previews and Deals are unchanged. Live behavior is unverified.

The local alert inbox supports acknowledgement and snooze. Forecasting can read retained asking prices, not sales. Gaps: no verified live market source, refresh scheduler, rate limiting or retry, large-market paging, separate analytics database, or automatic screener market selection per character.

Settings → Browser notifications provides opt-in per browser and workspace, with separate switches for Agenda, Market alerts and Undercuts. The app watches while a tab is open, on any page, and skips demo and fixture data. Market notifications start after the initial read: new triggered alerts across real markets and listings that become undercut on a fresh comparison, at most once per listing and ask snapshot. Browser delivery is unverified.

### Market presets (B-582)

Market → Prices offers four presets, each with its rule. **Below usual price** and **Moved most this week** use observed prices. **Sells fast** keeps items with at least five observed auction outcomes in the selected workspace in the last 30 days, of which at least 60% were sales. **Your crafts that sell** keeps outputs of recipes observed on characters in that workspace if at least one of the workspace's recorded outcomes for the item was a sale in the same window. This is the player's history across markets in the workspace, not the market's rate or a measure of time to sale. Both filters apply before paging, sort by item name by default, and cannot be copied into saved views because saved views cannot keep the filters. No event or persisted read-model changes. Browser behavior has not been verified.

### MR-M1 — Book and scenario lab (B-460, unverified)

Market → Opportunities → Price Gap Lab uses a fixed synthetic replay with exact divisible/whole-lot acquisition, unverified configurable fee/deposit assumptions, and server-calculated cash and inventory scenarios. Enable with `Market__Opportunities__EnableDemo=true`; default off. No live source, database writes, Chronicle events, game actions or MCP changes. See [ADR 0232](decisions/0232-synthetic-price-gap-lab.md) for the query contract and defaults.

Browser smoke/accessibility checks are deferred to the final integration gate. Live source rights, fees, execution rules and data coverage remain unverified.

### MR-M2a — Own-scan opportunity evidence (B-461, unverified)

Market → Sources shows capabilities and retention/disclosure rights. Dated player-imported asks populate workspace-scoped opportunity history as summary evidence only; exact purchase cost and market-wide depth are unavailable. Unverified providers do not supply opportunity evidence. See [ADR 0233](decisions/0233-workspace-opportunity-evidence.md) for storage and replay. Runtime verification is deferred to integration.

### MR-M6c — Market opportunity MCP reads (B-465, unverified)

The opt-in loopback MCP catalog v1.15.0 adds six workspace-scoped reads for market discovery, overview, item history, depth, source health and candidates. Own scans are not eligible for AI disclosure, so real workspaces can return empty results. Enabled demo workspaces use the labeled synthetic replay. No provider refresh, persistent writes, or changes to `find_deals`; `get_opportunity_plan` waits for MR-M4. See [ADR 0245](decisions/0245-market-opportunity-mcp-reads.md). MCP protocol behavior is unverified.

### Claimed versus free stock (B-398)

**Market → Deals** and **Sell advisor** show free bag and bank stock across active alts and warn before selling against claims. Expand an item to see holdings with observation ages and claims from Never sell, reserves, effective restock targets, unfinished crafts, wanted items and item-holding goals. Claims without quantities are named but not counted. Stale or incomplete inventory shows an estimated range or an unknown upper endpoint; over-claiming is shown separately. The workspace-scoped query derives the balance on read, with no new events or addon changes. Demo workspaces use only demo character observations. The B-392 card is not on this track. See [ADR 0195](decisions/0195-claimed-and-free-stock.md). App behavior is unverified.

### Wanted items (B-364)

**Market → Wanted items** keeps one entry per active owner and observed catalog item, with an optional target and note. It shows the last ask and its source and age (or unknown), flags asks at or below target, and marks items done when observed in the owner's bags, bank or equipment. Open entries feed the existing Screener Watchlist view without adding alerts; Deals and Workshop shopping are unchanged. The optional workspace export section remaps active owners on import, and workspace deletion clears the list. Demo entries reuse existing fixture prices and holdings; no new game data or in-game actions. See [ADR 0170](decisions/0170-workshop-wanted-items.md). Runtime behavior is unverified.

### Own-auction relist worklist (B-367)

**Market → My auctions** lists retained stacks across characters that are undercut, within four hours of their scheduled end, or past it. It ranks by the comparable unit ask × stack quantity, shows the ask’s source and age, and leaves value unknown for stale listings or missing or unusable prices. The price-band column uses existing workspace outcome history; the rate stays unknown below the sample floor. A scheduled end is not confirmation that a stack returned unsold. Relisting is manual; no new events or new price read paths. See [ADR 0163](decisions/0163-a-own-auction-relist-worklist.md).

### Local addon price snapshots (B-325)

Settings previews player-selected files for [Auctioneer Classic Era v1.15.9.2](integrations/auctioneer.md) and [Auction House DataBase WoW Forever v2.8.3](integrations/auction-house-database.md). After explicit version and market confirmation, the adapters record dated asks under their own provider and schema labels via the existing pricing contract. Other Auctioneer builds are unsupported. [ADR 0114](decisions/0114-local-addon-price-sources.md) records the source pins and why TradeSkillMaster is blocked: permission and provenance for local output are unclear, and the desktop/API terms could not be verified. No polling or raw file retention. Schemas were reviewed from source; no player-file validation or runtime check.

### Price source comparison and workspace order

Market item detail compares retained asks and dated references by source, including provenance, age, confidence and a warning for real minimum asks more than 20% apart. Workspace own listings and vendor sell values are separate evidence. Market Sources shows item counts and observation date bounds, and lets a workspace opt in to first-fresh-provider selection for Workshop and skill paths. The previous implicit lookup remains the default; fixtures must be explicitly ranked in custom mode. Deleting a workspace removes its settings, not the shared market feed. See [ADR 0118](decisions/0118-market-price-source-preferences.md) for the exact default and scope. Replay against existing data is pending.

### Alert history (`/alerts`)

Alert history records individual Agenda, Market and Undercut alerts when they are delivered, grouped or held during quiet hours. Existing dedupe keys are scoped to the workspace and category; repeated records do not replace the original. The newest-first list filters by kind, character and acknowledgement. Acknowledging an entry does not change its source or future notifications. Workspace deletion removes the history from reads using the same removal events as other workspace data; it is not physical event-store erasure.

There is no backfill, server-side delivery or offline write queue. An alert can be displayed but not saved if the app cannot complete the write. Demo and fixture notifications are not recorded. Browser delivery, persistence and workspace removal have not been run or tested.

### Notification quiet hours and grouping (B-105)

Settings → Browser notifications adds workspace-level quiet hours and grouping, independent of the existing per-browser permission and opt-in. Quiet hours keep the individual in-app alerts and defer one desktop summary to the next active check outside quiet hours. Bursts of more than three new alerts in the same category can be grouped. Delivery settings are included in workspace JSON and removed from reads on workspace deletion; workspace import does not restore them. Demo workspaces remain excluded. See [ADR 0134](decisions/0134-notification-quiet-hours.md). DST boundaries, cross-tab delivery and workspace export/deletion are unverified at runtime.

## Track C: Farming, Agenda and Ledger (M4)

**Addon import follow-up.** The Farming panel uses the Arc command contracts through the generated `PreviewingAddon.ts` and `ImportingAddon.ts` proxies; neither proxy was written by hand. Browser behavior is unverified.

What is implemented:

- **Farming** (`/farming`): session journal with start, pause, resume, end, loot, raw gold, costs, sales, notes and repricing; logging a finished session with deduplication; realized and provisional value kept apart; gold per hour on active time; route ranking that blends the catalog benchmark with measured sessions and shows confidence. The [addon import panel](integrations/farm-session-import.md) previews completed sessions, confirms one at a time, and shows accepted imports in the live journal. ADR 0030, 0031.
- **Personal loot log** (`/farming/loot-log`): the addon captures a bounded, opt-out log of visible loot windows. Settings imports workspace-scoped records once, with provenance. Farming shows filtered history and observed items by map; shopping lists, raid-prep shortages and item details can show personal sources and rates. No fixture drop table or third-party data. Rates omit incomplete captures and cannot count unobserved kills or opens. [ADR 0113](decisions/0113-personal-loot-observations.md). Not verified in a live client.
- **Drop attempts** (`/farming/drop-attempts`): pick items you are hunting and count attempts from your own imported or hand-logged instance entries, ended farm sessions on a route or area, or attempts added by hand. Shows attempts per character and account, a timeline, and the chance of having seen the item by now (`1 − (1 − p)^n`) only when you enter your own estimate; without one the chance stays unknown. With an estimate the card also draws 100 imagined hunters, shows how many would have seen the item, and gives the attempts needed for a 50% and a 90% chance. No drop rates are shipped. A target is marked obtained by hand or when the loot log shows the item, which is labelled as visible loot rather than a pickup and can be reopened. Included in the workspace export (`dropTargets`, not re-imported) and in workspace deletion; Today shows an optional hint for open targets. No demo fixture: sample farm sessions never count. Gaps: unrecorded runs and entries without an instance name are not counted, each character is counted from its fullest instance source only, no cap on targets, no addon support. [ADR 0119](decisions/0119-drop-attempt-targets.md).
- **B-317 farm-session adapters**: LootAppraiser Reloaded v2 history imports as source-labelled, deduplicated journal entries. Addon estimates per active hour appear separately in the notes; cash, owned loot and Atlas character links are not inferred. Gathering and Kiwi Farm are blocked because their pinned SavedVariables do not retain individual finished sessions. Settings shows the adapter coverage and blockers; see [ADR 0035](decisions/0035-c-pinned-farm-session-imports.md) for source pins and fields.
- **GatherMate2 zone ranking (B-319):** Farming accepts the base SavedVariables file pinned to [GatherMate2 1.52.7](integrations/gathermate2.md). Reimporting identical node data is a no-op. The live ranking uses recorded node counts by map ID and node type ID, filtered by recorded character professions when available; it is separate from the synthetic route estimates. [ADR 0102](decisions/0102-gathermate2-node-snapshot-and-zone-ranking.md). No connector sync or live Forever check.
- **TomTom waypoint export (B-212):** Farming uses the latest GatherMate2 import to preview a nearest-neighbour route from a selected map, node types and starting node. Copy bounded `/way` chunks or download the ordered text. [TomTom syntax and licence](integrations/tomtom.md) are source-verified at v4.5.0-release; see [ADR 0115](decisions/0115-tomtom-waypoint-export.md). Manual route coordinates are not supported. Live Forever verification is pending.
- **Place notes (B-425)** (`/farming/places`): create, edit and remove personal notes by zone, with independently optional 0–100 coordinates. Item and goal cards show their attached notes; player-named rares, vendors and farm spots use filtered place-note pages. Copy a sanitized TomTom `/way` line when both coordinates are known. No map data ships. The `placeNotes` workspace section supports export, restore and add-new merge; `list_place_notes` is read-only MCP. English and Norwegian Bokmål. Recent changes/undo and `/atlas here` capture are deferred (capture needs B-007); [ADR 0209](decisions/0209-place-notes-and-waypoint-text.md) records the future addon shape. Client behavior is unverified.
- **Cached route handoff:** [Send to addon](integrations/addon-route-v1.md) downloads up to 300 ordered waypoints for the guarded `write-route` Connector command. The 24-hour Route cache can be viewed without TomTom; a click adds temporary pins only when TomTom is loaded, and Clear tracks only pins created by Atlas. The API is source-verified at v4.5.0-release; packaging and live Forever validation are pending.
- **LootAppraiser finality fix blocked at the pin**: manual saves and resets write identical history fields, with no persisted completion marker ([ADR 0035](decisions/0035-c-pinned-farm-session-imports.md#finality-is-blocked-at-the-lootappraiser-pin)). First accepted snapshot still wins. Finish the session in the addon and let it write the file before importing.
- **Agenda** (`/agenda`): manual cooldowns and lockouts per character with ready / inferred / not ready / unknown / stale states, shared cooldown groups, reminders with snooze and complete, regional resets, grouping by time or character. The timeline also shows cooldown groups recorded in Professions, with their provenance; only an explicit shared group can suppress a duplicate Agenda timer. [ADR 0032](decisions/0032-agenda-timers-status-on-read-and-unverified-resets.md).
- **Ledger** (`/ledger`): manual realized cash flows with categories and void, farm session cash included, account and per-character totals, unsold loot estimate shown apart. ADR 0033.
- **Recap** (`/recap`, unverified): read-only retrospective for the last seven local dates or a selected ISO week, with Markdown clipboard export. Includes realized ledger cash, completed farm sessions, AutoBiographer moments and quest turn-ins, retained gold observations, recorded browser alerts, manual profession timer records and account imports. The alert block uses firing time, including acknowledged alerts. Missing history is explicit: the sources do not preserve a full gold comparison, overall quest completion delta or cooldown-use history. Added (unverified): a currency-changes block, outgoing mail sent and mail in transit. Currency changes read a new small `CharacterCurrencyHistory` reducer (retained dated balance observations, max 32 per character, removed with the workspace; `CurrencyHistoryInWorkspace`) because `CharacterDetail` keeps only the latest snapshot; a delta needs two observations of the same currency from the same original source, otherwise the row says no change can be derived (a missing row is never zero). Mail sent reads a new `SentMailInWorkspace` query over the existing `CharacterOutgoingMail` log (30 days / 64 records per character; a log that may not cover the period is flagged). Mail in transit reuses `MailInTransitForWorkspace`, filtered to sends in the period, and is the state now rather than at period end. The existing Time played block already covers played time. All blocks are in the Markdown export. Gaps: the new currency history is not in the workspace export and has no demo data of its own; both new read models are not run. Added (unverified): a Goals block and an Auction outcomes block. Goals lists goals added (account goal `DefinedAt`, gold goal `SetAt`), goals first seen reached, goals marked done by the player (`MarkedDoneAt`, kept apart as manual) and goals whose deadline fell in the period and are not reached or done (state unknown is labelled). Goal state is composed on read and no event recorded when a goal became reached, so a new `RecordGoalsReached` command/`GoalReachedObserved` event (new, existing events unchanged) and `GoalReachedLog` read model keep the time Atlas first noticed a goal reached; `GoalReachedRecorder` records it while Today or Recap is open (non-demo only). That time can be later than the real moment, goals reached before this existed or never seen have no time (counted apart), and archived tree goals / closed gold goals are not listed (`GoalMilestonesInWorkspace`). Auction outcomes uses a new `AuctionOutcomesInPeriod` query over the same sources and per-character precedence as the sell-through table (Journalator preferred, else addon mail), with counts per item, the sources named, and no rate below 10 outcomes; demo reports exclude sample outcomes and say so. Both blocks are in the Markdown export, with English and Norwegian Bokmål text.

What is fixture or placeholder data:

- Reference prices (`ReferencePriceTable`) and the loot picker are synthetic. Imported addon bag gains can show observed item names (falling back to item ID) and are not priced.
- The route catalog and its benchmarks (`FarmRouteCatalog`) are synthetic.
- The regional reset schedule (`ResetScheduleFixture`) is an unverified placeholder for US and EU and is flagged "verify" in the UI.

Gaps:

- No specs for these modules.
- No bulk or automatic addon session import. The workspace must already contain the character's account observations.
- No automatic cooldown import; Agenda reads manual entries from Agenda and recorded cooldowns from Professions.
- Ledger reconciliation (A16): suggested duplicate pairs across manual entries, farm-session cash and Market manual trades (same direction and amount, compatible character, within 48 hours). The user links a pair (choosing the counted line) or dismisses it; nothing merges automatically. Lines can be marked as internal transfers between owned characters and leave income and expense totals.
- Auction invoices: while the mailbox is open the addon logs auction-house sale and purchase invoices (`auctionMail`, at most 100, no counterparty, sender or subject). They import once per character and record as ledger lines from auction mail: a sale is the cash the mail delivers (price plus returned deposit minus cut), a purchase is the price. Pending sale notices are listed but not totalled, and suggested duplicates of manual entries go to reconciliation. Posting deposits, expired or cancelled auctions and the exact sale time are not observed. Not verified in a live client.
- No reconciliation of the ledger against observed gold.
- Reminders do not notify outside the open page.
- Instance entries and lockouts (B-314): Agenda retains manual logs and existing observed lockouts. The Forever Atlas addon now exports a versioned party/raid entry log; Agenda estimates instances in the past hour and the next slot per imported source account. The configurable default is 10 per account, **unverified**, based on the Alts Forever README. Read-only SavedVariables upload supports entries and lockouts from source-pinned [Nova Instance Tracker](integrations/nova-instance-tracker.md) and [Alts Forever](integrations/alts-forever.md), and lockouts only from [AltStable](integrations/altstable.md). No live-client verification; the build must generate the Arc query and refreshed import proxies. See [ADR 0103](decisions/0103-instance-entry-import-and-estimates.md) for evidence and limitations.
- Weekly lockout matrix (B-379): Agenda shows saved, unsaved, resetting soon and unknown by instance and active character, with role labels, observation age, and alts last seen unsaved. Only existing imports and manual lockout timers name instances; no regional fixture drives the states. Archived and linked-away characters are excluded. The matrix shows observed hourly entries per account and source and marks Forever's cap **unverified**, without predicting capacity. No addon, schema, event, or fixture change. English and Norwegian Bokmål. Live capture is unverified. See [ADR 0176](decisions/0176-lockout-matrix-from-observations.md).
- Own raid attendance (B-419, unverified): character detail lists the character's own Forever Atlas addon raid entries and active saved raid lockouts by regional reset week. Weeks without a dated capture are counted and shown as **not observed**, never missed. Uses the unverified reset fixture, with no guessed region. English and Norwegian Bokmål; local read-only MCP parity via `get_raid_attendance`. The existing entry row adds an optional raid flag; no new events. Older unclassified entries are not backfilled, and portable workspace snapshot support is deferred. See [ADR 0205](decisions/0205-own-raid-attendance.md).
- Instance entries and lockouts (B-314): Agenda retains manual logs and existing observed lockouts. The Forever Atlas addon now exports a versioned party/raid entry log; Agenda estimates instances in the past hour and the next slot per imported source account. The original default of 10 per account came from the Alts Forever README; B-427 below expands the **unverified** estimate. Read-only SavedVariables upload supports entries and lockouts from source-pinned [Nova Instance Tracker](integrations/nova-instance-tracker.md) and [Alts Forever](integrations/alts-forever.md), and lockouts only from [AltStable](integrations/altstable.md). No live-client verification; the build must generate the Arc query and refreshed import proxies. See [ADR 0103](decisions/0103-instance-entry-import-and-estimates.md) for evidence and limitations.
- Weekly lockout matrix (B-379): Agenda shows saved, unsaved, resetting soon and unknown by instance and active character, with role labels, observation age, and alts last seen unsaved. Only existing imports and manual lockout timers name instances; no regional fixture drives the states. Archived and linked-away characters are excluded. The original matrix showed observed hourly entries per account and source; B-427 below adds the **unverified** cap comparison. No addon, schema, event, or fixture change. English and Norwegian Bokmål. Live capture is unverified. See [ADR 0176](decisions/0176-lockout-matrix-from-observations.md).
- Instance-entry cap range (B-427): Agenda, the lockout matrix, Today and the login route (including both MCP reads) compare the recorded counts over an hour and 24 hours with attributed Alts Forever and Nova fan-site defaults, plus separately configured limits. The Character Hub labels the manual workspace log separately. The time range is **unverified** and is unknown without recent dated evidence. Hourly preference events are unchanged; daily settings use a new event on the same tracker stream. English and Norwegian Bokmål. No live capture. See [ADR 0207](decisions/0207-instance-entry-cap-range.md).
- `/agenda/week` shows seven local days in a chosen IANA time zone, combining timers, reminders, regional resets (still unverified placeholders) and raid plans from their owning features. It can download the week as an `.ics` snapshot; no sync.
- Goal schedule proposal (B-213, ADR 0262; unverified): `/agenda/week` proposes blocks for open goals over the shown days from the player's stated weekly play windows (`play-windows-set`), goal dependencies and deadlines, planned blocks and label-matched timers. Durations come from gold goal farm estimates and collection block lengths; other goals need minutes entered on the page. Each block states why it sits where it does, and the player adds blocks as ordinary week blocks. Not an optimum or a prediction; no specs yet.
- Recurring custom reminders (B-360, unverified): Agenda creates daily, weekly or every-N-day reminders for an account or character, using the entered wall time and IANA zone across DST. Done and Skip once advance the current occurrence; Snooze postpones it without moving the schedule. Retired characters' reminders stay with the original character and are hidden until restored or unlinked. Workspace snapshots preserve the optional rule, pending date and snooze; workspace deletion indexes the new series. No regional reset preset: the existing reset times are unverified fixtures, so the player enters their own time. English and Norwegian Bokmål text. [ADR 0165](decisions/0165-recurring-custom-reminders.md).
- Addon compatibility center (B-312): the connector `addons` command scans an approved AddOns folder for TOC metadata (title, version, author, Interface, declared SavedVariables) and SavedVariables file timestamps and sizes, never file contents. It sends no paths and no realm or character names, and reports accounts as "Account N". The scan has hard limits and marks the report truncated when it hits one. The app sanitizes the report again and judges it against `Addons:TargetInterface` (16001). Settings > Addons shows Interface match, data age, catalog category, overlap, adapter status and recommendations. The preferred Forever TOC suffix is unverified.
- Addon dependency and out-of-date review (B-432, [ADR 0220](decisions/0220-addon-dependency-review-and-backup-card.md), unverified): Connector addon report schema 2 adds declared required and optional TOC dependencies and the newest local file modification. Settings separates missing required folders from incomplete scans and compares declared Interface values to the last dated workspace client probe, separately from the configured target. No upstream availability or load status is inferred. Schema 1 reports remain accepted; their new fields are unknown.
- Adapter drift (B-395, [ADR 0192](decisions/0192-adapter-layout-drift.md), unverified): supported SavedVariables previews and imports refuse a whole file when its pinned shape changes. The preview, compatibility center and shared Data-quality inbox show adapter, expected/actual structure and the last known good import with its age, without inspecting data values in the report. Connector sync and status keep that file separate from other configured sources. Earlier gameplay observations are not overwritten.


- Mail expiry reminders (B-324): the addon `mail` section may carry up to 100 `mails` rows (attachment count, `expiresAt` from days left, money, COD), never sender or subject, and omits the list when any header read fails. Agenda, its week view and the browser notification source share one item composition (`useAgendaItems`), so mail, gold goal deadlines and repair needs notify alike. Agenda shows each character's earliest expiry as "Mail expires", with the observation time and COD. It is stale after 3 days or once the expiry passes, and also appears on `/agenda/week`. Browser notifications are opt-in through the button in Settings and stored per browser and workspace. What happens to returned mail on Forever is unverified.
- Sent mail to owned characters: Today groups retained sends by recipient and shows item units, attached money and inbox observation age without asserting delivery or collection. Agenda and its week view show the recorded send time and unknown return or expiry. These send records do not trigger an expiry notification or enter the calendar export. No demo data added. [ADR 0132](decisions/0132-addon-outgoing-mail.md).

- Auctionator prices (B-311): a user-chosen Auctionator SavedVariables file is previewed, then imported as aged asking-price snapshots (item id and minimum ask only) through the existing market validation and events. The format detector is labelled `unverified-0`. Rejected rows and skipped keys are counted. The user maps each realm key to region, ruleset and house, and nothing is inferred from the key. When scan days cannot be dated reliably, the file time is used and marked `inferred`, never fresh, and never alerts. The opt-in Connector watches new writes with a named local market mapping, a dry-run and hash deduplication. Settings → Data coverage shows the last Connector import that stored asks for the paired workspace. See [ADR 0138](decisions/0138-connector-auctionator-watch.md). Not verified in the live client.

- Journalator Ledger import (B-102): Settings previews and maps legacy or Archivist v1 files. Non-overlapping auction and copper vendor trades feed Ledger cash and per-item Trading P&L; Atlas auction mail wins on overlap. Posting deposit estimates and failures remain evidence. See [Journalator](integrations/journalator.md) and [ADR 0268](decisions/0268-auctionator-shopping-export-and-journalator.md). Not verified in the live client.

- AutoBiographer journey import (B-323): a user-chosen AutoBiographer SavedVariables file is previewed, then imported into a per-character timeline of level-ups, deaths, first zone and subzone visits, quest turn-ins and boss kills. Event kinds were checked against pinned upstream source commit 527bee0. Other kinds are skipped and counted. Re-importing is idempotent because each moment has a key from its content hash and occurrence index. Players and pets are never named, and the addon's player GUID is stored only as a hash. Upstream has no licence, so the parser is our own and copies no code.
### Gold goals

**Not run.** `/ledger` has a Gold goals panel (code under `ForeverAtlas/Goals/Gold/`, [ADR 0034](decisions/0034-gold-goals-composed-on-read.md)). A goal is a player-entered target for all characters or one, with an optional deadline, a pace window (1–90 days) and an optional daily play time. Progress uses the gold last observed by imports; missing observations make the sum a lower bound, and a scope with no observations stays unknown. Pace is the counted, non-sample ledger net over the window. The projected date and needed gold per day or hour are arithmetic, not a forecast. `GoldGoalBook` is keyed by workspace, where `GoldGoalSet` and `GoldGoalClosed` are appended.

- `/ledger` shows a history table per character from `GoldHistoryInWorkspace`. `CharacterGoldHistory` is keyed by the character event source where imports append `CurrencyObserved`. It keeps the latest dated value per UTC day and the 30 most recent days with values.
- The goal panel separately shows the median realized hourly rate of ended, non-sample farm sessions in the goal's scope and pace window. It estimates active farming hours to the target where possible and never adds the rate to ledger pace.
- `/agenda` and `/agenda/week` show tracked deadlines as on track, behind or unknown using ledger-based goal progress. Gold goal deadlines within 24 hours also notify through the Agenda browser notification category.
- Today gives a small ranking boost to eligible positive-return activities in scope of a future goal that is behind, when gold has been observed for every character in that scope. The advisor's existing gold weight controls the boost.

The TypeScript proxies under `Goals/Gold/` are hand-written stand-ins to be replaced by generation. Import replay and the new screens and ranking are unverified.

- Diagnostics (`/settings/diagnostics`): health checks and a redacted support bundle, previewed before saving; the saved file is exactly the previewed bytes. Both endpoints accept only direct loopback requests with no forwarding headers. Bundle creation is a same-origin POST that records `DiagnosticsBundleCreated` server-side; if recording fails, the bundle is still returned and marked unrecorded. Redaction allowlists import sources and versions, bounds input, uses non-backtracking patterns, masks on timeout, and makes a final pass over the serialized bundle. That pass covers account and home paths, URL queries, connection-string tails, and known character names and aliases (up to 2,000 per projection; beyond that, free text is suppressed). Reviewed twice (sol-reviewer, then reviewer on the fix). Compose bridge ingress is unverified.

### B-382: Settings → Storage (unverified)

The read-only view shows local SQLite file names and sizes (including the read-model store) and installation-wide Chronicle event counts by type and source metadata. It does not expose directories, source IDs or payloads. Connector status does not supply WTF backup count or size. Workspace deletion removes read models and records a tombstone; it does not erase Chronicle history in this deployment. No runtime checks were run. See [ADR 0188](decisions/0188-read-only-storage-overview.md). In the source run, Chronicle's data is in a Docker volume ([ADR 0361](decisions/0361-chronicle-data-in-a-named-volume.md)), so Chronicle sizes and event counts are unavailable there. Implemented, unverified.

Before-update backup card (B-441, [ADR 0220](decisions/0220-addon-dependency-review-and-backup-card.md), unverified): paste private `backup-card` output into Settings → Storage for the selected workspace. The English/Bokmål card can be printed or copied as text and shows approved Connector paths, known file sizes and ages, the last workspace export received in this browser, and the manual update routine. No game files are changed; private paths are not sent or retained by the app. No runtime checks were run for B-432/B-441.

Retention and pruning (B-010, B-382; [ADR 0201](decisions/0201-analytical-market-store-retention-and-prune.md); unverified):

- `market.db` is a new analytical SQLite store, projected from `MarketSnapshotsObserved` by the reactor `project-market-analytics`. It holds single observations and, after a prune, hourly and daily buckets with minimum, median, maximum and count. The Storage view lists its size.
- Retention is set per source for the installation (`SetMarketRetention`): days of single observations, of hourly buckets and of daily buckets. Default 90 / 365 / kept. Saving removes nothing.
- The prune preview is a dry run: rows by source, resolution and age, and the number a prune would remove.
- `PruneMarketAnalytics` needs the word `PRUNE` and the previewed row count. It writes the buckets, then deletes rows from the two tables of `market.db` only, in one transaction, and records `MarketAnalyticsPruned`. It cannot reach Chronicle events, read models, goals or ledger rows: the store opens one file, refuses the read-model and Chronicle database paths, deletes only from its two named tables and aborts if the file holds any other table.
- Chronicle events are not erased by a prune. The observations remain in the event log, and the disk space they use is not freed. The page says so.
- Forecasts and backtests read raw observations, then hourly, then daily buckets (as the bucket median at its last observation, marked as an aggregate; confidence drops one step with the reason "aggregated history"). They are no longer limited to 1,500 points per item. Price bands use a bucket only when no recent observation is near a listing, and only when the bucket's lowest and highest ask give the same band.
- Price-history retention runs after startup and daily in bounded transactions, using each source’s rule and requiring persistence rights to keep buckets. It does not append Chronicle events. The item chart shows older hourly and daily buckets separately from observations, with the time and price ranges, bucket size and age. See [ADR 0289](decisions/0289-price-history-retention.md).
- Gaps: connector backup count and size are still not reported; reactor catch-up on an existing installation and the scheduled pass and chart are unverified; no specs. Arc generates the updated proxies on the next build.

### B-117: Local crash reports (unverified)

Settings → Diagnostics has default-off crash capture, a redacted report list with exact JSON preview, copy/save, explicit selection for the support bundle, and single/all deletion. Reports cover unhandled server request errors and browser render/runtime/promise errors after startup. They are app-scoped (not part of workspace deletion), bounded to 50 reports, 256 KiB and 30 days, with no remote destination and no demo fixtures. See [ADR 0135](decisions/0135-crash-reports.md). Browser behavior and container loopback ingress are unverified.

## M8: content intelligence and forecasting (track G)

Design: `docs/design/milestones/m8-content-forecasting.md`. ADR: `docs/decisions/0070-forecasting-price-source-decoupling.md`. The parent integration build is the first compile.

**Implemented (unverified):**
- Content backend: announcements, facts with propose/verify/reject, release reschedule/cancel, audit trail, live timeline, impact graph on read, fixture loader.
- Forecasting backend: baseline models, forecast view per series and horizon (q10/q50/q90, confidence reasons, withheld reason, naive comparison), walk-forward `RequestBacktest` with a live `BacktestRun` list. Chronicle evaluates the run after the request commits. Pending runs can be cancelled and stay in the list as Cancelled.
- `/content` page with Timeline (filters, fact panel with audit, review actions, impact), Forecasts (SVG band chart, model table) and Backtests tabs.
- Forecasts and backtests can explicitly select retained Market (M2) minimum asks, not sales. One series selects exactly one region, ruleset, house, provider and item. The views show the source; missing asks and empty or short history do not fall back to synthetic prices. This only reads stored data and does not enable or refresh a provider.

**Demo/fixture:** the standalone `Fixture market` remains selectable with no Market load. Market's `Offline fixture (synthetic)` is a separate selectable source once loaded and stays labelled as fixture. Forecast content markers use synthetic facts for the standalone fixture and verified, region/ruleset-matched facts for observed markets (B-206; runtime unverified).

**Gaps:** Market history keeps up to 1,500 points per market item and collapses overlapping provider observations at the same instant; Forecasting cannot recover dropped points. Backtests use observation time, not point-in-time ingestion or revision history. Forecast and Backtest series pickers search on the server and return 25 matches at a time. Selective searches can still read multiple batches of retained history; there is no search index. Third-party provider ingestion is unchanged; the `AuctionHouse.tk.gg` adapter remains disabled by default and per-item provider history is not implemented. Audit action is shown as a number; reviewer name is a fixed local label. Cancelling a backtest prevents a later result from being saved but does not interrupt the item currently being evaluated.

**Later additions (unverified):** workspace search across existing read models; an unsaved investment what-if on the Market item page. It shows the source and age of the latest scoped ask and compares user-entered downside, base and upside exits after expenses and fees. It does not model market depth or sale likelihood and does not affect Today. Knowledge corrections (`/content/review`): workspace-scoped proposals against fixture catalog rows with link or observation evidence, manual accept/reject with reasons and audit. Accepted values show beside the original; no catalog or feature recomputes from them yet. Fixed-basket price index (`/market/index`): app-wide versioned baskets of up to 20 weighted items, base period of at most 31 days set to 100, daily median asks for up to 90 days, explicit missing-data policy and coverage per point; asks, not sales.

**B-112 / B-206 follow-up (unverified):** Common materials ships as a fixed versioned default basket. `/market/index` shows index shocks and a hold-gold vs hold-basket simulation with entered listing deposits and sale fees. Content adjustments require an improved paired walk-forward scorecard; otherwise they are scenarios. Agenda reset fixtures and unscoped client calendar sightings are scenario-only. Cold starts may show low-confidence return ranges for same-market catalog peers, never a price prediction. See [ADR 0267](decisions/0267-inflation-index-and-event-aware-forecasts.md).

## Track B: Inventory, Professions and Workshop (M3)

Branch `track/workshop`.

What is implemented:

- **Inventory** (`/inventory`): holdings per character and location with known, stale and unknown states; bags, bank, equipped and mail views; account totals with lower-bound marking; currency per character; observation state per location; reserve and earmark per item (`SetItemReserve`).
- **Professions** (`/professions`): matrix of imported and manual skills; catalog recipes with skill-up colour and assumed chance; mark a recipe known; record a cooldown; record a profession manually; skill path optimizer v1 with segments, materials, candidates, assumptions and gaps.
- **Workshop** (`/workshop`): craft or buy per recipe with reagents and who can craft; production plan with craft steps, transfers, shopping list, blockers and assumptions; shared cooldown choice; vendor, auction or disenchant comparison. Save a named plan for the selected workspace and reopen it from **Saved plans**. Detail shows manual checklist progress, blockers recorded at snapshot time and current bags/bank observations on purchase and reagent rows. Preview the diff before replacing the snapshot; replacement clears manual checks. Plans can be renamed or archived.
- **Demo**: `LoadWorkshopDemo` creates a "Workshop demo" workspace with four synthetic characters, one manual profession, one reserve and one waiting cooldown. It is also offered from Settings and from each empty screen.

**Observed recipes (B-318, unverified):** Opening your own Classic Trade Skill or Craft window records partial recipe books with rank, quantity, reagents, difficulty and cooldown expiry when exposed. Imported recipes form a workspace union with character/time provenance and positive per-character knowledge. Professions and Workshop label observed and synthetic recipes and prefer unambiguous observations (ADR 0104). Production estimates use the observed minimum yield and refuse missing recipe details; skill paths still require fixture skill-up thresholds. No item-name catalog, inferred cooldown duration or shared cooldown group was added. In-client API behavior has not been verified.

**Idle profession cooldowns (B-380):** Workshop shows elapsed ready time for observed cooldowns, distinguishes seen-ready from inferred readiness, and counts active characters without a known observed timer. Today links to the tracker when rows are present. The gross value of one waiting craft uses observed output quantities and the existing auction reference or observed vendor value, with source, age and auction sample count when available. Missed crafts and total lost value stay unknown: the addon provides an expiry, not a full duration or a craft ledger. Archived, linked-away and demo characters do not contribute. No new events or fixture data. See [ADR 0178](decisions/0178-idle-profession-cooldowns.md). Runtime behavior is unverified.

What is demo or fixture data:

- Synthetic fallback recipes, vendor prices, skill-up thresholds, cooldown lengths and disenchant rates come from `SyntheticCatalog` (`synthetic-fixture-v1`), invented and labelled (ADR 0023).
- The skill-up chance between yellow and grey is an assumed linear model (ADR 0025).
- No market source is registered on this branch, so auction prices are unknown and every cost is vendor-based (ADR 0024).

Known gaps:

- Availability of non-bag stock follows one per-workspace policy (ADR 0027, set in Inventory; removed with the workspace on deletion; also used by raid prep readiness). By default a fresh, non-COD mailbox snapshot counts as available to its own character ("in mailbox (snapshot)") in Workshop, comparison, shopping list, Inventory totals and Today, never to other characters without a transfer step. Own auction listings are never available; an optional toggle shows unsold listings as a separate lower-confidence recoverable quantity in Inventory totals that no plan uses. COD is judged per character (any COD row excludes its mail); mail expiry is not considered. Older snapshots without mail or auction sections leave them unknown. Auction escrow, sold-auction proceeds, account and guild storage are not observed.
- In Inventory, select an item, a recipient and 1–10,000 additional copies to plan a manual move. The planner sets the full reserve aside once from fresh bag/bank stock on other characters with matching account alias, faction, region and ruleset. Stale, unknown-age and scope-blocked sources are shown but not allocated. Shortage is against observed stock, not proof that no more copies exist. At most 50 source locations are shown; the shortage includes all matching sources.
- Matching scope is a prerequisite, not permission: per-copy binding, recipient restrictions, realm/mail eligibility, travel time, delivery delay and postage are not verified. No stack splitting, sending, or market depth on the item detail.
- **Mail routing** (Inventory → Mail routing tab): workspace rules route an item id, a hand-entered item list or the reagents of a saved production plan to one character, with an amount each source keeps and a priority. No item categories or ids are shipped. The mail plan is computed on read from observed bags and bank and lists, per source character, item, quantity, bag/bank split and destination with the age of each observation; an unobserved container stays unknown. Items in an imported gear set are never routed (same rule as the Sell advisor). Binding is read per stack ([ADR 0128](decisions/0128-observed-item-binding.md)): stacks observed as not bound are ready to mail, stacks observed as bound read "bound – cannot mail", and stacks whose source does not say read "binding unknown – check in game". An item held in more than one of these states gives one line for each, and the amount a rule keeps is taken from bound stacks first. Only the Forever Atlas addon records binding, and only on a client that reports it, so lines from any other source or an older export stay unknown. Postage is not shown. Rules are in the workspace export (`mailRoutingRules`, not re-imported) and in workspace deletion. Today shows an optional hint when a saved plan has open transfer steps whose material is still observed on another character. Rules can be edited in place (`UpdateMailRoutingRule`; unchanged saves append nothing and the rule keeps its age) and a workspace holds at most 500. A plan-reagent rule sends at most what the saved plan still needs: the snapshot's reagents while any step is open (the rule Sell protection uses), less what the destination's observed bags and bank hold, handed out to sources in listed order; each line reads "needed by plan <name>: N". The workspace item reserve is allocated once in the same source order, with a separate line showing where it stays. Each source keeps the largest of its share, the rule's keep amount and its own restock target. Names missing from the observed item catalog come from restock target names and, in a demo workspace, the synthetic catalog. The Workshop demo defines one cloth rule. Gaps: a partly ticked plan still needs every reagent in full; no specs. [ADR 0126](decisions/0126-alt-mail-routing-rules.md).
- **Mail routing** (Inventory → Mail routing tab): workspace rules route an item id, a hand-entered item list or the reagents of a saved production plan to one character, with an amount each source keeps and a priority. No item categories or ids are shipped. The mail plan is computed on read from observed bags and bank and lists, per source character, item, quantity, bag/bank split and destination with the age of each observation; an unobserved container stays unknown. Items in an imported gear set are never routed (same rule as the Sell advisor). Binding is read per stack ([ADR 0128](decisions/0128-observed-item-binding.md)): stacks observed as not bound are ready to mail, stacks observed as bound read "bound – cannot mail", and stacks whose source does not say read "binding unknown – check in game". An item held in more than one of these states gives one line for each, and the amount a rule keeps is taken from bound stacks first. Only the Forever Atlas addon records binding, and only on a client that reports it, so lines from any other source or an older export stay unknown. Postage is not shown. Rules are in the workspace export (`mailRoutingRules`, not re-imported) and in workspace deletion. Today shows an optional hint when a saved plan has open transfer steps whose material is still observed on another character. Rules can be edited in place (`UpdateMailRoutingRule`; the rule keeps its age) and a workspace holds at most 500. A plan-reagent rule sends at most what the saved plan still needs: the reagent quantities consumed by unticked craft steps, less what the destination's observed bags and bank hold, handed out to sources in listed order; each line reads "needed by plan <name>: N". Each source keeps the largest of the rule's keep amount, the workspace item reserve and its own restock target, and the line names which. Names missing from the observed item catalog come from restock target names and, in a demo workspace, the synthetic catalog. The Workshop demo defines one cloth rule. Gaps: plans saved without [per-craft inputs](decisions/0126-alt-mail-routing-rules.md#open-step-reagent-need) use the full reagent totals while any step is open until recomputed or saved again; those lines are labeled "full plan need (saved before step tracking)"; the workspace reserve is kept on every source, not once; saving an unchanged rule appends an event; the addon mail cache has no keep-reason or plan-need field and its item names still come from the observed catalog only (follow-up, contract unchanged); no specs. [ADR 0126](decisions/0126-alt-mail-routing-rules.md).
- **Mail routing** (Inventory → Mail routing tab): workspace rules route an item id, a hand-entered item list or the reagents of a saved production plan to one character, with an amount each source keeps and a priority. No item categories or ids are shipped. The mail plan is computed on read from observed bags and bank and lists, per source character, item, quantity, bag/bank split and destination with the age of each observation; an unobserved container stays unknown. Items in an imported gear set are never routed (same rule as the Sell advisor). Binding is read per stack ([ADR 0128](decisions/0128-observed-item-binding.md)): stacks observed as not bound are ready to mail, stacks observed as bound read "bound – cannot mail", and stacks whose source does not say read "binding unknown – check in game". An item held in more than one of these states gives one line for each, and the amount a rule keeps is taken from bound stacks first. Only the Forever Atlas addon records binding, and only on a client that reports it, so lines from any other source or an older export stay unknown. Postage is not shown. Rules are in the workspace export (`mailRoutingRules`, not re-imported) and in workspace deletion. Today shows an optional hint when a saved plan has open transfer steps whose material is still observed on another character. No demo fixture: rules are user-entered. Gaps: no rule editing (remove and re-add), no cap of plan-reagent rules at the plan's need, reserves not applied, demo item names fall back to `Item #id`, no in-game mail helper. [ADR 0126](decisions/0126-alt-mail-routing-rules.md).
- **Outgoing mail** (addon → import → Inventory, All holdings and Mail): observes successful sends from the standard compose button and shows unconfirmed attachments as “In mail to …” until a newer complete inbox observation supersedes them or the record ages out. Mail routing and its downloadable cache subtract sent quantities from older bag evidence; schema 2 shows the deduction alongside affected rows. The 30-day, 64-send-per-sender log is included in workspace export and deletion. No demo data or automatic sending. Import round-trip and live Forever behavior are unverified. [ADR 0132](decisions/0132-addon-outgoing-mail.md).
- **Item binding** (addon bags and bank → import → Inventory, Mail routing, Sell): the addon writes an optional `bound` per bag and bank stack when `C_Container.GetContainerItemInfo` reports `isBound`; the importer carries it on `ObservedItem` into the stored bag and bank sections. Absent means unknown and is never read as unbound: older exports, clients without the field, mail, and every other inventory source (BagSync, Syndicator, DataStore, Alts Forever) stay unknown. The Inventory holdings table has a Binding column, the mail plan uses it (above), and the Sell advisor never advises Post for a stack observed as bound (Vendor and Keep advice are unchanged). Root schema stays `1`. Gaps: no tooltip-scan fallback for clients without the field, the demo fixture has no binding, the in-game Sell cache is per item and does not carry binding, the addon changelog is not updated. Whether the Forever client reports `isBound` is not verified. [ADR 0128](decisions/0128-observed-item-binding.md).
- Specializations, trainers and recipe acquisition sources are not modelled; cooldowns can be recorded by hand or imported when the addon observes an expiry.
- **Mailbox handoff:** [Send to addon](integrations/addon-mail-v1.md) downloads one imported source character's observed mail plan. The guarded Connector writes a six-hour-or-shorter cache. The opt-in mailbox panel checks account, character, build and expiry, displays live bag counts when readable, highlights a bag slot for binding-status rows and offers a copyable recipient for ready rows. Schema 2 shows keep reasons, reserve earmarks and held stock, plan need and outgoing-mail deductions, and falls back to plan restock names when observed catalog names are unavailable. Schema 1 remains readable without these details. Mail stays fully manual. No demo plans are exported. The schema-2 write–reload–display flow has not been verified on Forever.
- Skill path: owned stock, reserves and market depth do not constrain the route; net and gross objectives only.
- Reserves are per workspace/item only; they do not allocate stock to saved plans, characters or goals. Holdings hints are observations, not proof of completion or stock allocation.
- Computed and saved shopping lists export as text, CSV (max unit price only from an ask no more than 24 hours old at export time) or an Auctionator import string source-verified against release 357 but not live-tested on Forever. Names come from observed reagent text when available, otherwise item IDs on observed recipes or fixture labels on synthetic recipes; no purchase automation.
- No specs for the optimizer, costing, reserve rules or reducers.

Decisions: ADR 0020–0027. Saved plans were source-reviewed only; SQLite replay/deletion and the browser/export flow have not been verified.

### Secondary and class professions (B-211, unverified)

`/professions` has a **Secondary professions and class skills** panel: an account-wide matrix of who has Cooking, First Aid and Fishing, then per character the skill and maximum, trainer rank, and next training step. It is computed from the same imported and manual profession records as the matrix; there are no new events or stored read models. See [ADR 0120](decisions/0120-secondary-and-class-professions.md).

- Rank caps Apprentice 75, Journeyman 150, Expert 225, Artisan 300 are labelled "Classic Era rule, unverified on Forever". The rank comes from the reported maximum only; without it the rank and next step are unknown.
- Class skills (Lockpicking, Poisons) appear only when a source or manual entry reported that key. They show skill and maximum only.
- Today can suggest "Train <rank> <skill>" (kind `profession-training`) when a currently known skill is within 10 points of its cap. Trainer, cost and requirements are an unknown prerequisite.
- Gaps: the addon reports a skill only from its own Trade Skill or Craft window, so it never reports Fishing or Lockpicking; record them manually. Names are matched in English only. BagSync professions are not read. Which skills Alts Forever includes is not verified. No trainer, cost, requirement or recipe data. The demo fixtures have no secondary profession.

### Recipe vendor sightings and observed professions (B-445, B-447)

Workshop shows what each character saw for sale, including the copper quote, observation age and limited stock at that visit. The addon records recipe-class merchant items only; there is no vendor table or verified link from an item to the craft it teaches. Characters, Workshop and Today list reported profession and secondary lines with their ranks and caps, including unfamiliar names. Legacy imports still work. The client API shapes and app integration have not been verified. See [ADR 0251](decisions/0251-recipe-vendor-sightings-and-observed-professions.md).

### Progress charts (R4-04)

Leveling, Reputation and Professions show the selected character’s retained observations from the last 90 days. The step charts and their accessible tables show levels, observed standing ranks (not estimated reputation points), and profession skill. Missing readings leave gaps; mixed profession sources aren’t combined. Reputation and profession charts default to the first alphabetically named series with recent observations. With the Professions character filter set to All, the chart uses the first character shown in the matrix. There are no new events or persisted read models. Browser behavior is unverified.

### Inventory liquidation estimate (R4-03)

Inventory and character Holdings show possible sale proceeds separately from gold and goal progress. The lower estimate starts at vendor value and uses the workspace's observed sell-through in the matching price band to estimate any gain over that floor. The upper estimate uses the latest ask from the workspace's scans for the selected market, less a 5% auction cut, unless vendoring would pay more. Deposits are not included. The estimate reports price coverage, the oldest dated price used and up to ten contributors.

The estimate covers available observed stock before reserves, including eligible mail attachments; it excludes bound or known untradeable copies, equipped items, listed auctions, guild bank and inbox gold. Missing prices are reported rather than assumed to be zero. Demo data is labelled. English and Norwegian Bokmål; no new events or stored data. Browser behavior is unverified.

### Goal pace in the goal tree (R4-02)

Goals can show whether observed pace is on track or behind a deadline, or show an estimated date range without a deadline. The Behind filter keeps matching goals and their ancestors. Gold uses counted ledger rates, level uses completed-level calendar history, reputation uses comparable recent standings, and profession skill reuses the character's skill pace. Missing evidence is explained instead of assumed; manual and collection goals have no pace. English and Norwegian Bokmål; no new events or stored data. Browser behavior is unverified.

### Profession skill pace and time to target (R4-01)

The Professions matrix and character Professions section show observed points per calendar day, the sampled days and reading count, and an estimated date range for the next open skill goal or the reported cap. The range starts at the latest reading, not today. A drop starts a new observation window; flat or sparse readings and characters with readings from more than one import source show an unknown pace. This is an estimate from existing history, not a prediction of play time. English and Norwegian Bokmål; no new events or stored data. Browser behavior is unverified.

### Item set progress across alts (B-538, unverified)

Addon 0.2.22 reads bounded set names, counts, members and bonus lines from equipped or carried items outside combat. Progression → Item sets shows tooltip age and dated equipment, bag, bank and mail matches by confirmed item ID; otherwise the piece or its location stays unknown. One click adds eligible pieces to the existing gear target board. Demo readings are labelled; live Forever tooltips and app import, replay and UI are unverified. See [ADR 0338](decisions/0338-item-set-progress.md).

### Observed recipe difficulty (B-508, unverified)

The addon reads orange, yellow, green and grey recipe bands with skill and time from the character's own profession window. Workshop prefers a matching observation for the current skill point and distinguishes it from later catalog estimates. The skill-up percentages are planning assumptions, not observed rates. The Forever APIs, app import, erasure and planner integration have not been verified. See [ADR 0308](decisions/0308-observed-recipe-difficulty-bands.md).

## Track E — M1 connector and setup

Implemented the Alts Forever SavedVariables adapter against [pinned public source](integrations/alts-forever.md), synthetic Lua fixture, detected-format preview, and [local companion](integrations/connector.md). The setup wizard is at `/welcome`; Settings shows source history, unknown character mappings, canonical download and confirmed workspace removal. Remote pairing is disabled. Removal is not historic event erasure; see [ADR 0050](decisions/0050-e-connector-and-workspace-retention.md). No client check or app run on this track; verify proxies, import/deletion replay, CLI pairing/watcher/permissions and browser flows during integration.
### Syndicator inventory import (B-313)

A user-chosen `Syndicator.lua` is previewed, then imported in Settings ([integration notes](integrations/syndicator.md)). The layout (`SYNDICATOR_DATA` Version 2, also accepting 1) was read from the published Syndicator release 294 package, because the GitHub repository is not reachable; the licence is All Rights Reserved, so the parser is our own and copies no code. Bags, bank, mail, own auctions and money go through the existing `InventorySectionObserved`, `AuctionListingsObserved` and `CurrencyObserved` events onto characters the workspace already has. The importer confirms which character each Syndicator character is; a single same-name character is only pre-selected. Syndicator stores no observation time, so its sections are partial and undated: the existing section merge lets them fill a container nothing is known about, and never replace a dated observation. Section events now carry an optional `Source` (`syndicator`, `forever-atlas-addon`, `alts-forever`; null on older events) and the inventory read models keep it per container; `SectionProvenanceMerge` lets an undated observation replace an undated one only from the same source, so a newer Syndicator import refreshes Syndicator data. Inventory, the character page and data coverage show the source. `CurrencyObserved` carries an optional list of named currencies (id, name when provided, quantity), imported from Syndicator (ids and quantities only; it stores no names) and shown in the Inventory currency view; the separate currency balances section is described under Character hub below. Guild bank, account-wide bank and equipped items are skipped and counted; guild names and item links are not read. The connector's `discover` lists the file and addon version but does not sync it. The page imports proxies that the next build generates.

### BagSync inventory import (B-313)

A user-chosen `BagSync.lua` is previewed, then imported in Settings ([integration notes](integrations/bagsync.md)). The layout (`BagSyncDB`, database generation `forceDBReset§ = 3`) was read from the public repository at commit `f9c72bc7c6c19ff7bd40258b04c1bfbcbeed0c0c` (v20.52); the licence is All Rights Reserved, so the parser is our own and copies no code. Bags, bank, mail, own auctions, money and named currencies go through the existing `InventorySectionObserved`, `AuctionListingsObserved` and `CurrencyObserved` events with `Source = "bagsync"` onto characters the workspace already has; the importer confirms each character, and a single same-name character is only pre-selected. BagSync's realm label ("Forever PvE" and similar) is shown, never used as a ruleset. Only own auctions are dated, by BagSync's stored `auction.lastscan`; every other section is partial and undated, so it fills unknown containers and is refreshed only by a later BagSync import. Skipped and counted: equipment (BagSync stores no slot), equipped bags, reagent bank, void storage, guild banks, account-wide bank, battle pets. `discover` lists `BagSync.lua`; it is not a sync source. Fixture: `fixtures/savedvariables/BagSync.gen3.lua` (synthetic). **No real BagSync file from a Forever client seen.**

BagSync now imports verified attachment expiry timestamps as undated `MailExpiriesObserved` events (no Agenda reminders without an observation time). Workshop shopping downloads now reuse the preview's optional crafter selection. Neither change has been built or tested.

### Altoholic Forever / DataStore inventory import

Settings previews `DataStore.lua` with any of the five supported module files. It shows blank- and named-realm records separately and requires explicit mapping to existing characters. Bags, character bank, mail attachments, own auctions, copper and currency IDs use the existing per-section events with `Source = "datastore"`; these partial, undated snapshots never replace dated data or undated data from a different source. Verified the layouts in the pinned upstream writers only; copied no addon code. Professions, recipes, reputation, quests and the other DataStore modules are not imported. No released package or live Forever files verified. See [integration notes](integrations/datastore.md) and [ADR 0117](decisions/0117-datastore-inventory-import.md).

### Account import changes (B-371)

The SavedVariables import result and Settings → Coverage show what each character's recorded sections reported compared with the previous batch for that account and addon. The summary includes level, gold, bag/bank/mail units, equipment, professions, quests, auctions, mailbox records and timers. Unchanged, missing and incomplete evidence are distinct; confirmed aliases are grouped under their kept character without merging histories (ADR 0160). Separately mapped inventory imports are out of scope. The result retains preview warnings for skipped/unreadable input; warnings were not persisted, so Coverage does not reconstruct them. The summary links to the Data-quality inbox and is available in English and Norsk bokmål. It reads the existing batch and observation streams; no new events or stored state. Today is unchanged. Browser checks were not run per track brief.

## M9 — AI advisor and application MCP (track H)

Track implementation pending integration verification. Advisor chat stays off until a workspace provider is configured. It previews the selected observations for explicit consent, then returns an AI interpretation with deterministic evidence. Application MCP is independently opt-in, read-only by default and scoped to one workspace; see [local client setup](integrations/mcp.md). Tools read existing workspace projections; demo rows retain their demo flag. Later-module capabilities are listed as planned, not stubbed. MCP client management is deferred. No live provider/MCP calls were run on this track.

B-115 adds local OpenAI-compatible providers, revocable external sharing consent, allow-listed previews and Today-plan evidence. B-116 adds leakage and injection specs; B-482 remains open for execution and integration verification. See [ADR 0275](decisions/0275-ai-gateway-consent-and-egress.md).

[ADR 0210](decisions/0210-advisor-conversations.md) adds opt-in local saving of consented advisor exchanges, with read-only history, rename, delete and explicit Markdown download in `/advisor` (English and Norwegian Bokmål). Workspace export/import and MCP do not include history; there are no new events. Streaming remains deferred because the provider adapters and trust checks require a complete validated answer. Workspace deletion cleans up local advisor history via the existing `WorkspaceDeleted` event. Automatic retention remains deferred. Runtime behavior is unverified.

B-114 extends the read-only MCP catalog with character currencies, outgoing mail in transit, mail routing plans, gold goals, played time and leveling pace, world buffs, notification quiet hours and workspace search. All use the server-validated workspace grant. MCP protocol behavior is unverified. **Follow-up: scan workspace ownership.** Deal finding stays unavailable in MCP because imported scans are keyed by market and cannot be attributed to the granted workspace.

MCP catalog 1.3 adds read-only deal comparisons from workspace-owned scans (superseding the earlier deal-finder restriction), the account goal tree and 30-day Journalator sell-through outcomes. Legacy unowned and other workspaces’ scans remain excluded. Rates require an identified item and at least ten outcomes; comparisons and rates are not profit forecasts. The tools use the validated grant and return clipped, paged observations. Shared content-timeline search results remain untrusted; search audit hashes are grant-salted. Protocol behavior is unverified; see the [ADR 0082 addendum](decisions/0082-h-mcp-workspace-observations.md#addendum-catalog-13).

B-354 adds four read-only MCP prompt templates and the fixed `atlas://workspace/summary` resource in catalog 1.5. Prompts fetch no data; the resource returns the first page of existing gold-goal and played-time observations from the validated grant. No new fixtures. Scoping spec added; protocol behavior is unverified.

B-355 adds `explain_figure` in catalog 1.6: one bounded explanation for a gold-goal ledger or farm component, a storage figure, leveling ETA or a Recap scorecard row. Shared-price quotes, sell-through-adjusted value and feasibility liquid stock are `unknown`; no shared-price read path changed. Added grant-isolation, price-boundary and invalid-ID audit specs; protocol behavior is unverified.

B-386 adds `what_changed_since` and `list_data_gaps` in catalog 1.7. The Today digest and Settings Data-quality inbox use the same workspace queries as the new read-only tools. MCP pages and clips findings, cites sources and ages, and reports shared-market skipped rows as `unknown` without reading shared health. Settings retains those diagnostics. No new events. UI and protocol behavior are unverified. See [ADR 0183](decisions/0183-mcp-hygiene-reads.md).

B-303 adds **Assistant proposals** in `/advisor`: separately opt in to local MCP proposals for one Agenda reminder or manual collection goal at a time. Approve the exact preview to run the existing command, reject it, or let it expire after 24 hours. See [ADR 0081](decisions/0081-h-mcp-write-proposals.md). Protocol, SQLite replay and approval behavior are unverified.
B-394 adds seven screen reads in MCP catalog 1.8: weekly lockouts, idle cooldowns, alt gold distribution, goal tree gaps, the saved alt leveling queue, effective restock gaps (including templates), and activity yield. They use the existing read grant and return bounded observations with dated evidence where available. Idle cooldown values use workspace vendor evidence only. B-394 originally deferred login route and group run prep until their React-only planning or preference-dependent logic could be shared; see [ADR 0196](decisions/0196-mcp-screen-coverage-parity.md). Protocol behavior is unverified.

B-486 closes the group run prep deferral in catalog 1.16.0. It uses the B-401 workspace policy and returns dated plan, checklist stock and timer evidence under the existing grant. Added parity and foreign-character/plan specs; live MCP behavior was not run on this track. See [ADR 0286](adr/0286-group-run-prep-and-ruleset-filters.md).

## M7 — Progression

**B-322 (blocked)**: The pinned AllTheThings addon code is MIT, but redistribution rights for the proposed item-source extract were not established. No dataset or lookup ships. See [ADR 0110](decisions/0110-att-item-source-licence.md).

**Not verified in the UI.** Branch `track/progression` was written without running the UI. Treat its UI behavior as unverified.

**What exists (code under `ForeverAtlas/Progression/`):**

- A static, synthetic fixture catalog with provenance ([ADR 0060](decisions/0060-progression-fixture-catalog-and-scoring.md)) and a `CatalogStatus` read model. All catalog data is fixture data; none describes the real game.
- Gear: custom stat weight sets, target build selection/retirement, upgrade goals, gear plan, upgrade candidates and slot comparison (weighted-sum score, buckets, unknown stays null), and an acquisition graph.
- Gear target board (B-434): add or clear item IDs by character and slot in Progression → Gear. The board compares targets with retained equipment, bags and banks, counts missing separately from unread, and shows dated market asks when observed. Workspace backups carry targets, not the derived evidence. No stock claim, ranking, BiS data or new MCP tool. Source only; UI unverified. See [ADR 0221](decisions/0221-gear-target-board.md).
- Quests and attunements: quest journal and log, manual completion, attunement progress and chains.
- Reputation goals and progress; leveling route with preferences, skip and defer; training needs.
- Raids: plans (create, reschedule, cancel), prep acknowledgement, readiness, content journal; hub overview. Plan readiness links to the character and run in Raid Prep. Selected plans and dated, future lockout reset observations download as a local `.ics` snapshot with UTC start times, stable event IDs and plan cancellation status. No regional fixtures or character names are exported; later changes do not sync. Calendar-client import is unverified. See [ADR 0261](decisions/0261-raid-readiness-and-ics.md).
- Raid prep (`/raid-prep`): workspace-defined item and manual templates, per-character assignments with optional raid-plan links, and readiness from the shared availability rule (ADR 0027): fresh bags/bank plus a fresh, non-COD mailbox for its own character when the workspace policy counts mail (labelled separately), auction listings never counted, stale or unknown observations flagged. Confirmed shortages can be copied as a Workshop-style list; no Workshop state is changed. Agenda/week shows linked prep counts and Today flags incomplete upcoming linked plans. Source only. See [ADR 0061](decisions/0061-raid-prep-assignments-and-observed-readiness.md).
- `ProgressionPage` with hub, gear, leveling, quests, reputation, raids and training tabs.
- Additive import: optional `quests`, `reputation` and `attunements` sections in the addon v1 normalizer, three observation events, and demo fixture data.

**Gaps:**

- No real catalog data or catalog store; no permitted data source chosen.
- The addon exports `quests` (visible log plus completed-quest history) and `reputation`. It does not export `attunements`: attunement quest IDs are unverified, and deriving attunements from completed quests needs a verified catalog. Not tried against a live Forever client.
- Scores omit set bonuses, enchants and gems, talents, caps, weapon skill, conditional effects and simulation.
- No UI check, no CodeScene result recorded here.
- Event and read-model storage layout on SQLite is unverified.

### Forever-only progression (B-321)

Source-only: the addon exports versioned partial Legacy points, Well Rested rank, character challenge completion, and positive library-book quest evidence. Import preview, character detail, Progression and Data Coverage expose these observations with their recorded source and freshness. Original-account Alts Forever points and rank are accepted without a capture time. New-in-Forever classification is blocked on a verified list cleared for redistribution ([ADR 0109](decisions/0109-forever-progression-observers.md)). Live client capture and replay are unverified.

### Addon reputation and client build (B-315, B-326)

The addon exports partial, visible reputation standings, including rows without a faction ID. Progression lists those observations by standing without inferring identities or caps. Data coverage shows the observed client version, build date, Interface, realm, normalized realm, portal, project ID and raw Hardcore/season values when reported. Settings > Addons links to those observations. No probe result assigns a ruleset or flavor. Source only: replay, UI and live Forever, Classic Era and Anniversary APIs remain unverified.

### Quest observations and SavedVariables adapters (B-315)

The existing addon v1 quest export now records visible titles when available and separate observation times for the active log and completion history. Progression lists the per-character client data (including uncatalogued IDs), plus separate undated Questie flags and RestedXP leveling-tracker turn-ins from confirmed, idempotent imports in Settings. Coverage separates the active log and completed history. Guidelime is blocked: checklist and account-wide guide recordings do not establish per-character quest state. No attunement chains were named in the design; fixture chains remain fixture-only. See [ADR 0101](decisions/0101-quest-progress-and-savedvariables.md) for pins, licences and fields. No replay or live-client checks were run.

### Track I — alpha delivery

Added single-machine Compose packaging, publish profiles, a local launcher, stopped-volume backup and isolated restore, opt-in app readiness, release workflow and [operator guides](operations/README.md). The static site is not deployed. Tag builds stage a draft prerelease; CurseForge is separate and off until authorized and verified. No release workflow, fresh install or restore drill was run for this track. Demo data remains synthetic. The package is a developer preview with public security, platform and live-client verification still outstanding.
## Track J: Today advisor (M5)

Today now uses observed NPC sell floors in Workshop advice and Skill Path recovery, with synthetic floors only in demo workspaces and fixture recipe/reagent assumptions still labelled. Live sell advice uses Sell or keep protections and groups known post/vendor estimates above 1g per character, item and outlet; auction estimates include recorded fees and possible lost deposits. Today also shows fresh weighted bag/bank upgrades (alt transfers require verification), separate rolling instance estimates for upcoming raid plans or dungeon/raid lockout times, ready imported recipe cooldowns, and unacknowledged alert counts. Rank/plan preferences and kind filters apply; the app's separate JSON and Markdown downloads include the ranked advice and its uncertainty labels across kinds. The item-only Connector/addon contract is unchanged. Forever progression remains observation-only: a Well Rested reading does not establish a next action.

`/today` now composes Workshop, Professions, Agenda, Farming, Inventory, Ledger and Market data with the observed workspace summary. Includes editable goals, time and cash reserve, tri-state eligibility, deterministic ranking/frontier and session scheduling, explainable evidence and URL filters, duration overrides, bookmark/dismiss/snooze/manual completion and explicit regeneration. The previous generated plan is compared with the preview. Realized cash, estimated loot, fixture catalog values and synthetic farm benchmarks stay separate. For the connector JSON endpoint and key matching, see [ADR 0100](decisions/0100-j-today-ranking-and-export.md).

Candidates reached by a confirmed or rescheduled content fact (effective from 7 days ago to 14 days ahead) get an "Affected by content change" chip and an evidence entry with the source link. Tentative, rejected and cancelled facts are ignored, and forecasts are never read. Scores are unchanged; an opt-in planning preference (default off) orders affected candidates after unaffected ones within a tier. Only fixture impact relations exist.

Recorded evidence can explicitly link one compatible finished, non-sample farm session to a saved farming recommendation. It shows the original estimate separately from recorded cash and estimated loot; no ranking calibration or automatic attribution is performed. Historical provider payloads are not retained. Saved decisions have plan and recommendation permalinks; historical source payloads are not retained. Connector delivery receipts, imported addon advice status and the Settings panel need cross-track integration. No UI runs or accessibility checks on this worktree per track brief; validate generated proxies, replay and endpoint binding in the integration build.

### Login route (B-370)

Today orders workspace characters by near-term mail and own-auction deadlines, ready cooldowns, recorded lockout resets, due reminders, undercut auctions, login-checklist upkeep and ranked Today picks. Each stop links to its evidence, shows its age and includes a labelled time range. The upper estimate is charged against the Today session length; unfitted stops remain visible, and stale characters are labelled and listed last for verification. The route uses saved observations only. Passed scheduled ends from the B-367 relist worklist now add a check on the owning character. A passed end does not confirm an unsold return; stale worklist evidence is only a reason to verify. Existing demo and fixture evidence is labelled; no new events, fixtures, stored route or game actions. Available in English and Norsk bokmål. See [ADR 0162](decisions/0162-today-login-route.md). Browser checks were not run per track brief.

B-400 moves the login route’s evidence composition, ranking and time-budget fit into one live server query used by Today and `get_login_route` (MCP catalog 1.9). It reports unavailable sources separately from empty reads. The tool uses the existing workspace read grant, returns bounded stops with evidence dates and ages, and has no write path. See [ADR 0203](decisions/0203-today-login-route-mcp.md). Group run prep remains deferred. UI and protocol behavior are unverified; planner comparison spec deferred.

### Print and plain-text views (B-375)

The shopping list export, Login route, raid prep (checklist and Group run prep card), Week planner and Mail routing rules and plan have a **Print** and, where the screen had no text export, a **Copy as text** action. Shopping list and the Group run prep card keep their existing copy builders and gain Print only. A print stylesheet in `Design/atlas.css` hides navigation and chrome, switches to dark text on white, outlines chips and alerts so state is never colour-only, underlines links and expands closed details. The copied text uses the same labels, evidence ages, stale and verify marks and demo/fixture labels as the screen. Frontend only; English and Norsk bokmål. Not printed in a browser. Page-level printing prints the whole screen, not only the section whose button was used; browsers without `::details-content` support may still collapse "More reasons" on paper.

### Event prep window (B-435)

Agenda and Today show active and upcoming player-entered windows, or windows copied from unverified client calendar sightings. Each has a place note, lead-time reminder, and a buy list from Wanted with scoped observed ask ranges and their ages. Ended windows leave both prep views but remain manageable in Agenda. Player notes are labelled, never price forecasts. Copy/print and optional Agenda browser notifications reuse existing controls. Portable workspace export, restore and add-new merge preserve the saved windows; workspace deletion clears the view and offline backups include the event streams. English and Norsk bokmål; no fixture events or shipped schedule. See [ADR 0222](decisions/0222-event-prep-window.md). Browser verification is pending.

### Since-last-visit digest (B-334)

Today lists accepted imports, dated timer readiness and expiry, fired and acknowledged alerts, recorded goal milestones, sell-through outcomes and known mail expiries since the previous opening. The first opening of a workspace sets a baseline and shows no digest; the timestamp lives only in this browser, per workspace. The dismissible card can be reopened from the command palette and is available in English and Norsk bokmål. A scheduled timer or mailbox expiry is not game confirmation, and undated goal progress is not inferred. Most sections reuse live Recap and Agenda reads; the auction read shares Recap's aggregation but takes exact instants. No new fixtures, events or server storage. See [ADR 0155](decisions/0155-today-since-last-visit.md). Browser checks are pending.

### Activity yield comparison (B-387)

Today compares realized gold per active hour in a separate, unranked panel next to its estimates. Pick the last 7, 30 or 90 days. Farming shows finished and rated session counts and the observed low–high net cash rate from at least three rated sessions. Each needs at least one active minute and recorded, attributable ledger cash; unsold loot, demo/sample data and retired characters are excluded. Cooldown crafts, auction trading and raid cash show insufficient evidence because existing records do not match active time to realized cash. Available in English and Norsk bokmål. No new events, stored data, imports or exports. See [ADR 0181](decisions/0181-observed-activity-yield.md). Browser verification is pending.

## Track K — Collections and Guide (M10)

**B-209 (implemented, unverified):** Guide shows positive observations by character, known recipes across active alts, catalog-backed gaps only for synthetic coverage, and leads from priced recipe vendors and standings close to Exalted. The separate ATT account cache does not establish game-wide ownership. See [ADR 0269](decisions/0269-collections-progress-and-cross-market.md).

**B-320 (adapter only)**: Guide previews and imports the supported Era/Forever AllTheThings collection caches. It shows the latest accepted file per user-entered account alias, with character/account category counts, saved IDs, and observation time. The MIT pin and exact fields were verified from upstream source; live client files, persistence and the UI are not tested. Catalog evaluation remains open. See the [integration notes](integrations/allthethings.md) and [ADR 0105](decisions/0105-att-collection-observations.md).

`/guide` tracks workspace collection goals with manual acquisition, offers a labelled demo-only collectible source catalog, and plans shared runs against a single-session or seven-day time budget. The weekly plan uses user-selected dates and a time zone; each run is charged once and each goal is credited at most once. It fills days in order rather than optimizing the whole week.

Guide also shows positive mount journal observations from compatible addon snapshots, grouped by account alias and observing character. Journal IDs are not mapped to goal IDs, so manual progress and the planner are unchanged. Live Forever client support remains unverified. Reset, cooldown, lockout, and deadline data do not inform the planner. Verified catalog sources, multi-character scheduling, broader progression and profession coverage, localization, accessibility auditing, and community contributions remain open.

### Accessibility (M10)

`/settings/accessibility` stores per-workspace reduced motion (system/on/off), contrast (standard/high), text scale (100–200% in 25% steps) and time format. The theme applies them app-wide; with no workspace or no saved choice, the app follows the OS. The shell has a skip-to-content link and visible focus outlines. English is the default UI language; Norsk bokmål is available and the migration status is under [Web localization (B-215)](#web-localization-b-215). No screen-reader, keyboard or 200% zoom audit has been run.

## Character hub (`/characters/:id`)

The character page now composes compact sections from existing read models: Today recommendations, holdings (bags, bank, mail, auctions), professions and cooldowns, completed quests, observed lockouts, hand-logged instance entries, mail expiry and ledger cash flows, above the existing AutoBiographer journey. Each section shows its top few rows, an explicit "No data imported" or "Stale" (over 7 days) state, and a link to the owning page. Progression (`?character=<id>`), Today (`?character=<name>`), Agenda and Agenda week, Inventory, Professions and Ledger (`?character=<id>`, shared `Characters/Filter` select and removable chip) filter by character on the client; absent, they show everything. Workspace-wide parts stay unfiltered: inventory totals and reserves, ledger account totals and categories, week resets and raid plans, agenda instance tracker and regional resets. Sections read the workspace-wide queries and filter on the client; no backend query, event or proxy was added. Not accessibility-checked: field names follow the C# records.

### Character and session journal (B-499)

Characters links to a private journal with workspace-wide search and a character filter. Add, edit, delete or pin plain-text notes with optional tags, activity labels and a recorded farm session. The latest pinned note appears on the character page and in the local digest and recap; it is not included when copying a recap. Recent changes can undo journal edits without exposing note text in its listing. Private backups restore notes into a new workspace; selective merge, support bundles, diagnostics, Advisor and MCP do not include them. English and Norsk bokmål. The demo workspace has one clearly labelled synthetic journal note. Browser verification is pending. See [ADR 0300](decisions/0300-character-and-session-journal.md).

### Spec and talent snapshot (B-413, ADR 0215)

The addon saves the client-reported active loadout or spec name, points in client tree order, and capture time when any of these values are available. Character detail and the Group run prep card show the retained reading and its age in whole days, labelled unverified. Missing names, points or readings remain unknown. Imports and workspace restore/merge can record a newer, different reading; reading the same name and split again does not refresh the retained app date. No roster role suggestions or changes, no new talent tables and no MCP change. English and Norwegian Bokmål. Real-client API signatures and events remain unverified (B-007). See [ADR 0215](decisions/0215-spec-and-talent-snapshot.md).

### Login checklist (B-329)

The character hub shows one login checklist; Today shows the same checklist in a compact, expandable entry when a character is selected (even if that character has no ranked actions). Rows link to Agenda, Professions, Storage or the Today evidence drawer. The checklist reuses Agenda's readiness, pending reminders, mail expiry and repair threshold, reads live `CharacterStorageCapacity` for bags, and shows up to three applicable Today picks. Near-full means five or fewer observed free bag slots (keyring excluded); missing or partial capacity stays unknown. Mail uses the existing 24-hour warning window and expired or stale snapshots prompt a check, not a claim about what happened to the mail. Each row shows the age of its evidence, or unknown; over seven days is stale. Today picks use the oldest dated input, not the time advice was computed. New Today links use character IDs; existing unambiguous name links still resolve. English and Norsk bokmål are available. No new game data or completion state is collected; advice driven by fixtures is marked.

### Currency balances (ADR 0139)

Character detail shows non-copper balances with observed ID, name and maximum when present, age, and source. Characters lists account totals by region and ruleset, with coverage and oldest dated evidence; unlisted amounts are unknown, not zero. Syndicator contributes positive quantities by ID; BagSync adds its stored name where available. The addon imports its existing partial visible-list export independently of `money`, now with optional name and a positive modern-API maximum. Workspace snapshots preserve the currency section and provenance, and deletion removes it with the character model. The adapters' pinned layouts are documented; live Forever API availability and real client files are unverified.

### Equipment audit

The character hub shows lowest observed durability, slots below the repair threshold, confirmed empty slots, and missing enchants only for selected slots with a known zero enchant ID. Available raw item levels and enchant IDs are shown per equipped slot. The threshold defaults to 25%; it and the enchant slot list are browser-local preferences for the workspace. Agenda and its week view surface a character's observed “Repair needed” without scheduling a date, marked stale after seven days. Audit inputs come from the extended `EquipmentObserved` import; older snapshots leave the extra fields unknown. Not verified in the live Forever client.

### Observed gear upgrades

The character hub shows the top scored deltas and links to Progression → Upgrades. Create an empty workspace scale or edit an explicitly labelled example, then assign a scale to a character. The advisor compares base stat scores per slot against observed bags/bank and other characters’ equipped gear; other characters’ rows are marked “May be soulbound.” Slot and level must be known to compare a holding; missing stats, uncertain variants and unobserved equipment stay unknown. The detailed view shows holding and stat observation ages. Addon item catalog v3 carries client stat tokens and available armor, and still imports v2. The demo includes synthetic vest and robe observations. This is not a class, proficiency, trade, enchant, set-bonus or whole-loadout check. No live Forever verification yet. See [ADR 0112](decisions/0112-observed-gear-upgrade-advisor.md).

### Gear sets (ItemRack, Outfitter)

Progression → Gear shows a read-only Gear sets panel for the selected character and imports that character's `ItemRack.lua` or `Outfitter.lua` after a preview. Each set keeps its name, slot → item id pairs and source addon; the files record no save time, so it is shown as unknown beside the import time. Items are matched by id against the character's observed equipment, bags, bank and mail, and otherwise marked “Not found in observed bags/bank”. The Sell advisor keeps any stack whose item is in a gear set of the workspace (“In gear set <name>”), and Progression → Upgrades names the selected character's sets on matching items. The workspace export carries the sets; portable import does not restore them. Workspace deletion removes them. Outfitter outfits flagged as stored in the game's equipment manager are skipped. Formats verified from pinned source only; no fixtures or live-client verification. See [ADR 0122](decisions/0122-gear-sets-from-itemrack-and-outfitter.md), [ItemRack](integrations/itemrack.md) and [Outfitter](integrations/outfitter.md).

### Pawn scale tags

Progression → Upgrades can preview and paste a Pawn v1 tag as a new workspace scale, or copy an existing scale's mapped weights back out. Unmapped stats and template metadata are listed and ignored; missing weights are not inferred. The addon compatibility catalog records text exchange only, with no Pawn SavedVariables or connector adapter. Verified from pinned source, not exercised in game. See [ADR 0116](decisions/0116-pawn-scale-tag-exchange.md) and the [Pawn mapping](integrations/pawn.md).

### Data coverage

`/settings/coverage` (linked from Settings, Today and the character page) shows characters × observed sections (bags, bank, mail, auctions, equipment, professions, lockouts, quests, reputation, currency, client build, mounts) with completeness, age, the character's latest import source and the seven day stale rule from `freshness.ts`, a workspace summary, and per-gap in-game guidance in the addon README's wording. It composes the existing queries and a workspace-scoped Connector scan projection client-side. Auction mail is shown as not exposed (only per-invoice records are kept, not the section's completeness or time). Alts Forever, Syndicator and AutoBiographer have no observation data; Auctionator shows market-feed freshness and the paired workspace’s last Connector import separately. Inventory, auction and currency cells show the per-container source recorded with the observation (null for events recorded earlier); other sections still show the latest import batch's source.

### Data-quality inbox (B-331)

**Settings → Data-quality inbox** and its navigation badge share one live list for the selected non-demo workspace. It links unmapped characters to mapping, uses the Data coverage seven-day rule and refresh guidance, and groups observed item, quest and faction IDs absent from their catalogs by character and kind (with a count and up to 20 example IDs). Coverage is joined from existing character read models; there is no new stored inbox. Adapter ages use comparable file-write times from the latest Connector addon inventory for the same reported account, not server import times. Skipped-row issues show positive counts already persisted for the latest successful shared market batch per source and market; preview-only counts (such as Journalator, Syndicator and BagSync) and importers without stored counts are not shown. The inbox and revised language note are available in English and Norsk bokmål. Browser verification is pending.

## Setup checklist

A setup checklist on the last `/welcome` step and in Settings > Setup lists each step as done, to do or not applicable, with why and the next action. It is derived from existing reads only (workspace, addon compatibility report, import history, character directory, notification state, directory section times). Per detected third-party addon it shows the adapter status from `AddonCatalog` and an import link (`ImportPath`) or a no-adapter note. Auctionator, AutoBiographer and Syndicator / Baganator are now marked `Supported` there. It can be dismissed per workspace in this browser. The generated `KnownAddon.importPath` proxy field is expected from the next proxy generation.

### Goal-driven onboarding presets (B-335)

The last `/welcome` step asks what the player wants to do first: level an alt, earn gold, level professions, get raid-ready, or collect. Before applying, the player sees the objective and preferred Today activities that would change, plus the first setup steps. Skip leaves the workspace unchanged; Settings → Setup can run the picker again. Applying uses the existing planning preferences command, keeping other settings and exclusions. The goal checklist links to existing imports and feature pages and the Data-quality inbox. The checklist choice is remembered per workspace in this browser; saved Today preferences remain editable and workspace-wide. Navigation is unchanged because there is no goal-based navigation preference. English and Norwegian Bokmål. See [ADR 0157](decisions/0157-onboarding-goal-presets.md).

## Accessibility audit (B-214)

Static audit of shell, design components and Today/Characters/Agenda/Economy/Settings; the shell was already largely compliant. Added live-region roles in `QueryState`, an OS reduced-motion CSS fallback, and a few missing names. Token contrast passes AA, so no values changed. Manual screen-reader checks and a Farming audit remain. See `docs/design/accessibility.md`.

## Group run prep card (B-378)

Raid prep and the link on Today open a read-only card for an active character, with an optional raid plan or recorded instance. It shows observed level, equipment and repair flags, linked and general raid-prep stock, Restock targets (including any player-entered reagents), recorded lockouts, profession cooldowns, character gold and the saved workspace planning reserve. The stock sections are not added together. Ages and evidence gaps are visible; missing lockouts do not imply availability, and repair cost is not observed. **Copy as text** leaves out gold amounts and requires the player to paste by hand. English and Norwegian Bokmål; no new stored data, fixtures, events or in-game actions. Live behavior is unverified.

## Raid prep to Restock (B-361)

On an assigned checklist, **Add items to Restock** copies the player-entered item requirements to that character's restock profile, with or without a linked raid plan. Higher targets, existing notes and unrelated items are kept. Follow the character link to see bags and bank observation age and the restock shortfall; incomplete observations do not produce a guessed shopping quantity. Known shortfalls use the existing shopping outputs. Archived and linked-away characters are skipped. Copied targets persist independently of the raid and round-trip through the optional `restockProfiles` workspace section; the bridge adds no portable raid assignments, new events, fixture consumables or in-game actions. See [ADR 0167](decisions/0167-raid-prep-to-restock.md). Live behavior is unverified.

## Class and role restock templates (B-381)

Inventory → Restock supports named templates of observed catalog items for a class, a player-assigned role, or both. All matching active characters inherit the targets, including new alts; archived and linked-away characters are excluded. Personal targets override templates per item, and the highest matching template quantity wins otherwise. Workspace backup and import carry template definitions separately from personal profiles; merging templates into an existing workspace is unsupported. No shipped item lists or new fixtures. English and Norwegian Bokmål. See [ADR 0185](decisions/0185-class-restock-templates.md).

## Restock consumption estimates (B-372)

Inventory → Restock shows the observed weekly depletion range and sample count per character and item, with estimated days of cover at the target and beside the shortfall for fresh, comparable stock. Rates are withheld until three eligible decreases are observed. Increases are not use; matching mail, auction and trade evidence excludes changed intervals and is counted separately. Archived and linked-away characters are excluded. This is derived on read from existing import history, with no new events, fixture data, or in-game actions. Sparse or incomplete history can leave a target without an estimate, and unobserved transfers can still look like consumption. English and Norwegian Bokmål. See [ADR 0175](decisions/0175-restock-consumption-estimates.md).

## Combat log consumables and deaths (B-426)

Progression → Raids can import a player-selected `WoWCombatLog.txt` after explicit consent. The local streaming parser retains only bounded own-roster facts and their raid context, not the raw file or other participants. Player-entered rules classify consumable uses; the raid view shows measured uses and boss attempts, with partial logs marked. Own-character death observations are available for B-415 without a dependency on that feature. Inventory → Restock shows a separate dated combat-log sample and does not adjust stock-depletion rates, saved targets or shopping quantities. Workspace backups, restore, add-only merge and deletion include the observations. English and Norwegian Bokmål; no MCP change. The included sample is synthetic; Forever's file format is unverified (B-007) and a consented real sample is still needed. Live behaviour was not verified. See [ADR 0217](decisions/0217-combat-log-consumables.md).

## Restock targets (Inventory → Restock)

Per character, the player sets target quantities for any items (reagents, ammunition, food, potions, anything) with an optional note, and can apply the same list to several characters. Atlas ships no item lists: items are picked from the observed item catalog or the observed inventory, or entered by ID. The Restock tab shows target against bags and bank separately, the age and completeness of each observation, and the shortfall; it is unknown unless bags and bank are both completely observed. "Add shortfall to shopping list" opens the existing text/CSV/Auctionator export for the known shortfall, and the Workshop addon shopping export has a checkbox that adds the selected character's shortfall to the same document. The Sell advisor keeps stacks up to the target ("Restock target"). Today shows an optional hint, naming the next linked raid plan when there is one. Profiles are exported and restored when the workspace file identifies their characters, and removed with the workspace. Gaps: no restock-only addon export, no demo fixtures, no character hub section. Not verified in the live client. See [ADR 0125](decisions/0125-restock-targets.md).
## Web localization (B-215)

Settings → Display lets users opt into Norsk bokmål or follow the browser (System); the default and fallback are English. The choice persists in this browser like theme mode. Layout, navigation, command palette and shared Design defaults use typed Arc catalogs. No new fixture data. Characters and Inventory are migrated (typed `charactersText.ts` and `inventoryText.ts`/`storageText.ts`/`outgoingMailText.ts` catalogs, locale-aware relative times, copper and quantities); other module copy is tracked in the localization guide; server and addon messages are unchanged. Not exercised in the app. See the [localization guide](design/localization.md) and [ADR 0124](decisions/0124-arc-web-localization.md).
## World buffs (Agenda)

**Unverified on Forever.** Agenda has a World buffs section showing, per character, the Classic Era world buffs a source recorded with the remaining duration at that observation, and the timer events (drop, yell, NPC killed, Songflower picked) an addon recorded with their age. Every row is labelled "observed at <time>, may be stale"; nothing is counted down and no next drop or cooldown is predicted. Sources: a NovaWorldBuffs SavedVariables import (layout verified from the pinned 3.51 Wago release, licence not established, reference only) and a small Forever Atlas addon observer (`worldBuffs` section, version 1, read at login and logout). Workspace export and deletion cover both read models. No alerts or Today hints. Not run, and never exercised on a Forever client; whether Forever has these buffs is unknown. See [ADR 0123](decisions/0123-world-buff-observations.md) and the [NovaWorldBuffs note](integrations/novaworldbuffs.md).

## Time played & pace (Progression → Leveling)

The addon's optional `playedTime` section records level and experience snapshots at login, logout and level-up, and total and this-level played time whenever the game reports it (`/played`, or the opt-in once-per-login request in the addon settings, off by default; chat output is not suppressed). The import appends `PlayedTimeObserved` per character. Progression → Leveling shows a "Time played & pace" panel: per character the latest total, time on the level, when it was observed, the last observed login and XP per played hour, the workspace total with a count of unknown characters (per account when there are several), and a level timeline for the selected character. Values from two `/played` observations are exact as of those observations; values approximated from observed login sessions carry an Estimate chip. A character without a `/played` observation shows Unknown. Recap has a "Time played" block with the difference between observations in the period. The read model is removed with the workspace and included in the workspace export. Demo: invented snapshots for two demo characters; the third stays unknown. Gaps: not run; no specs; every client API used is unverified on Forever; pace at the level cap is diluted; no per-level XP table is shipped, so pace across levels needs observed bar sizes. See [ADR 0127](decisions/0127-played-time-and-leveling-pace.md).
## Market deal finder (ADR 0130)

- Added: `ForeverAtlas/Market/Deals` (below vendor, below typical, craft spread; preferences commands and read model),
  a Deals tab on the Market page with watch and exclude actions, one Today hint, export and deletion coverage.
- Blocked: flip candidates. No local scan source retains per-listing depth.
- Gaps: deal preferences are exported but not imported; the deposit is not subtracted from the gap.
## Connector WTF backups

The local Connector implements `backup`, `verify`, and guarded `restore` for one explicitly configured WoW install and account at a time. It copies allowlisted WTF files into bounded, timestamped SHA-256 snapshots with retention. Restore needs both confirmation and acknowledgement that WoW is closed; it verifies the snapshot and makes a separate safety copy before replacing anything. Settings → Backups provides local CLI instructions only. No demo data or app-side listing. Cross-platform confinement, manifest rejection and recovery after a partial restore have not been exercised. See [setup and recovery](integrations/connector.md#back-up-and-restore-addon-settings) and [ADR 0129](decisions/0129-connector-wtf-backup.md).

## Global search (B-113, ADR 0133)

The command palette (Ctrl/Cmd+K) now searches the selected workspace: pages and characters in the browser as before, and from two typed characters items (observed catalog and holdings, with holders and observed quantity), recipes, gold goals, quests, reputation factions, content timeline facts and watchlist items through one bounded server query, `SearchWorkspace` (`ForeverAtlas/Workspaces/Search/Finding`). Results are grouped by category with arrow/Home/End/Enter navigation and link to existing screens. The query filters by workspace on the server and stores nothing; no new events. Hits from a demo workspace or a fixture catalog carry a "Sample data" chip. New text is in `layoutText` (English, nb). Gaps: collection and reputation goals are not searched by name (IDs only), gear/raid plans/alerts/ledger entries are not searched, results open the screen without selecting the row, no specs. See the [Search README](../ForeverAtlas/Layout/Search/README.md) and [ADR 0133](decisions/0133-global-search.md).

### Where is it? (B-332)

Select an item hit (click or Enter) to expand its answer in the palette. It lists observed holdings per character and location with age and partial/stale labels, imported gear-set membership, matching outgoing mail not superseded by a complete inbox observation, workspace reserve and selling keep rule, and the markets where the item is watched. Transit is unconfirmed and is not counted as stock. Missing holdings or ages remain unknown. The latest eligible ask is per unit for the selected market scope, with its source and age; fixture asks are excluded from real workspaces and distinctly labelled in demo. The card retains the item hit’s existing Inventory or Market destination.

`WhereIsItem` is one on-demand, workspace-scoped query over existing read models and the pricing contract. It writes nothing and does not perform live price discovery. Copy is in `layoutText` (English, nb). Arc generates the `Answer.ts` proxy during the integration build.

### Command palette actions (B-328)

Ctrl/Cmd+K now has a searchable **Actions** group. Enter opens the existing forms for adding a reminder or gold goal, logging a completed farm session, or recording a ledger entry. A valid character filter or character detail page prefills character scope; account-wide actions still work without a character. **Switch character filter** uses the page's filter where supported, or opens Inventory with that filter. **Copy recap** opens the existing date/time-zone and copy controls, with the existing sample-data label and copy status. Workspace-dependent actions show why they are disabled without a workspace; switching the filter also requires a character. Forms still require an explicit save, and no destructive action is exposed. English and Norwegian Bokmål; no new commands, events, or fixtures.

### Saved views (B-336, ADR 0159)

**Save current view** on Today, Agenda, Inventory or Progression pins the page's URL filters to the workspace's sidebar and the palette's **Saved views** group. Rename or delete a view from the sidebar; deletion asks for confirmation. Restoring a view drops unrecognized parameters and marks missing-character views unavailable rather than opening a different character. Names and filters stay in this browser; they are not synced or included in workspace export/import. English and Norwegian Bokmål; no new fixture data. See [ADR 0159](decisions/0159-saved-views.md).
### Keyboard map (B-344)

Press `?` for the shortcut dialog and Escape to close it, or expand **Keyboard shortcuts** in the command palette for the same list. `/` opens the palette with focus in search; `g` followed by a page letter jumps to a shipped screen (for example `g t` Today, `g a` Agenda, `g i` Inventory, `g m` Market). Global shortcuts are suppressed inside editable fields and focused dialogs. Settings → Display can turn off character-key shortcuts in this browser without disabling Ctrl/Cmd+K. English and Norwegian Bokmål; no workspace data or fixtures. See the [shortcut map README](../ForeverAtlas/Layout/Shortcuts/README.md).

### Character identity links and archive (B-348, ADR 0160)

The Characters page has a **Character links and archive** panel. It suggests pairs of entries that may be one character after a rename, realm transfer or faction change, and the player confirms or dismisses each one; nothing is linked automatically. A confirmed link keeps the earlier entry, takes the later one off the roster and records later imports of it on the kept character. Links can be undone. Characters not observed for 30 days can be archived and restored; an archived or linked-away entry is left out of the roster, Today, account totals and holdings, and keeps its observations. Suggestions also appear as rows in the data-quality inbox. Workspace export and import carry links, dismissed suggestions and archive marks.

[ADR 0281](adr/0281-linked-observations-and-workspace-log-merge.md) adds active-query filtering and read-time alias history, with source-only specs for the alias view and merge routing. Gaps: command and suggestion coverage is still missing; a character can only be archived from the 30-day list, not from its own page; existing rows have no first-observed time until replayed, so they are suggested only as the earlier entry.

### Character roles (B-362, ADR 0169)

The Characters page supports assigning and filtering by main, banker, crafter and farmer. Characters can have more than one role. Mail routing suggests bankers for item rules and crafters for saved-plan inputs; the restock editor defaults to a banker when no character is chosen; main is a login-route tie-breaker. Archived and linked-away characters do not contribute roles. Optional workspace export/import preserves assignments, including inactive ones, and workspace deletion removes them with their character. No custom roles, new fixtures, inferred roles or in-game actions. English and Norsk bokmål; browser checks were not run per track brief. See [ADR 0169](decisions/0169-character-roles.md).

### Alt gold distribution (B-365, ADR 0173)

**Ledger → Alt gold distribution** compares each active character's last observed gold with the optional reserve the player sets. The view shows observation age, completeness, roles and character-scoped goal needs. Only complete, dated balances contribute to surplus or shortfall. Suggestions prioritize banker donors and crafter recipients in the same known realm, region and faction, keeping different rulesets separate. Characters without realm evidence are labelled and excluded from suggestions. Suggestions do not verify transfer eligibility or fees and never send or record gold. Demo observations are labelled and kept separate; no new fixtures. Reserves round-trip through the optional `characterGoldReserves` workspace section and are removed with the character document on workspace deletion. The Restock editor now keeps its default character when roles change, preserving unsaved edits. English and Norsk bokmål. See [ADR 0173](decisions/0173-alt-gold-distribution.md).

## Workspace import (ADR 0136)

Settings → Workspace data → **Import workspace…** reads a portable workspace file, shows what it would record (counts per section, warnings, sections this version does not know) and, on confirm, creates a **new** workspace and opens it. Merging into an existing workspace is a separate mode (ADR 0161, below). Slice: `ForeverAtlas/Workspaces/Workspace/Import/` (`PreviewWorkspaceImport`, `ImportWorkspace`, `WorkspaceImportFile`, `WorkspaceImportPlan`).

- **Restored:** characters with their exported sections, item catalog, world buff timer events, drop targets with hand-counted attempts, gear sets, restock profiles, mail routing rules, deal thresholds and excluded items, notification quiet hours and grouping. Each entry passes the validator of the command its screen uses and becomes that command's event.
- **Not restored (not in the file):** observed mail, auctions and other sections outside the account snapshot, goals, saved production plans, reservations, ledger entries, corrections, notes, import history, alert history, watchlist, advisor state, connector pairing, browser-local settings. Re-import SavedVariables into the new workspace for observed data.
- **Left out with a warning:** restock profiles and mail routing rules whose character the file does not identify (every file written before `characterIdentities` was added to the export), mail routing rules that follow a saved plan, gear sets whose character is missing or ambiguous.
- **Guards (review amendments in ADR 0136):** loopback, same-origin and body-size checks before the body is read; per-section caps before deserialization; 100 000 event cap; conflicting character identities and per-character invalid drop-attempt corrections refuse the file. Observed outgoing mail and currency balances in the account snapshots are restored as exported. 16 MB cap, schema ≤ 2, demo exports refused, one invalid entry refuses the whole file, the same file imported twice resolves to the same workspace and records nothing more.
- Whether the Arc command pipeline forwards `EventForEventSourceId.Occurred` (used to keep entered-at times) is unverified; if it does not, restored entries show the import time.

### Player-authored farm routes (B-531)

Implemented, unverified ([ADR 0327](decisions/0327-player-farm-routes.md)). Farming can save immutable definitions, link a journal session to a specific version and show median/best realized rates from the player's recorded cash. Candidate estimates stay separate and sample routes do not populate the route book. A bounded JSON preview imports definitions as new routes; private workspace backups retain history and session links. No addon or TomTom cache output: the hand-entered waypoints are text, not map coordinates. Replay and browser flows have not run.

### Farm session backups (B-015, B-317, B-412; ADR 0226)

Portable workspace JSON includes active-roster farm sessions (manual and addon-imported) with dated timing, loot, notes, realized cash, recorded valuations and observed coin movement by cause. Reports with no matched own character and sample sessions stay out. Restore and add-only merge warn about unavailable owners and do not append duplicate sessions. Workspace deletion clears the live journals and backup index. No addon format change. An export/restore/merge rehearsal is pending. See [ADR 0226](decisions/0226-farm-session-backups.md).

## Mobile views (B-217, partial)
Round 4 (ADR 0290, not verified in a browser): data tables collapse to labelled cards below `sm` on Today, Agenda (lockout matrix, attendance, resets), Inventory, Market screener, Workshop shopping list, and Progression raid prep, journal and gear; reputation controls fill the width. Shared `CardTable` and `stackedRowsSx`; desktop layout unchanged.
Shell (drawer, compact topbar, full-screen palette), Today, Agenda list and Characters directory have reduced small-screen layouts; approach and remaining modules in `docs/design/mobile.md`. Not verified in a browser.

## Auction scan workspace ownership (ADR 0141)

Manual Auctionator, Auction House Database and Auctioneer imports record the selected workspace; Connector Auctionator imports record the paired workspace. `DealsForWorkspace` filters owned scan histories on the server and supplies Today's deal hint. Market → Deals, shared prices and coverage keep their existing behavior. Legacy scans and fixture refreshes do not supply owned deal evidence. No advisor tool or workspace export support for owned scans yet. Replay and two-workspace behavior are unverified. See [ADR 0141](decisions/0141-scan-workspace-ownership.md).
## Goal tree (B-210, B-343; ADRs 0143 and 0164)

- Added: `ForeverAtlas/Goals/Tree`. A **Goals** page (`/goals`, Play group) holds a player-authored tree: goals with sub-goals, "waits on" dependencies, owner characters and an optional deadline. Events on the workspace event source: `account-goal-defined`, `account-goal-renamed`, `account-goal-edited`, `account-goal-linked`, `account-goal-completion-marked`, `account-goal-archived`. Reducer `GoalTree`; composed read model `GoalTreeOverview.GoalTreeInWorkspace`.
- Edit details changes a goal's measure, owners and deadline in place. Current progress is recomputed without losing the goal's first-reach history, and a changed deadline can alert again. Workspace export/import carries the current authored values. See [ADR 0164](decisions/0164-edit-goal-details.md).
- Original measures: an existing gold goal (observed coin), character level, reputation standing, profession skill (import or manual entry), items held in available stock, an existing collection target (its acquired mark), or manual. A missing observation leaves the goal "Not observed"; the player's own mark reads "Marked done", apart from "Reached (observed)".
- Next steps for open leaf goals that wait on nothing: links to Ledger, Farming, Progression, Professions, Inventory, Market item page, Workshop, Guide and import, with the observed shortfall where one is known. No game data is added and nothing is done in the game.
- Today shows one hint line while a goal is ready to work on.
- [Addon Goals v1](integrations/addon-goals-v1.md): a manual API export and Connector writer cache open goals for one imported character plus workspace-wide goals. The read-only Goals tab shows the overview's observed progress, shortfall, owners, deadlines and up to five text hints per goal. Demo exports are refused. No companion download button or automatic refresh. Source only; the write/reload/display flow has not been run.
- B-343 adds a command validation spec.
- Steps link to the exact row (B-359); each open leaf goal with a plan-backed shopping or production step also gets an "Open the shopping list" link to the saved plan. The overview now also observes reputation state, so a reputation import refreshes goal progress at once ([ADR 0290](decisions/0290-mobile-cards-and-goal-step-links.md), unverified). Remaining gaps: no shopping list is computed per goal; played time is not a measure.

### Account and gold goal deadlines

**Agenda → Week** now shows dated account-tree and gold goals on their deadline day with state and known shortfall. The Agenda notification category adds approaching, observed-reached, and passed-deadline alerts; each condition is deduplicated per goal and workspace using the existing delivery and history paths. **Settings → Browser notifications** controls the approaching lead (default 3 days). Reached alerts reuse the Recap milestone log; the shared recorder now runs throughout the app for the selected workspace instead of on Today and Recap only. The initial log is not replayed as alerts. Demo workspaces do not send alerts. See the [ADR 0143 addendum](decisions/0143-goal-tree.md#addendum-agenda-deadlines-and-alerts). Browser verification is pending.

### Goal tree gaps (B-358, ADR 0168)

- Dated account goals appear in the main Agenda timeline with their current state and a link back to Goals. Agenda, Week and deadline alerts skip archived and linked-away owners; a deadline assigned only to retired characters is not shown as workspace-wide.
- The optional **All sub-goals done** measure makes a parent complete when it has at least one direct sub-goal and all of them are done. It updates on read, does not record an observed milestone, and leaves existing goal measures and manual marks unchanged.
- Find existing item goals and pick items for new or edited goals by retained catalog name. Goals still store an item ID, which can be entered even when its name has not been observed. No game data or actions added.
- Source only. See [ADR 0168](decisions/0168-goal-tree-gaps.md) for replay, export/import and deletion behavior.

## Merge a workspace export into an existing workspace (B-347, ADR 0161)

Settings → Workspace data → **Import workspace…** now asks where the file goes: a new workspace (unchanged) or the open workspace. For the open workspace the preview compares each section by identity (new / already there / different) and the player chooses per section: skip; import (observed data, newest observation stands); add new entries (drop targets, mail rules, gold and account goals, reminders, watchlist, collection goals; differing entries keep the workspace's version); or, for settings, add new and keep mine. Take the file's is offered only for notification delivery, planning, accessibility and goal deadline lead. Nothing is removed. Slices: `Import/MergePreviewing` (`PreviewWorkspaceMerge`), `Import/Merging` (`MergeWorkspaceExport`); comparison in `Import/WorkspaceMerge.cs`; ledger event `WorkspaceExportMerged` and read model `WorkspaceMergeLedger`.

The merge command reads the workspace as an advisory snapshot (`[Unprotected]`); the injected workspace index, merge ledger, goal tree, gold goal book, collection goal book and four workspace-keyed settings models guard the append, and the goal sections and those settings are compared from them. The ledger records what was written and left out per section. A section that wrote an entry is closed for that file: there is no partial retry, and the result says left-out entries were not merged and can be added by hand or merged from a new export. A merge that writes nothing is refused. Ids and batch ids carry the file's fingerprint. Confirmed identity links are applied to every character lookup, so nothing is placed on a retired alias. The export reader returns over-limit sections as data and the download answers 409.

[ADR 0281](adr/0281-linked-observations-and-workspace-log-merge.md) adds world buff timers and the loot log, with source-only merge specs. A differing id-keyed entry cannot be taken from the file, and neither can a differing setting other than the four guarded ones. Characters cannot be merged while a character on either side has no account alias. A demo workspace takes no merge. Goals named differently in the two workspaces become two goals.

## Merge the remaining player-entered sections (B-388, ADR 0191)

A merge into the open workspace now also takes planned week blocks, character roles, character gold reserves, wanted items, restock templates (B-381) and character identity decisions. World buff timers and the loot log merge add-new under [ADR 0281](adr/0281-linked-observations-and-workspace-log-merge.md). Code: `Import/WorkspaceMerge.cs` (`ComparePlayerEntries`, `CompareIdentityDecisions`, `Placed`, `Lands`) and the builder's section files.

- **Week blocks:** add new only; a differing block keeps the workspace's. A block for a character the workspace archived or linked away is left out, never moved.
- **Roles and gold reserves:** add only where the character has none; a differing value keeps the workspace's. Read as an advisory snapshot.
- **Wanted items and restock templates:** add new, and optionally take the file's version of a differing entry. `WantedList` and `RestockTemplateBook` are injected, so the append is guarded. An entry whose item is not in the workspace's catalog (or the catalog section of the same merge) is left out; a template is never saved in part.
- **Identity decisions:** add new only, never suggested. Nothing is unlinked, restored or re-pointed. A decision that contradicts a link the workspace holds is shown as differing and not recorded. `CharacterIdentityLedger` is injected.
- Entries land on the character the workspace resolves through confirmed links. Caps refuse the section as over limit (500 wanted items, 30 templates, 5,000 dismissed suggestions, the week block import limit).
- No new events. Six new left-out warning codes, shown in English and Norwegian.
- After review: the preview is planned by the same code as the merge for the choices shown (`WorkspaceMerge.Read`; `PreviewWorkspaceMerge` takes optional `Choices` and the screen asks again on each change), so it reports what is written and left out per section. A section over its cap is marked and offers only skip. Repeated week blocks in a file are one entry. A merge resolves its identity decisions first and enters nothing for a character it retires. No link from or to an archived character. A file holding a linked alias and its kept character is no longer refused.

Gaps: not run; no specs (the merge has no spec harness yet). Roles, reserves and archive marks are not guarded reads, so a value set between the read and the append can be replaced for that character. Differing roles, reserves and week blocks cannot be taken from the file.


## Export and import of saved plans and currency history (B-389, ADR 0200)

The workspace export has two new optional sections, `productionPlans` and `currencyHistory`. Code: `Exporting/SavedPlanExport.cs`, `Exporting/CurrencyHistoryExport.cs`, `Import/WorkspaceImportProductionPlans.cs`, `Import/WorkspaceImportCurrencyHistory.cs`, `WorkspaceMerge.ComparePlayerEntries`.

- **Saved plans:** the plans that are not archived, as last computed, with step inputs, ticked steps and the snapshot time. An import records the snapshot as the file holds it and prices nothing again. The plan keeps its original date and is marked as restored on the plan page and in the plan list until it is recomputed. Character ids are remapped; a plan naming a character that cannot be placed is left out whole.
- **Currency history:** up to 32 dated observations per character, replayed in a new workspace with their observed times and sources. The balances a character holds now are never changed by the history.
- **Merge:** saved plans merge as add-new only (same name, recipe, quantity, market and crafter is the same plan; a differing one keeps the workspace's), with the 1,000 plan cap shown in the preview and plans for retired characters left out. Currency history is not merged and is listed as such.
- **Events:** no new event type. `PlanSaved` has one new optional property, `RestoredSnapshotAt`.
- Older files without the sections import as before. Path caps are in `WorkspaceImportLimits`; the export is withheld above the plan caps and when the file would record more than the 100,000 events one import holds.
- After review: a history observation is only treated as already replayed when its rows match the current balances; a restored plan can be recomputed to clear its mark also when the fresh plan is identical; plan quantities, per-item totals and money are range-checked on import; a merge reports plans left out for a missing or retired character through the builder's warnings.

Gaps: archived plans and the rename and recompute history are not exported. A mail routing rule that follows a saved plan is still left out by an import. A workspace's archived plan is not compared in a merge, so the file's copy of it is added as new.
## Workspace export completeness audit (ADR 0136)

Audited what the workspace export and import round-trip. No code change. Character currency history is restored only as its newest snapshot (the export holds the latest `currencyBalances`; older retained snapshots are not exported). Workspace-owned auction scans are deliberately not exported; re-import the scan file into the new workspace. Not round-tripped: saved production plans and their step inputs and AI privacy settings (goals and the player settings listed below have since been added). Crash report settings are app-scoped by design. The full table is in [ADR 0136](decisions/0136-workspace-import.md). Docs only; nothing built or run.
## Inventory → Storage (ADR 0144)

A workspace-scoped, read-only advisor shows bag and bank freshness per character, observed poor-quality vendor candidates and known candidate value, plus partial-stack and surplus hints. Reservations, unfinished Workshop reagent needs, restock targets, gear sets, and mail routing matches protect items from vendor advice. The links open the existing Market Selling and Inventory mail plan tabs for the same workspace. Storage does not sell, delete, move, or route items.

- **Unknowns and follow-up:** Bag and bank capacity and free slots are not retained by current observations; the addon uses slot counts to scan but exports occupied stacks only, and the DataStore adapter drops the slot metadata it sees. Capture per-container capacity and free slots with provenance and completeness in a future observation-contract change. The item catalog cannot establish that an item has *only* vendor value; missing quality, vendor price, or max stack size stays unknown. Aggregate-only imports cannot prove individual stacks. Hints are not guarantees that stacks can be combined or mailed.
- **Demo and verification:** The existing demo holdings render as sample data and exercise observed quantities and missing evidence; no new fixture or synthetic prices, capacity, or stack sizes. The `Advising.ts` proxy is generated by the integration build.

## Bag and bank space planner (B-496, ADR 0298)

Inventory → Storage has a character-specific plan with bag-family and bank slots, freshness and observed subtotals. It ranks manual consolidation, need-based alt mail, supported vendor or auction sales, and banking suggestions. The character header shows a linked badge for five or fewer recently observed general-purpose slots free. English and Norwegian Bokmål; the labeled demo uses existing observations. Estimates do not reserve space, assume mailbox room or add together. Aggregate-only inventory cannot prove a freed slot. No new events, fixtures, or addon changes. See [ADR 0298](decisions/0298-b-bag-and-bank-space-planner.md).

## Stock age (B-506, ADR 0307)

Inventory → Storage → **Stock age** ranks bag and bank observations by estimated value where supported. It shows how long a per-item count was observed unchanged, ending at the last comparable import. Open an item for that character's retained priced listings and the workspace's B-104 sell-through bands. Partial, undated, stale, and unpriced evidence stay visible without becoming known-empty or current. The demo reuses sample stock, without real valuations or listings. No addon changes or new events. English and Norwegian Bokmål; browser behavior is unverified. See [ADR 0307](decisions/0307-stock-age.md).

## Item timeline (B-507, ADR 0315)

The item entity card and Inventory detail open a timeline of retained bag, bank, mailbox and auction counts by character, location and source. Comparable changes show nearby Ledger, mail and auction evidence. A single exact, location-specific movement can be a possible match; other changes remain **unexplained** even when related activity is present. The demo shows sample counts without real movement evidence. No new events or addon changes. English and Norwegian Bokmål; replay and browser behavior are unverified. See [ADR 0315](decisions/0315-item-timeline.md).

## Mail routing capacity guard (B-363, ADR 0166)

Inventory → Mail routing compares the combined planned stacks from all senders with each recipient's observed general-purpose bag and bank free slots. It shows the age independently for each container and moves short or unknown routes out of **Ready to mail**. Bank space is only a prompt to clear bags; actual mailbox capacity is unknown. Archived and linked-away characters are skipped as senders and recipients. Warnings are in English and Norwegian Bokmål; there are no new events, fixtures, or addon protocol changes. The addon export does not enforce destination capacity. See [ADR 0166](decisions/0166-mail-routing-capacity-guard.md).

## Load demo — account goals and storage

New Demo workspaces seed a five-goal sample expedition with observed level progress, a manual completion, a dependency and a deadline. The sample storage covers a poor-quality vendor item, partial stacks across two characters and stock above a restock target. Existing demos are not backfilled. See [demo coverage](design/demo-coverage.md).

## Known build risks (static audit, no build run)

A read-through of the merged integration found no duplicate event type ids, duplicate type names within one namespace, duplicate DbSets, conflict markers, duplicate TS object keys or imports, or en/nb catalog gaps, and the addon TOC matches the Lua files on disk. Items left for the first real build:

- Tracked, previously generated proxies (for example `Forecasting/Baselines/Viewing/Viewing.ts`, `Characters/Roster/Detail/Detail.ts`) predate queries that screens now import (`SearchSeries`, `CurrencyBalancesOnCharacter`, `CurrencyTotalsInWorkspace`). The next build regenerates them; if a name is missing afterwards, the query signature in C# is the cause.
- Several record names exist in two namespaces (`CatalogItem`, `MarketKey`, `PlanId`, `UpgradeCandidate`, `AgendaTimer`). Only a file that imports both namespaces would be ambiguous; not checked beyond using-directives resolving to a declared namespace.
- Symbol and member references between slices were checked only by namespace and type name, not by member signature.
- Second static audit (after 35 slice merges since 37c292c, no build run): no conflict markers, duplicate ADR numbers, event type ids, type names per namespace, record parameter/member clashes, en/nb catalog gaps, Lua locale gaps, TOC omissions, or ambiguous same-name types were found. Two duplicate `responsive` import lines (GoldGoalsPanel.tsx, RecapPage.tsx) were merged into one. Hand-merged `PriceBands.cs` Summarize overloads, `Outcomes.cs` `MinimumOutcomes`, `RecapPage.tsx`, `recapPeriod.ts` and `PaletteSearch.tsx` were read and look consistent, but call-site signatures were not type-checked; the first real build may still surface errors there.

## Goals in workspace export and import (ADR 0136)

Workspace export now writes open gold goals, collection targets (with manual acquired marks), reputation goals, gear upgrade goals and the goal tree (ADR 0143); workspace import restores them into the new workspace with fresh goal ids, mapped characters, per-section caps, the commands' own validators and a preview line per kind (English, Norwegian Bokmål). Goals for characters not in the file, and tree goals linked to them, are left out with a warning. Closed, superseded and archived goals and event history are not exported. Whether the pipeline keeps `Occurred` is unverified. Details in [ADR 0136](decisions/0136-workspace-import.md).
- **Capacity addendum:** Own-addon bags/bank section v2 now retains dated per-container capacity, free slots and known bag types independently of item observations. The advisor shows per-character totals only where supported, keyring and special bag evidence, and separate freshness for bags and bank. Existing occupied-slot rows support stack hints; aggregate-only inputs do not. Older exports and previously seeded demo workspaces have unknown capacity; newly loaded demos include both observed and unknown capacity. Live Forever APIs remain unverified. Adapter capacity (Syndicator, BagSync, Alts Forever, DataStore) and capacity in workspace export are follow-up.

## Storage insights on Today and MCP (ADR 0148)

Today shows characters with five or fewer observed free bag slots (only when totals and freshness are known), plus counts of vendor candidates, items with partial stacks across locations and items with surplus. The signal links to Storage and has English and Norwegian Bokmål text. Recap stays period-based. MCP catalog 1.4 adds `get_storage_advice`: paged bag capacity and storage advice scoped to the validated grant, with unknown capacity left unknown. Both reuse the Storage advisor; demo data is labeled and no new fixtures are added. See [ADR 0148](decisions/0148-storage-insights.md).

## Addon observation self-check (B-337)

`/atlas stale` (or `/fatlas stale` if another addon owns `/atlas`) reports missing or more-than-seven-day-old local snapshots on the current character. It checks enabled, supported sections, reads separately timed quest and Forever progression observations independently, and prints manual refresh steps based on Settings → Data coverage where available. No gameplay actions, SavedVariables changes, companion caches or fixtures are involved. No live-client run on this track.

## Addon observed sell hints (ADR 0149)

The Sell Advisor exports a character-scoped cache of up to 100 items with supported historical price bands, observed sell-through, sample size and an as-of time. Connector writes it explicitly or via opt-in sync refresh; the addon displays it in Sell and item tooltips on login or manual reload. Demo/fixture evidence is excluded and missing, insufficient, mismatched or stale data stays unknown. The cache has no in-game action path. See [setup and format](integrations/connector.md#cached-sell-hints). App and live-client behavior were not checked on this track.

## Addon alt holdings tooltips (B-338, ADR 0152)

Inventory exports recent bags, bank, mail and auction observations from the selected character's workspace account, excluding demo data. Connector writes the scoped cache on request or via opt-in sync. After manual reload, item tooltips show up to four other characters with observed counts and age, only when no known alt-inventory addon is loaded. The export is capped at eight characters and 100 items; the cache and observations age out after 24 hours. English and Norwegian Bokmål. No in-game actions or live-client verification on this track. See [setup and format](integrations/connector.md#cached-alt-holdings).

## Addon hub holdings search (B-353)

**Where is it?** searches the scoped B-338 cache in Atlas hub by item ID or locally observed item name. It shows counts by alt and location (bags, bank, mail and auctions), with cache and observation ages. Missing or expired holdings stay unknown. The read-only search uses no shipped item data and defers to known alt inventory addons. English and Norwegian Bokmål; no Forever client verification on this track.

## Addon login Agenda and cross-alt tooltips (B-351/B-352, ADR 0204)

Agenda v2 exports bounded upcoming dates and B-329 checklist evidence for imported active characters on the selected account and exact build. Connector and addon still read v1. The dismissible, opt-in login panel replaces the Agenda chat count and shows this character's upcoming timers, mail and checklist with cache age. Minimap and B-339 broker tooltips share a five-row cross-alt summary with evidence ages; the broker text retains its cached 24-hour count. English and Norwegian Bokmål. No client runs; Forever frames and broker displays remain unverified. See [ADR 0204](decisions/0204-addon-agenda-cache-v2.md).

## Estimate-versus-outcome scorecard (B-330, ADR 0153)

Recap ends with an "Estimates versus outcomes" panel, per Monday–Sunday week in the Recap time zone, for the 12 most recent weeks with evidence. It compares only estimates that were saved before their outcome. **Today farm estimates:** saved farm plan steps beside the finished session the player linked to each, as estimate (saved midpoint) against an outcome range from recorded net cash to cash plus estimated unsold loot, with per-hour rates and the outcome as a share of the estimate. **Farm loot:** loot sold after its session ended, valued at the end-of-session valuation, beside recorded net proceeds. Each row shows its sample size; under 3 pairs or sales it shows "Not enough evidence" instead of a comparison. It is composed on read from existing events; no new event or stored read model, and no ranking reads it. Demo workspaces and sample sessions are excluded and no fixtures were added. English and Norwegian Bokmål. Gaps: non-farm Today steps, whole-plan ranges and farm route ranking rates are not scored because no outcome or no estimate is persisted for them; the per-step estimate is a midpoint only; not in the Markdown copy. See [ADR 0153](decisions/0153-estimate-versus-outcome-scorecard.md).

## Connector generated-cache refresh (ADR 0145)

`sync` can copy current exports into any of the nine generated addon caches. It is opt-in per cache, requires the paired app to confirm a non-demo workspace, and runs after imports and on a configurable interval. Identical output is not rewritten; expected failures are isolated to the affected caches. `status` and `doctor` show the last recorded replacement per cache. No fixtures or addon code changed. Players still export current data and use login or `/reload` to load the files. See [Connector setup](integrations/connector.md#refresh-generated-caches-during-sync). No live-client run on this track.
- **Capacity addendum:** Own-addon bags/bank section v2 now retains dated per-container capacity, free slots and known bag types independently of item observations. The advisor shows per-character totals only where supported, keyring and special bag evidence, and separate freshness for bags and bank. Existing occupied-slot rows support stack hints; aggregate-only inputs do not. Older exports and demo holdings have unknown capacity. DataStore / Altoholic Forever supplies undated free slots for the main bank only; Syndicator, BagSync and Alts Forever supply no verified capacity. The advisor shows the source beside capacity freshness, and undated capacity does not replace dated evidence. Workspace export does not carry capacity; re-import SavedVariables to restore it. Live Forever APIs remain unverified.

## Player settings in workspace export and import (ADR 0136)

Workspace export now writes open reminders, sell thresholds and keep items, the watchlist with alert bands, price source preferences, planning preferences, per-character leveling preferences and accessibility preferences, each section only when non-empty (schema version 2, no event type change). Import restores them with capped arrays, the commands' own validators (validated before anything is left out), duplicates refused, and new reminder ids; reminders and leveling preferences for characters not in the file are left out with a warning. A price source this installation cannot rank refuses the file. AI privacy settings, advisor credentials and crash report consent are not exported (app-scoped, security-sensitive). Preview lines in English and Norwegian Bokmål. Details in [ADR 0136](decisions/0136-workspace-import.md).
- **Capacity addendum:** Own-addon bags/bank section v2 now retains dated per-container capacity, free slots and known bag types independently of item observations. The advisor shows per-character totals only where supported, keyring and special bag evidence, and separate freshness for bags and bank. Existing occupied-slot rows support stack hints; aggregate-only inputs do not. Older exports and previously seeded demo workspaces have unknown capacity; newly loaded demos include both observed and unknown capacity. DataStore / Altoholic Forever supplies undated free slots for the main bank only; Syndicator, BagSync and Alts Forever supply no verified capacity. The advisor shows the source beside capacity freshness, and undated capacity does not replace dated evidence. Workspace export does not carry capacity; re-import SavedVariables to restore it. Live Forever APIs remain unverified.

## Gold goal feasibility (B-333, ADR 0150)

For each open gold goal with a deadline ahead, the gold goal row on Ledger shows an advisory deadline verdict: on pace, may fall short, behind pace (with the gap per day as a range) or not enough evidence. The verdict compares the required gold per day with the realized ledger pace across 7-, 14- and 30-day windows that recorded history covers, each shown with its cash-flow count. Beside it, never added to it: the range of realized farm rates from ended sessions with the hours per day farming alone would need, and liquid Sell advisor stock as a range (sell-through adjusted low end, proceeds scenario high end) with what the requirement would drop to if it sold. The goal tree row of a linked gold goal shows the verdict line. English and Norwegian Bokmål.

Sample ledger lines, sample sessions and fixture quotes are excluded; demo workspaces are labeled and add no new fixtures. Gaps: computed on read rather than live, so a price import alone does not refresh the stock figure; play time per day is not observed, so farm rates give hours needed rather than a daily amount; evidence floors are display choices. See [ADR 0150](decisions/0150-gold-goal-feasibility.md).

## Committed gold (B-397, ADR 0199)

Goals shows account and active-character balances, gold claims with input ages, and ranges for overlap, counted claims, free gold and over-commitment against observed gold. Alt gold distribution links to the panel. Same-owner gold goals share the largest floor; sharing that floor with reserves and reusing character floors for account goals are separate scenarios. Restock purchases (including templates) use ask/reference bands, unfinished craft shopping uses saved estimates, relist candidates use recorded market deposits, and ready mail routes show unpriced postage. Spending adds to floors. Unknown balances are excluded and counted; missing costs leave the upper end open. No new events or demo fixtures. English and Norwegian Bokmål.

Gaps: B-350 has no stored affordability plan on this branch; postage is unobserved, and older reserves may be undated until updated or replayed. Refresh to reread evidence; estimated costs do not guarantee availability or transferability. See [ADR 0199](decisions/0199-committed-gold.md).

## Recap comparison and personal records (B-342)

Recap compares the selected range with the preceding equal-length range in the selected time zone, showing both totals and sample sizes. It omits the delta when either period has no data. Personal records show the best recorded finished ISO week for realized net cash, active farming time, levels gained, measured played time and recorded quest turn-ins. Both blocks are included in the English and Norwegian Bokmål Markdown export. Sample/demo evidence is excluded; no new fixtures, events, streaks or notifications.

These are recorded totals, not estimates for unobserved activity. Played time requires two usable `/played` readings within the range, and an open fixed-range view may need refreshing at week rollover for the ledger record. See [ADR 0154](decisions/0154-recap-comparisons-and-records.md).

R4-08 (#223) adds a workspace-wide Personal bests panel: realized gold per active hour from ended, non-sample farm sessions; the largest counted sale after ledger reconciliation; the fastest completed level supported by consecutive `/played` level starts; and the highest recorded net gold in a finished ISO week in the selected time zone. Ties retain their own dates and source links. Demo workspaces are labeled, sample cash is excluded, and records dated after the last workspace Recap visit are marked new using browser-local storage. No new events or persisted read models.

## Character leveling ETA (B-341, ADR 0156)

The character hub and Progression → Leveling show played-time and calendar-time ranges (with medians and separate sample counts) to the documented Forever level cap of 60. The estimate uses up to five recent completed-level intervals per clock: `/played` readings for played time and dated Forever Atlas or AutoBiographer level-ups for calendar time. Fewer than two usable intervals on a clock leaves it unestimated. No XP tables or partial-level adjustments. If the observed level contradicts the cap, the panel defaults to the next level and accepts a higher target for that view. English and Norwegian Bokmål.

New demo seeds include labeled synthetic observations; existing demos are unchanged. See [ADR 0156](decisions/0156-leveling-eta.md).

## Alt leveling queue (B-368, ADR 0174)

Progression → Leveling lets the player choose, order and remove active characters in a workspace queue. Rows show the observed level and its age, ADR 0156 ETA ranges when supported by the samples, and the latest observed total `/played` or unknown. Demo rows remain labeled; no new fixture data is used. The queue is removed with its workspace. English and Norwegian Bokmål.

Rested XP is shown as **not recorded** until addon capture is verified on WoW Forever. No automatic ranking, profession dependencies, Today hint or workspace export for the queue. See [ADR 0174](decisions/0174-alt-leveling-queue.md).

## Honest empty states (B-345)
- `Design/EmptyState.tsx` (also reachable via `QueryState` `emptyReason`/`emptyAction`) says why a screen is empty — nothing imported, filter hides everything, needs a setting, needs addon data, demo workspace — and offers one action (import, clear filter, settings, data coverage). English and Norwegian text in `designText`.
- Applied to Today, Agenda (filter hides everything → clear filter), Characters, Inventory, Market, Workshop, Farming, Ledger, Progression, Recap and the Collections addon-fed lists. The Inventory/Workshop holdings empty state (`NoHoldingsYet`) already offered demo and import and is unchanged.
- Central lookup ([ADR 0282](adr/0282-central-coverage-reasons.md), also B-393): `Design/coverageReasons.ts` maps data section and reason (never captured, stale, addon section missing, source disabled, demo mode, nothing imported, filtered) to one "fix this" action: onboarding preset step, data-quality inbox, Data coverage, settings or import. `EmptyState`/`QueryState` take the section; the screens above pass it. Wording is unchanged except addon-fed empties with a preset step, which now link to that step.
- Gaps: screens still pass their reason from local state; no hook builds live coverage facts for `reasonFor`; no spec (no frontend runner).

## Week planner on the Agenda week (B-349, ADR 0158)

The Agenda week now has a "Your plan" section. Fixed-date items (timers, cooldowns, lockouts, mail expiry, reminders, resets, raid plans, goal deadlines) are shown as before. The player places blocks (farm, crafting, other) on a day with a start time and length; blocks can be moved and removed and are always labelled Planned, never confirmed. Farm and crafting steps of the latest saved Today plan and saved Workshop plans with open steps are offered as things to place, each with its reason and a suggested slot (least-planned shown day, nearest free half hour to 19:00, outside quiet hours). Blocks touching quiet hours are marked. Blocks are event-sourced per workspace (`week-block-placed`, `week-block-moved`, `week-block-removed`), removed with the workspace, included in the week `.ics` as tentative floating-time events, and carried by workspace export/import (`weekBlocks`, validated, capped, warning for unknown characters). English and Norwegian Bokmål text.

No fixtures or demo data were added. The later [ADR 0283](adr/0283-week-layout.md) adds automatic proposals from stated play windows and Workshop time estimates. Remaining gaps: Today steps show the saved activity key; a block does not follow later changes to its source plan; no notification for planned blocks. See [ADR 0158](decisions/0158-week-planner-player-placed-blocks.md).
## Source preference per character section (B-340, ADR 0151)

Where more than one import source (own addon, Alts Forever, AltStable, Syndicator, BagSync, DataStore/Altoholic) has observed a character's gold, professions, bags or bank, the character page lists each source's value with its age, completeness and whether the sources disagree, and the player can pin one source per section for that character. A pinned section keeps following that source's latest observation; everything that reads the character (net worth, gold goals, holdings, professions) follows. With nothing pinned the newest observation is used as before. A source with no usable observation cannot be pinned and a pin never turns a section unknown. The pin is an event on the character (`section-source-preference-set`) and is part of workspace export and import with validation. English and Norwegian Bokmål.

Gaps: sources are compared only for observations projected after this change (a replay rebuilds older ones; profession events recorded earlier name no source); equipment, mail, auctions and non-copper currencies have no pin; gold and currency history are not re-derived from a pin; no workspace-wide default. The directory table has no new column: pinned gold, bags and bank are overlaid from the character on read. See [ADR 0151](decisions/0151-section-source-preference.md).
## Connector doctor and logout/reload hint (B-356, B-357)

[`doctor`](integrations/connector.md#diagnose-missing-or-old-imports-b-356-b-357) checks configured character and Auctionator WTF paths for missing folders or files, read access, and empty or oversized files. It reports the last successful local Connector activity per file and suggests what to do next. An account settings timestamp can flag a file that may predate more recent play; actual play time is not observed. Checks are local and read-only, with no changes to diagnostics exports.

`sync` can suggest logout or `/reload` for an unchanged file based on a Windows process-name match or, without a usable process signal, file time versus the last successful Connector activity. The existing watcher handles the next write. Settings and Data coverage show guidance in English and Norwegian Bokmål without claiming live status. No fixtures. Windows process matching and lock behavior remain unverified.

## Connector background watch (B-514)

[`watch`](integrations/connector.md#run-in-the-background-b-514) supports opt-in per-user login startup on macOS, Windows and Linux and persistent `pause`/`resume`. Local `doctor`/`status` substitute for a tray icon; they do not claim that the watcher is running. Settings → Sources shows the latest recorded non-demo Connector import as an inline notice, with no sound or push notification. No fixtures, addon changes or game process control. Platform registration and live pause/resume are unverified. [ADR 0311](decisions/0311-connector-background-mode.md).

## Row-level goal next steps (B-359)

Unblocked goals without open sub-goals can point to the exact shopping or production checklist step, mail line, restock target, Workshop recipe and crafter, or previously recorded farm route. Links include the workspace and row identity, and highlight the matching row on its existing page. Open goals without applicable evidence say “No known step” (English and Norwegian Bokmål). Archived and linked-away characters cannot supply a step. No new game data, events or in-game actions. Farm route links are demo-only until there are non-fixture route rows. Old plan links do not select a different row after a revision. See [ADR 0172](decisions/0172-goal-next-step-links.md). Browser behavior is unverified.

## Display preferences (B-384)

Settings → Accessibility gains a **This device** section with row density (standard, compact, relaxed) and "status chips show text and icon". Both are stored in this browser's localStorage only (`forever-atlas.device-display`), apply immediately through `data-density` on the root and an icon on the completeness, freshness, confidence and content-fact chips, and are available in English and Norwegian Bokmål. With nothing stored the appearance is unchanged. Chips already state their state in words; the icon adds a distinct shape. Text size, high contrast and reduced motion (including `prefers-reduced-motion`) already existed from the accessibility audit and remain stored per workspace, not per device. Frontend only; no events or server changes. The fixture, alert, alert status, source health, source enabled, undercut and own-listing demo chips now show the icon too (ADR 0282); remaining chips elsewhere do not yet. Browser behavior is not verified.
## Reputation rate and ETA from sessions (B-376)

Progression → Reputation lets each open faction goal link and unlink finished sessions from that character’s farm journal. Each linked row shows the ages of its before/after observations and whether it counted. Three comparable sessions unlock an observed net reputation/hour range; the ETA is a range of active hours, only when the remaining reputation is observed or can be calculated from observed standing spans and the full rate range is positive. No new source, turn-in or standing tables; archived and linked-away characters, demo characters and sample sessions are excluded. There is no estimated calendar date or Agenda event. Only the assignment is stored as a new event; portable workspace export/import is unchanged and does not carry the assignments or observation history. English and Norwegian Bokmål. Replay and live behavior are unverified. See [ADR 0182](decisions/0182-reputation-rates-from-sessions.md).

### B-383 — guided tour and evidence glossary

A replayable tour of the labelled demo workspace steps through import, Today, Agenda, Inventory and Market. It is offered once on the demo workspace and can be replayed from Settings (Guided tour and glossary); it does not run on any other workspace. "Don't show again" and the one-time offer flag are kept per device in localStorage (`forever-atlas.tour`). Fades are skipped when reduced motion is on. The tour uses MUI components only, with no new dependency and no anchoring to page elements. A new Glossary page (`/glossary`, in English and Norwegian Bokmål) lists the evidence terms, and a "?" popover is attached to the completeness, freshness (including inferred and stale), confidence and fixture chips. Frontend only; no events or schema changes. Gaps: the range, observed and estimate terms appear only in the glossary, because no existing chip carries them; other ad hoc status labels are not yet linked; the Glossary page has no sidebar entry.
## Undo and recent changes (B-373, ADR 0179)

Settings → Recent changes lists the last 50 player-entered changes to goals and wanted items from the past 7 days, with an Undo button where nothing the change involves was changed afterwards. Undo appends a compensating event; no history is removed. An undo is exact or refused with the reason. Undoable: goal defined, renamed, edited (target or owners), moved, marked done and archived; wanted item added, changed and removed. An archived goal comes back with its sub-goals and dependencies through the new `AccountGoalsRestored` event, and is refused when a parent, a dependency or a linked gold goal or collection target is not there. Listed but not undoable: clearing a done mark, an edit that changed the deadline, and any entry created by an undo (no redo). An Undo toast follows archiving a goal and removing a wanted item. English and Norwegian Bokmål; command refusals are English only.

Gaps: the other goal types, saved views and notes are not listed or undoable (reminders, restock profiles, mail routing rules, item reserves, week blocks, character roles, links and archiving, and sell keep rules were added by B-407, below). List length and window are constants, not settings. Goals and wanted items written by workspace import, merge or the demo workspace appear in the list too. No fixtures, no new game data, not in export or import. Reducer replay and the toast timing are unverified. See [ADR 0179](decisions/0179-undo-recent-changes.md).

## Undo for the remaining kinds (B-407, ADRs 0202 and 0288)

Settings → Recent changes covers the original goal-tree and wanted-item edits, reminders, restock profiles, mail routing rules, item reserves, week blocks, character roles, character archiving/links, sell keep rules, gold goals, collection goals and manual progress, reputation goals, gear goals and farm-session notes. Undo is exact or refused and remains limited to recent authored changes. Restore events retain the original timestamps; observed progress is untouched. Saved views have a browser-local Undo for create, rename, delete and scope changes. Workspace export/import carries current authored state, not undo history. See [ADR 0288](decisions/0288-undo-completion-and-atomic-bulk-edit.md).

## Undo for GDKP and notes (ADR 0218)

Settings → Recent changes lists recorded, revised and voided GDKP ledger entries, added, edited and removed place notes, and the set or cleared PvP bonus-week note, in English and Bokmål. Single and group undo follow the exact-or-refused rule on the original streams. Undo can un-void a GDKP entry and restore a place note with its original save time. Workspace backups still contain current state, not undo history. No fixtures, change to MCP or new bulk-edit UI. Existing journal replay, concurrent undo and backup round trips are unverified. See [ADR 0218](decisions/0218-undo-gdkp-place-notes.md).

## Evidence vocabulary and audit (B-391, ADR 0190)

One staleness-limit table keyed by evidence source (`Design/evidence.ts`, server mirror `Staleness/StalenessLimits.cs`), one range formatter (`formatRange`) next to the existing age formatter (`formatRelative`). Server literals (Knowledge, Today overview, timers, mailbox, watchlist, auction comparison, lockout matrix, price bands) and frontend limits (`isStale`, market freshness) now read the table with unchanged values; the mailbox (3 days), unsaved lockouts and market limits stay different with reasons recorded. Idle cooldown values, skill path chances and played-time pace dates use `formatRange` (English and Norwegian Bokmål). The audit is in `docs/architecture/evidence-vocabulary.md`.

Follow-up (B-391 part 2): all value-range templates now use `formatRange` and the estimate, demo and Coverage stale chips carry glossary hints. Gaps: date and page sentences, exports, MCP results and the addon line are not migrated; limits are not yet player settings; forecast and sell/deals thresholds stay outside the table.

## Capture gap hints (B-393, ADR 0193)

For each active character and section, Data coverage and the Data-quality inbox (and so MCP `list_data_gaps`) now say what to do in game (open the Trade Skill window, bank, mailbox, own auctions or raid information panel, enable the observer, otherwise log in and then log out or `/reload` to write SavedVariables), the age of the last capture and the addon version, shown as unknown when the addon is too old to say. Derived on read; no new events. The version is inferred from the earliest imported export at or after the capture, so it is not a per-section record. Archived and linked-away characters are excluded. `/atlas stale` adds the capture age only. English and Norwegian Bokmål. Gaps: Data coverage shows no version for partial-only gaps; the step table is mirrored in `coverage.ts`; the addon stores no per-section version.
## Cross-screen entity cards (B-392, ADR 0194)
Item, character, goal and timer names on Inventory, Workshop planner, Market, Agenda, Goals and Today now carry a small card button with the same four answers (where, what needs it, worth, what is due). Items reuse the "Where is it?" read; characters, goals and timers use a new workspace-scoped `EntityCardOf` read. "Open in" keeps workspace, character and market filters and adds a Back link. An item never observed in the catalog shows its id only and says so. Gaps: item worth shows one latest ask, not a range; Agenda and Goals do not yet highlight the `goal` or `timer` row from the link; not every name is wired.
## Entity-card ids on Today rows (B-402)

Today's ranked activities already carried item and character ids; the session-plan steps and the hidden list now carry the same two ids (additive `CharacterId` and `ItemId` on `PlanStep` and `HiddenActivity`, filled from the candidate, no new events). The hero action, ranked table, session plan and hidden list show the card button after the name when the id exists and plain text otherwise. The since-last-visit digest already had goal ids and timer and mail character ids; its goal, timer and mail rows now carry the card button. Nothing is guessed from row text. Gaps: no advisor activity names a goal, so ranked rows have no goal card; alert and import rows have no entity; the hidden list shows a character card only for mail rows.

## Evidence vocabulary in the remaining sentences (B-403)

Date and page range sentences (Forecasting, saved price import, Trade performance, Quests, Recap page and Markdown copy) now use `formatRange`, and `/atlas due` and the addon stale report use one relative-age wording (`ns.RelativeAge`) in English and Norwegian Bokmål. Exports and MCP results held no age or range sentence; structured fields are unchanged. Second part: Today plan history `estimatedRange`, the Recap highlight sentences (`previousRange`, `best`) and the other addon age lines (`ns.Age`, tooltip "Also on", data broker cache age) now use the shared range and age wording too, in both languages; wording changes are listed in `docs/architecture/evidence-vocabulary.md`. Left: the lint or spec that fails on a new literal age or range template (not requested), and the addon durations (session elapsed, due countdown).

## Bulk edit on list screens (B-374, ADRs 0189 and 0288)

Choose all shown on each list or tick individual authored rows, then preview the before/after changes. The server commits all changes with one routed append, or none on refusal or conflict. One Undo in Recent changes (also offered in a toast) reverses the whole batch or refuses it. Saved views use a single browser-local write and local Undo. The batch limit remains 25 authored changes (12 wanted-item moves); selection itself is not truncated.

| Screen | Bulk actions |
| --- | --- |
| Goals | Change owners (characters or whole workspace), mark done, archive |
| Market → Wanted items | Move to another character, remove |
| Inventory → Restock | Copy targets to characters, move to a character, remove |
| Agenda → Reminders | Close, snooze one day, reassign to a character or the workspace |
| Character directory | Replace or clear roles for active characters |
| Saved views | Delete, change scope to a character or the workspace |

Saved-view Undo is local to the browser; inherited restock targets and observed agenda rows are not selectable. See [ADR 0288](decisions/0288-undo-completion-and-atomic-bulk-edit.md). Runtime, projection replay and backup round trips were not verified for this change.

## Large workspace performance budget (B-390, ADR 0197)

Targets for opening Today, Inventory, Market and global search, for import and for projection rebuild are recorded in `docs/architecture/performance-budget.md` with the procedure to measure them. **No results have been recorded.** Measurements are manual. A development-only endpoint (`POST /api/dev/stress-workspace`, off unless the environment is Development and `ForeverAtlas:StressFixture:Enabled` is true) generates a labelled synthetic stress workspace of 60 characters, 300,000 stacks and two years of imports, prices and ledger entries from existing events. It refuses a store that holds a real workspace; the stress workspace refuses SavedVariables imports and cannot be exported. Static review fixed four reads that were quadratic in holdings (Inventory totals, sources and rows; search hits) and limited the Inventory holdings, Inventory totals and Market screener tables to 200 rendered rows with a stated count and "Show more rows".

Gaps at B-390: no CI regression job or measurements; no specs for the generator or its refusals; the import measurement needs a synthetic 60-character SavedVariables file. The unbounded Inventory, account snapshot and screener paths are now addressed by B-405 below.

### Large workspace read paths (B-405, ADR 0292)

Inventory now returns filtered pages with exact matching row counts and server-computed account totals. Item details page their holdings separately, and the MCP inventory observations page reports its total character count without disclosing holdings. Screen reads share a bounded account snapshot cache invalidated by observation, reserve, policy, mail and workspace changes; Today also reuses it in nested calculations. Inventory search and Today refresh signals are debounced. The live screener read model retains scalar prices and evidence summaries, not price windows; the cold seed still reads existing price state. There are no new events. The product owner approved this scope by inspection while B-404 measurements are unavailable. See [ADR 0292](decisions/0292-large-workspace-read-paths.md).
Gaps: Inventory still returns every holding in one response (server-side paging needs a query contract change); the account snapshot is loaded again by each Today signal and each search; the screener still receives each item's price window; no specs for the stress generator or the refusals.

## Build change markers (B-396, ADR 0198)

Market item price history and Content → Forecasts show dated ticks from the selected workspace's addon reports. The activity yield comparison, farm journal and route rates, and reputation goal session rates show build, Interface and season change dates and ages in the relevant evidence window. A note flags a window spanning a reported change; the rates and forecasts are unchanged. The query derives markers from existing observations, excluding demo, archived and linked-away characters. Missing values stay unknown; fixture charts are not annotated. These are capture dates, not patch dates, and no patch notes are shipped. English and Norwegian Bokmål.

### B-418 — Raid loot history research

[ADR 0219](decisions/0219-raid-loot-history-import.md) pins the Gargul and RCLootCouncil SavedVariables writers and records their licences. The Forever award writers omit the recipient realm, and an RCLootCouncil realm bucket describes the client saving the history, not necessarily the award recipient. The own-character name-and-realm filter cannot be established from those layouts. No adapter, events, or UI were added; a verified ownership match and a consented Forever file are still needed. The Gargul GDKP ledger is a separate format and its import remains deferred.

### B-420 — Manual GDKP payments and payouts

Ledger lets players record, edit and remove their own GDKP cash with a raid name, date and optional character. The GDKP category is separate from farm cash and market sales; the raid-week view shows paid, received and net by regional reset week and keeps entries without a known regional rule in a separate bucket. Recap separates player-recorded GDKP from observed gold, without adjusting balances. Current entries travel in workspace exports and add-only merges; already-indexed entry IDs are counted as skipped. The grant-scoped `get_gdkp_ledger` tool reads the same rows and weekly totals. English and Norwegian Bokmål; no new fixture or other-player bid data. Gargul import (layout and licence work under B-418) and Recent changes/undo are deferred. See [ADR 0208](decisions/0208-manual-gdkp-ledger.md). Runtime behavior is unverified.
## Addon localization of panel text (track/addon-l10n)

Hardcoded English in the addon Today, Characters, Inventory, Professions, Timers, Guide and Farm session panels, Settings, item tooltips, chat output (`/fatlas export`, `status`, load errors), the window footer and buttons, and the advice rejection reasons moved to `Locales/enUS.lua` with Norwegian Bokmål in `Locales/nbNO.lua`, using format placeholders rather than joined fragments. Wording in English is unchanged. Settings category and tooltip module titles also have Bokmål titles. Not run in game; the Lua is unchecked.
## Client change notices (B-430, ADR 0206)

The Data-quality inbox, addon compatibility and import screens show which observer stopped reporting a realm name and the date of the first affected capture after its last good one. Old exports without a usable probe get a withheld comparison, not a change date. The notice explains why possible duplicate characters need review and does not change totals. The connector shows the app's notices in `status` and alongside drift when the app is available. The app and connector copy are in English and Norwegian Bokmål; MCP `list_data_gaps` includes the same findings. Uses existing capture events and import receipts; no new events. Other probe fields and patch attribution are out of scope.

## QoL addon coexistence (B-433, ADR 0137)

Dejunk joins Scrap and Leatrix Plus as a reason to hide Atlas grey-item advice; Scrap and Leatrix Plus also take precedence over the repair estimate. Bagnon ItemLevel, SpecBisTooltip and TipTac Reborn join the item-level deferral list. In-game Settings names the loaded addon; the app compatibility center explains potential overlap from installed folders without claiming the addons are loaded. Both use English and Norwegian Bokmål. [Candidate folder names](decisions/0137-addon-qol.md#b-433-qol-coexistence) and live behavior still need a real Forever install (B-007). No Lua/client runs or CI.

## PvP rank and honor progress (B-424, ADR 0214)

Written end to end, pending verification. The addon captures available PvP readings as one unverified, optional snapshot per character. Progression compares alts and shows dated next-rank and weekly-cap distances only when the client reports the necessary values. Agenda uses the existing unverified regional reset rules when a client reset is absent and supports one optional player-entered holiday week note. Portable workspace backups restore both the latest capture per character and the note. A merge keeps the destination’s note if one exists. No thresholds, caps or holidays ship as fixtures. B-007 still needs to confirm API shapes, currencies, units and reset behavior on Forever.
## Observed XP and activity pace (B-417)

The addon can export a bounded, partial XP log. Leveling ETA shows XP/hour by observed cause (ranges only with three usable samples) and can estimate the next level from a suitably recent observed XP bar. Rates use observed online time, not inferred time spent on an activity. Alt queue ranking still uses completed-level evidence. The Forever API and message formats await B-007; no new demo data or live checks were run.

## Character death log (B-415)

The bounded, partial addon death log appears on the character journey timeline and in linked finished farm session details. Time, level and zone are retained when the client exposes them. The current non-combat notification does not give a cause. No cause is stored, and the app shows it as unknown pending a verified non-combat source. Capture still awaits B-007. A missing record is not a confirmed zero. No retirement rule or sample backfill is included.
## Observed travel and purse (B-410–412, ADR 0212)

Implemented optional Forever Atlas addon observations and manual imports. Characters compares per-zone flight map readings across alts and distinguishes unknown maps from observed node names. The server login route and character detail show dated bind and estimated hearthstone readiness. Workspace exports now preserve those readings through import and character merge; importing the same file again does not add events. Completed addon session exports already carry coin movements through the separate farm-session importer; workspace exports now include matched-owner farm sessions (ADR 0226). Imported farm sessions show gold in/out by observed window (including Other), and Activity Yield presents fully observed purse rates separately from realized yield. English and Norwegian Bokmål are supported. B-007 real-client verification remains open for travel APIs, event timing and purse attribution.

## Observed trainer bills and watched quest chains (B-436, B-437)

**Progression → Training** shows low/high scenarios to a chosen level from retained trainer visits, the last visit's age, and missing coverage against trainer names entered for comparison. The alt leveling queue shows the bill to its existing target level without reordering alts. The fixture catalog remains separate. **Progression → Quests** compares each explicitly watched ID across active characters, grouped by the player's labels, with the last read and independent in-log, ready and turned-in flags. To configure watches use `/fatlas watch` in game (IDs or pasted quest links), then import; there is no bundled quest catalog. Both sections are partial and retain unknowns, survive workspace snapshots, and have synthetic samples in new demo workspaces. No automated training or quest actions; no MCP changes. See [ADR 0223](decisions/0223-trainer-visits-and-watched-quests.md). Client APIs and UI behavior remain unverified (B-007).
## Chart text alternatives and alt quest overlap (B-455, B-450, ADR 0229)

All three charts (market price history, forecast band, inflation index) share `Design/ChartAlternative`: a text summary (latest value and age, range, direction; "no data" or "too few points" when history is thin), a keyboard-reachable "Show as table" toggle and a group label. Selects on the touched pages reflow below `sm`. A manual 400% zoom and 320 px checklist is in `docs/design/accessibility.md`; there is no automated check (B-027). Progression has a new "Shared quests" tab listing quest ids in the active log of two or more own characters, grouped by zone, with each character's state, level and last-read age. No new events or quest data; names are as the client reported them, and zones come from the fixture catalog only where it knows the quest, otherwise "Zone unknown". English and Norwegian Bokmål.
## Own crafters and price history depth (B-446, B-454)

Workshop recipe search and the Market item detail show which active characters in the selected workspace know the recipe, with skill age, cooldown state, reagent holdings, claims and mail-route hints. An unread or partial recipe book is not proof of missing knowledge.

Market reference prices, bands and forecasts show the depth of the underlying scans. With fewer than three priced scans on three distinct UTC dates, the derived figure is withheld and marked warming up; observed asks stay visible. See [ADR 0228](decisions/0228-crafting-and-price-history-evidence.md). No new events or MCP tools. Browser behavior has not been verified.

## Bag families and gold waiting in mail (B-448, B-449, ADR 0231)

Storage shows free slots by bag family, including unknown family; restock separates general and known specialty room. Mail routing and the login route do not count specialty slots as general-purpose. Character detail and the login route show observed inbox gold, its age and any reported expiry. Attached gold is not owned gold until it appears in a purse observation and is never added to net worth or goals from the inbox. Existing v1 inputs remain valid; workspace snapshots carry the dated evidence through export/import/merge and deletion. English and Norwegian Bokmål; new demo workspaces have synthetic bag-family and inbox-gold readings. Forever API verification remains open (B-007). See [ADR 0231](decisions/0231-bag-families-and-inbox-gold.md).

## Read-only workspace snapshot (B-453)

Today can save a self-contained HTML copy of selected workspace sections (Today, Agenda, login route, saved shopping lists and raid prep). Exported evidence keeps its age or is labelled unknown; demo data is marked. Gold and ledger require a fresh opt-in for each file. See [ADR 0252](decisions/0252-read-only-html-snapshot.md). Offline browser behavior is unverified.
## Simulator export, multi-computer workflow and guild points (B-442, B-399, B-421)

Progression copies observed gear as WoWSims-style JSON or plain IDs; the gear-target overlay is optional and there are no new fixture observations. Startup warns for recognizable synced database folders and links to the export/merge workflow. Character detail stores player-entered guild points; Goals and Raid prep hide expired values. Guild history travels with workspace backups. See [ADR 0254](decisions/0254-sim-export-synced-folder-warning-guild-points.md) for limitations and outstanding verification.
### Workspace equipment warnings, accessibility and evidence age (B-401, B-406, B-414)

Settings now stores equipment warning thresholds and evidence age limits for the selected workspace. Group run prep, equipment audit and the read-only `get_group_run_prep` MCP tool use the saved warning policy; an unset workspace can adopt its old browser value once. Accessibility settings include portable row density and status-chip icons, with independent resets for workspace preferences and browser overrides. Evidence displays retain an “Older than default” label; adjusted age limits are capped at twice their defaults. English and Norwegian Bokmål, no new fixtures. See [ADR 0253](decisions/0253-workspace-settings-thresholds-accessibility-staleness.md). Backup round trips and live MCP/browser behaviour were not verified on this track.

## Guild bank reference and Hardcore facts (B-422, B-416)

Inventory lists dated guild bank tabs the player viewed, separately from all owned stock and totals. The character journey shows observed level, played time, retained deaths and the existing client Hardcore flag (unknown if absent), with no rule or eligibility evaluation. Workspace files preserve the readings. English and Norwegian Bokmål; no synthetic guild or Hardcore readings were added. See [ADR 0255](decisions/0255-guild-bank-reference-and-hardcore-facts.md). Live Forever capture (B-007) remains unverified.
## Transfer checklist and hearth readiness (B-103, B-411)

Inventory → Transfer checklist previews one item top-up for one recipient from restock, item goals and attributable unfinished craft inputs. It protects counted claims, checks dated general-bag capacity and shows dated manual mail steps, with bank pickup where needed. The English/Bokmål checklist can be copied, not saved; previews must not be combined. B-411's dated hearth evidence was already shown on character detail and the login route. See [ADR 0259](decisions/0259-transfer-planner-and-hearth-readiness.md) for scope and client limits. No new events, export fields, addon code or MCP tools. Client behavior has not been verified.
### Release site and user docs (B-024, unverified)

`website/` is a static, script-free site (no analytics, trackers or external fonts) with pages for the landing, features by area, install (Compose bundle, source run, addon zip, no CurseForge listing), documentation links, privacy, known limitations and FAQ. `docs/user/` privacy now covers players met, the loopback boundary and the support ZIP, and limitations add summary-level market data and the unverified recent features. Nothing is deployed and there is no deploy workflow; hosting needs owner approval. Links in the site were checked for existence only; claims come from source docs and ADRs, not a build or live client. Device pairing ([B-028](product/BACKLOG.md)) is not described as a feature.

### Loopback boundary and support ZIP (B-021 / B-025)

Settings → Diagnostics previews the entry list for a local, allowlisted support ZIP. It does not include workspace records, players-met or market data. The app adds port-aware Host checks, origin validation, a strict browser session with a CSRF header, and browser security headers. The native connector uses the local-session flow; MCP retains its independent token grant and catalog version. See [ADR 0258](decisions/0258-loopback-hardening-and-support-bundle.md) for existing guards, deployment constraints and outstanding runtime checks.
### §17 security threat review (B-026)

Implemented as a [static threat review](security/threat-review.md). The review adds spreadsheet export guards, a raid-readiness workspace check, and graceful rejection of out-of-range provider timestamps. Follow-ups B-473–B-482 remain open; this is not release clearance. No runtime checks were run.

## Character and market ruleset scope (B-443)

2026-12-05 — Implemented, unverified. The addon reports Hardcore when the client exposes it. Characters keep their first known ruleset, with one-time assignment for unscoped characters. Identity links and character merges reject mismatched scopes, and Forever price imports use the five known codes. See [ADR 0257](decisions/0257-ruleset-scope.md). Integration and B-007/B-326 client verification are outstanding.

Follow-up: Ledger statement totals, lines, imported evidence and CSV, plus the gold goals list and observed balance, can be filtered by ruleset. Unassigned ledger entries and account-wide goals remain in All rulesets. Filters are available in Norwegian Bokmål and English. See [ADR 0286](adr/0286-group-run-prep-and-ruleset-filters.md). Browser behavior remains unverified.

## Catalog coverage report (B-216)

Settings → Catalog coverage report compares selected workspace references against local game catalogs, shows verification counts and flags version mismatches in saved raid and Workshop plans. Built-in progression, Workshop, collections, routes and market catalogs remain synthetic; unmatched reference types and unversioned observations stay unknown. See [ADR 0264](decisions/0264-catalog-coverage-report.md).

## Ledger and farm-session CSV (B-466, B-467)

Ledger and Farming now download workspace CSVs in English and Norwegian Bokmål. Ledger honors the character filter and includes reconciliation status beyond the visible row cap. Ended farm sessions report recorded net separately from estimated unsold loot. The files use invariant copper and gold, carry the evidence age and known cash bounds, and omit names and free text. See [ADR 0270](decisions/0270-own-transfers-and-ledger-csv.md).

B-466 records successful own-character sends as pending and completes them only after the recipient collects matching copper and items. Unknown recipients are never saved; unmatched sends expire after 30 days. Completed transfers are excluded from Ledger totals, appear in CSV without names, and survive full workspace backup and restore. See [ADR 0272](decisions/0272-own-mail-transfer-evidence.md). Browser downloads and Forever client behavior were not verified.

## Auction posting rules (B-494)

Implemented, unverified. The Sell Advisor accepts default, class/subclass and item rules for manual auction pricing. Fresh labelled asks and workspace fee assumptions support per-stock suggestions or holds; fixtures cannot produce rule-based post advice. The relist worklist shows the rule outcome alongside its existing ranking. The updated Connector and addon display in-bag posting hints only; players make every auction action themselves. See [ADR 0296](decisions/0296-market-auction-posting-rules.md). No client checks were run.
## Weekly review (B-504)

Recap now has an English/Bokmål Weekly review view. It compares placed intentions with available dated evidence, shows realized ledger net and top earners, and can copy eligible unmatched blocks from last week into this week's plan. Unlinked blocks and missing records are not treated as proof of completion or nonparticipation. The three private reflections are saved per ISO week, undoable, backed up and erased with the workspace; they are not copied into recap markdown, support bundles or advisor input. Demo disables both writes. See [ADR 0301](decisions/0301-recap-weekly-review.md). Browser behavior is unverified.

R4-07 (#221): the optional Weekly review browser notification is off by default and unavailable in demo workspaces. While the app is open, it offers one digest for the most recent completed ISO week in the browser’s time zone, using recorded gold, observed levels and recorded activities. Clicking the digest opens that week in Recap. It follows the same quiet-hours and alert-history rules as other notifications. English and Norwegian Bokmål; desktop delivery is unverified in a browser.

## General merchant sightings (B-511)

Item entity cards and Inventory item details show the latest imported vendor offer and a separate historical vendor buy floor, with the vendor, zone, bundle price, limited-stock count when recorded and observation age. The floor is not an NPC sell price or a claim of current availability. Uses B-503 merchant data only; no demo prices or addon changes. See [ADR 0312](decisions/0312-merchant-sightings.md). Browser behavior and the live Forever merchant API are unverified.
## Observed gold history (B-513)

Ledger and character detail chart dated liquid coin observations with a text summary and a keyboard-accessible table. Account points use same-UTC-day readings for the active roster, label missing evidence and never mix in item valuations. Import and counted ledger markers do not change the balances. Demo imports contain sample history. [ADR 0310](decisions/0310-observed-gold-history.md) describes the window and coverage rules. Implemented, unverified: replay, live updates and narrow/zoomed layouts have not been checked.

## Own-sale and content markers (B-525)

Item price history shows counted Ledger sales and confirmed, sourced content dates beside build markers, with a chronological accessible list. Net proceeds are separate from asks; invoice dates are observations, and timing does not imply a price effect. No new fixtures or addon changes. Sales with missing item, quantity or market evidence are omitted. See [ADR 0328](decisions/0328-market-price-chart-markers.md). Live updates and browser behavior are unverified.

## Per-item cost basis (B-505)

Implemented, unverified. Inventory detail and item cards show weighted acquisition cost from counted purchases, ended farm sessions and completed Workshop crafts with observed inputs, alongside a labelled market ask and before-fees margin. Missing costs stay unknown; demo asks are labelled and do not produce a margin. This is a read of recorded history, not lot accounting or a ledger change. See [ADR 0306](decisions/0306-item-cost-basis.md) for evidence coverage and limitations. No browser checks were run.

## Weapon and defense skills (B-509)

Characters shows partial weapon, defense and other skill ranks with the observation age. The addon reads the client's visible skill lines without changing them. An optional, undoable weapon-type preference can flag a matching B-436 service as untrained at the dated visit; it does not assert current training status. Fresh demos provide synthetic ranks and a trainer listing for Demo Ember. Backups retain skill observations and preferences. See [ADR 0314](decisions/0314-weapon-and-defense-skill-observations.md). Browser behavior and WoW Forever's skill APIs are unverified.
## Search scopes and shortcuts (B-516)

Global search and Ctrl/Cmd+K accept English/Bokmål item, character, goal and place prefixes. Place search finds authored notes, not inferred map locations. The empty palette lists recent searches, recently opened entities and pins; the lists are bounded, workspace-scoped and device-local, with Clear search history and Manage pins controls. Existing sample results remain labelled. See [ADR 0320](decisions/0320-search-scopes-and-shortcuts.md). Browser behavior is unverified.
## Settings search and changes (B-518)

Settings search matches localized English and Bokmål names and descriptions and links to existing sections. The changes list shows scoped overrides and resets them through existing settings writes. Demo keeps its normal preferences but does not list notification changes. Actions and credentials are not resettable settings. See [ADR 0319](decisions/0319-settings-search-and-defaults.md). Anchor navigation and live reset behavior are unverified.
## Alt roster plan (B-524)

Characters compares each active alt's intended professions, secondary skills and roles against saved tags and dated profession evidence. Gaps list other alts with relevant evidence and link recorded recipes to the existing Workshop crafter check. Plans are advice only, undoable and included in workspace backups; merge never overwrites an existing plan. New demo workspaces contain labelled sample plans. See [ADR 0318](decisions/0318-alt-roster-plan.md). Implemented, unverified: replay, backup round trips and browser behavior were not checked.
## Table preferences (B-515)

Implemented, unverified. Inventory holdings/totals, Ledger flows and the Market screener have workspace-scoped browser settings for columns, default sort and row limit, with one-click reset and optional saved-view snapshots. Demo uses the same controls; no fixtures changed. Ledger sorting uses its existing latest-500-line statement window. No device sync. See [ADR 0322](decisions/0322-table-preferences.md). Browser interaction was not run.
## Market change feed (B-521)

Market compares the selected scope with its last opening on this device for the workspace. The feed shows supported ask-range breaks for watched and held stock, possible resets, thinning depth and sources gone stale, with ages and evidence. Demo asks remain labelled synthetic, and summary-only imports cannot show depth or resets. Browser behavior is unverified. See [ADR 0323](decisions/0323-market-change-feed.md).

## Character comparison (B-530)

Characters can open a side-by-side comparison of two to four active alts in the current workspace. The selection is stored in the URL. Level, liquid gold, professions, weapon skills, gear, cooldowns and lockouts show their own evidence age and explicit unknowns. The role what-if uses another selected alt's observed loadout, not a recommended build, and saves nothing. Existing demo alts remain labeled and exercise zero, missing and stale data. See [ADR 0325](decisions/0325-character-comparison-and-role-what-if.md). Browser behavior is unverified.

## Settings release check and licences (B-528)

Settings shows the running app version, the addon's last scanned version (or unknown), and the supported SavedVariables schema. Stable/Beta is a browser setting searchable and resettable in Settings. An explicit check reads only public release metadata; admins can disable it for offline use. Licences credits bundled app libraries and separately attributes upstream addon formats and data in English and Bokmål. See [ADR 0329](decisions/0329-settings-release-check-and-licences.md). Authorization, browser behavior, feed and links are unverified.

## Virtualized and server-paged lists (B-517)

Implemented, unverified. Inventory stacks, Ledger flows, the Market screener and search use bounded render windows and sorted server pages. Saved table settings still apply; Ledger paging no longer stops at the latest 500 lines, and totals still cover the full applicable statement. No demo, event or addon changes. See [ADR 0330](decisions/0330-virtualized-server-paged-lists.md). Browser focus/scroll behavior and stress-workspace measurements are pending.
## Observed item binding and group-loot trade windows (B-533)

**Implemented, unverified.** Addon 0.2.19 reads supported bag-slot binding and trade-window text. Inventory flags restricted stock; Mail routing, transfers and auction listing advice exclude it. Vendor advice still shows bound stacks, with a note for an observed open trade window. Agenda shows estimated remaining time and reading age, including a synthetic group-loot example in demo workspaces. Forever APIs, localization and the import/UI flow have not been verified. See [ADR 0333](decisions/0333-observed-bag-binding-and-group-loot-trade.md).

## Rested XP bank across alts (B-543)

Implemented, unverified. Addon 0.2.25 extends the optional played-time snapshots. Progression → Leveling shows logout readings, a range from each alt's own usable pairs, likely-full and wasting alts, and an advice-only next-hour pick. Demo samples are fictional. Import/replay, browser behavior and live Forever readings are pending. See [ADR 0344](decisions/0344-rested-xp-bank.md).

## Degraded mode (B-552)

Implemented (unverified): one English/Norwegian app-shell banner maps local features, last-observed ages for affected live feeds and unavailable refreshes. The enabled market adapter's transient failures have a visible next retry and a manual retry; other failures require manual follow-up. Today excludes affected source quotes from new advice, and the banner flags price-dependent advice and older Advisor replies during degradation. Local observations and the separately labelled demo remain usable with a reachable local app. No new events or browser offline shell. See [ADR 0345](decisions/0345-b552-degraded-mode.md).
## Leveling target dates (B-550)

Implemented, unverified. Players set or clear a level and date per alt in the leveling queue. The queue and Week plan flag slipping targets, compare estimated hours per week against stated play windows, and show when there is not enough observed pace. Rested XP can improve only the fast estimate; levels remain observed. Targets support Recent Changes undo, workspace erasure and backup restore/merge. New demo workspaces include fictional targets and windows; no addon changes. Browser behavior, replay/erasure and backup round trips were not verified. See [ADR 0357](decisions/0357-leveling-target-dates.md).

## Search across typed text (B-570)

Delivered. The local command palette searches player-authored text with `note:` or `notat:` and groups hits by kind, with owner, date and a bounded snippet when available. Private hits show titles only. The scope is not available to Advisor or MCP and does not feed the support bundle. Advisor and MCP no longer match encounter prep note bodies. Local Release build, focused .NET specs, frontend build, lint and prefix tests passed. No browser acceptance check was run. See [ADR 0358](decisions/0358-search-across-typed-text.md).

## One answer first on Today (B-577, Today part)

Implemented, unverified. The Today next-action card leads with the top-ranked action, its expected value in large type and one basis line (example data, scan age, or vendor prices with no scan). "Why this?" opens the evidence drawer; the next ranked actions follow as compact rows and choosing one makes it the headline without leaving the page. With nothing ranked and no characters the card is one line and an import action. English and Norwegian. The farm ranking and the market item view are not yet changed.

## One answer first on the farm ranking and the market item view (B-577, part 2)

Implemented, unverified in a browser. The Farming page opens on a best-route card: the top of the existing ranking, its gold per hour in large type and one basis line ("From N recorded sessions", "Community benchmark only" or "Example data") taken from the ranking's own session counts and fixture flag. Up to four ranked alternatives can be made the headline with one click (local state); the ranking table stays below. The ranking is per workspace, so the card is the workspace's best route, not per character. With nothing ranked it shows one line and a "Log a farming session" action that scrolls to the log form. The market item page opens its price summary on the market middle (the reference price) in large type, or the lowest listed price labelled as such when there is no middle, with a basis line ("From AH scan {time}", "Example data", or the source and age when the quote is not a scan). No suggested price exists in the item read model, so none is invented. No backend change. Both cards share `Design/HeadlineCard.tsx` and the Today card's styling.


## Try it without setup (B-579)

Implemented, unverified in a browser. The first wizard step (`/welcome`) offers "Connect my game folder" and "Show me with the example character" side by side. The second selects the existing demo workspace, or loads the demo once when none exists, and opens `/today`. While a demo workspace is selected, the top bar shows one line after the DEMO DATA tag, "Example data: connect your game to see yours", linking to the setup wizard. English and Norwegian Bokmål. Frontend only; demo data and its labels are unchanged.

## Send a test notification (B-565, part 1)

Implemented, unverified in a browser. Browser notification settings (non-demo workspace) have a "Send a test notification" button. It passes through the dispatcher's own gates (browser permission, the workspace opt-in, quiet hours) and shows one desktop notification only when a real one would be shown. It writes nothing to Alert history and changes nothing for real notifications. A report lists the outcome (sent, held by quiet hours, permission denied or not asked, unsupported, not turned on, rejected by the browser), the permission, whether quiet hours apply now, whether grouping is on (a single test is never grouped) and that notifications are only sent while the app is open. English and Norwegian Bokmål. Not built: the persisted delivery log (part 2; needs an event, tracked as R4-09). Specs: `Notifications/Delivery/for_testNotification`.

## Atlas Feats (B-609)

R5-01 (#231) adds Recap’s Feats tab, with twelve bronze, silver and gold milestones across progression, exploration, survival, planning, farming, trade and raid play. Earned dates and evidence links reflect retained observations; insufficient evidence stays unknown. Current and best play-week streaks use weeks with play receipts and follow the Weekly Review’s local Monday boundary. Raid weeks use the existing unverified regional reset schedule. Demo data are labelled, and the new-feat count compares earned dates with the browser-local workspace Recap visit marker. No new events or persisted state.

## Play rhythm (B-610)

R5-03 (#233) adds Recap’s Rhythm tab. The past-year and hour-of-week heatmaps split elapsed receipt time by browser-local day and hour. Reported coin change, XP and deaths appear on the closing day. Hours with at least three receipts with reported coin show the median of those receipts’ whole-session coin rates; the highest median is highlighted as “Your best evening.” A character filter, tables and retained-receipt coverage accompany the charts. Frontend only, with no new events or persisted state.

### Gold Coach (R5-02, B-611)

Economy → Coach shows a rolling 30-day range for counted ledger cash, the income and spending mix, observed activity rates and possible leaks. It suggests at most three manual plays with supporting evidence and links, excludes protected items, and leaves missing evidence unknown. Loopback MCP offers a private, read-only coaching view without market-derived prices or price-band suggestions.

## Goal Roadmap (B-612)

R5-07 (#240) adds Goals → Roadmap. The timeline and table show estimated finish ranges, deadlines and dependencies between open goals. Goals without a complete estimate stay visible in an unknown-pace lane and do not join the critical path. The path is the longest chain with complete estimates, breaking ties by latest finish bound at the end of the chain and then by goal ID. The bottleneck counts distinct downstream open goals, breaking ties by goal ID. A dependency cycle suppresses both highlights and shows a warning. Estimates are not rescheduled around dependencies. Frontend only; browser behavior unverified.

## Share cards (B-613)

R5-06 (#242) adds local PNG cards to character detail, weekly review, personal bests and earned feats. The preview shows the exact image and included fields before download or image copy. Cards use aliases by default; own active character names and gold figures are separate opt-ins. No upload, new route or persisted state. See [ADR 0277](decisions/0277-export-audiences.md) for the card allowlists.

## What-if sandbox (B-614)

R5-04 (#245) adds Goals → What if. Compare two browser-local scenarios against existing gold, level, profession and measurable goal projections. Change weekly hours or an activity mix, or estimate the effect of selling priced holdings or making a purchase. Completion dates and shifts are ranges; missing evidence stays unknown. Scenarios do not change goals, trigger game actions, or add events or server storage. Proxy generation and build verification are pending.

## Danger map (B-615)

R5-10 (#247) adds Recap → Deaths. The view groups retained deaths by zone and 10-level band, lists the 10 most recent, and highlights Hardcore characters. Each character’s current-band hotspots come from their own recorded deaths; archived characters are excluded. Fewer than five deaths show counts only. The hourly rate uses only receipts with both played time and a death count. Demo data are labelled; no new events or persisted state. Proxy generation, build, specs and browser verification are pending.

## Weekly challenges (B-618)

R5-11 (#254) adds evidence-based weekly challenges to Today. Accept up to three different kinds per local Monday–Sunday week, see progress from recorded activity, or abandon a challenge to free a slot. Completion is calculated on read and contributes to the Challenger feat in Recap. Private exports and backups retain accepted challenges; deleting the workspace removes them. Full CI and browser verification are pending.

## Guild bank change log (B-619)

R5-13 (#257) adds a change log beneath the guild bank reference in Inventory. Filter by item name or ID to see net count changes between the latest 20 distinct readings per observing character, guild and tab. The log shows who observed the tab, not who changed anything or what happened between readings. Deleting a workspace removes its history. Restored workspaces start with the tab readings in the backup; earlier periods are unknown. The backup format is unchanged. Browser verification is pending.

## Ghost run (B-616)

R5-09 (#249) adds a session-only route picker and pace bar to the addon farm journal. The bar compares the addon estimate with your realized median and best from at least three ended, rated sessions per named route. Unknown valuation hides the comparison; a faster estimate is only a possible new best. After import, use the existing manual route link. No events or SavedVariables changed. Real-client verification is pending.

The private `POST /api/addon/farm-pace/export` accepts `workspaceId`, `characterId` and the original addon `characterKey`. Save its `farm-pace.json` in the Connector's `farmPaceInputRoot`, configure `farmPaceScope` to match the export scope, then run `write-farm-pace --from farm-pace.json` and reload the addon manually. The scoped export expires after 24 hours.

## Session Autopilot HUD (B-617)

R5-08 (#252) adds a movable, combat-hidden session plan HUD, available from `/fatlas plan` or the minimap launcher's Hub. Use Next, Skip, or End plan yourself; the timer only announces when a step runs out. The debrief compares planned minutes with time, coin and XP observed since opening the plan, showing unknown for unobserved coin or XP. Only position persists; no events changed. Real-client verification is pending.

The private `POST /api/addon/session-plan/export` takes `workspaceId`, `characterId`, the original addon `characterKey` and `marketKey`. It returns the latest generated plan for that workspace and market, up to eight steps, until the plan's original expiry. Save `session-plan.json` under the Connector's `sessionPlanInputRoot`, set `sessionPlanScope` to the exact export scope, run `write-session-plan --from session-plan.json`, and reload the addon manually.

## Sale timing grid (B-620)

R5-12 (#259) adds a workspace-scoped weekday × hour grid and accessible table in Market → Selling. It counts the last 30 days of observed sale and expiry mail in the browser's time zone. A cluster requires at least ten sales and a majority in a window of at most two consecutive weekdays and five consecutive hours. Mail arrival is not the sale moment. No competition layer, database changes, or new events. Browser verification is pending.

## Atlas Saga and Wrapped (B-621)

R5-14 (#262) adds Recap → Saga, telling a character's story in monthly chapters based on retained, attributable records. Empty months are omitted. Atlas Wrapped summarizes finished months or years in six slides. Cards use the existing share preview and export only slide-specific counts and levels, with an optional active character name. Farm rates, ledger amounts, and journey text stay in the private recap. No new events, persisted data, or Advisor narration. Browser verification is pending.

## Raid night wrap (B-622)

R5-15 (#264) extends Progression's Raid night cost panel with a trend table for observed raid nights and known cost per own item received. Items come from the character's matching raid recaps. Cost uses priced consumable use, recorded repairs and GDKP paid; it doesn't include repair quotes or subtract loot value. The ratio is not applicable when no loot was observed. DBM and BigWigs kill/wipe counters appear separately as cumulative snapshots dated by the imported file's modification time, not as results for individual nights. Demo workspaces have no wrap. There are no new events, stored fields, or share outputs. Browser verification is pending.

## Money flow map (B-623)

R6-02 (#269) adds Ledger → Flow, showing realized income and expenses over the last 7, 30, or 90 browser-local calendar days. Observed own-character mail is shown as a separate transfer, not income or expense. Unattributed cash goes to Account / unknown and small character flows appear under Other characters. A table presents the same flows, and each band opens its contributing statement rows. The map is based on retained evidence and excludes estimated proceeds from unsold loot. No new events or stored data. Browser verification is pending.

## Bag explorer (B-624)

R6-03 (#271) adds Inventory → Explore, a faceted card view for observed holdings in bags, bank, mail, and auctions. The existing All holdings table remains available. Explore reports when its 5,000-holding limit is reached and identifies characters whose mail was not observed. Recipe filters use observed reagents; a missing match does not prove there is no recipe use. Vendor sell price is shown per item, in the card detail only. No new events or stored data. Browser verification is pending.

## Dungeon splits (B-625)

R6-04 (#274) adds Progression → Instance runs → Splits. It compares retained runs of the same dungeon across characters, showing best and median clear time, observed deaths, and boss-to-boss splits with differences from the best observed run. Clear time measures entry to exit, not whether the dungeon was completed. Unnamed or open runs remain visible but cannot set a best time. Missing encounter boundaries leave the split unknown. Matching raid attendance entries exclude their runs. No new events or stored data. Browser verification is pending.

## Buy timing (B-626)

R6-05 (#276) adds Usually cheapest to the market item page. The weekday and hour grid compares minimum asks with the item's median for the last eight weeks in the selected market, using the browser's time zone. Cells need at least three priced scans across two weeks. The grid shows asks, not sales, and gaps reflect when scans were taken, not prices. Demo and real observations stay separate. No new events or stored data. Browser verification is pending.

## On this day (B-627)

R6-06 (#278) adds a Today card for anniversaries of retained level-ups, first zone visits, boss kills, feats and fastest-level personal bests. It shows up to three matches in the browser's time zone, longest anniversary first. Annual anniversaries of February 29 appear on February 28 in non-leap years. The card is hidden without matches, labels demo data and can be dismissed for the day in the current browser. Deaths are excluded. No new events or server-side stored data. Browser verification is pending.

## Party loot banker and split (B-629)

R7-01 (#283) adds Groups → Splits. The banker selects pot items and confirms sale evidence, then divides realized copper equally or by minutes present, with an optional cut and rounding remainder to seat 1. Mark sent records the banker's own ledger expense; it does not send gold, and amounts owed are not included in ledger totals or worth. The copy preview uses seat numbers unless the banker opts into labels for that copy. Restore to a new workspace retains the statement and sent amounts without member assignments or live farm links; splits are not merged into existing workspaces. The demo is read-only. Browser verification is pending.

## Ranked BiS targets with horizon (B-630)

R7-02 (#285) extends the gear target board with player-chosen ranks per character and slot. Moving or removing a target keeps the ranks consecutive. Targets can carry a Final, Until next tier, or Stopgap horizon, a short source note, and an HTTPS reference guide link. Atlas supplies no BiS lists and does not fetch the link. Old targets stay unranked, and backups retain the new fields. Browser verification is pending.

## Gear history

R6-08 (#306) adds a History tab to Progression → Gear. It steps through up to 50 different complete equipment readings of one character, with the swaps since the reading before. The level comes from the last identity reading at or before the gear reading in the same import; otherwise it shows as unknown. Partial, undated and older readings are not added. History isn't part of backups, so a restored workspace starts at the restored reading.

## Time capsules (B-631)

R6-11 (#333) adds Recap → Time capsules in English and Norwegian Bokmål. A private note opens when a future date arrives or the chosen character is observed at the target level. The sealed response withholds the note, and Today shows only an indicator for a recent opening date or dated played-time observation. Linking or archiving does not reveal the note early. A full restore with no matching character keeps the note readable. Private workspace backups carry capsules; workspace erasure clears them. See [ADR 0365](decisions/0365-time-capsules.md). Checked in a browser on a local build: sealing by date and level, refusals, an opened note from a restored backup, discarding, the Today card, a second tab, a 390 px screen, the light theme and Norwegian. Opening after an import that observes the level was not checked in a browser.

## Council criteria side by side (B-632)

#348 adds Who leads on each criterion under the council table: each agreed criterion on its own, with ties and the candidates whose value is not known. The sort order is unchanged and there is no score. The loot rules text a group copies is now built in the browser from the agreed terms, in English or Norwegian Bokmål, and contains no member labels or notes. No new events or stored data. Checked in a browser on a local build with invented members: the list in English and Norwegian, unticking a candidate, a 390 px screen, and the rules text in both languages. Pressing Copy rules was not checked.

## One Groups entry (B-633)

R8-01 replaces the four group rows in the sidebar with one Groups row and moves Storage under Inventory, so the sidebar has 21 rows instead of 25. Groups opens Loot rules, and a section bar links Loot rules, Loot council, Group splits and Group members. Inventory links to Storage. All page URLs are unchanged, and the command palette still finds every page. No new events or stored data. Browser verification is pending.

## Recorded wins per member (B-634)

R8-03 (#354) replaces the list of recent wins on Loot rules with one table that has a row for every current member: last recorded win, wins in the last 4 and 12 weeks, 12-week wins by clause, and the MS+1 counter under that template. Winners who are no longer members share one row. The page also shows the first and last award date and how many awards have no loot rule. Voided and future-dated awards do not count. The 4-week count used by the council is unchanged. No score, new events or stored data. Browser verification is pending.

## Council profile readiness (B-635)

R8-07 (#353) adds a readiness line above the profile import on the council page. It lists missing and expired profiles, and those that expire within 7 days, which still count as ready. Copy request copies a message in the app's language and leaves out member names unless you tick a box, which is cleared on reload. Nothing is sent or stored. Browser verification is pending.

## Loot night queue (B-636)

R8-02 (#356) lets the council page take several item links, itemstrings, Wowhead links or IDs at once. Two or more drops are listed in pasted order as open, decided or skipped, with Next drop, Skip and Clear list. Copies of one item are separate drops, and only a recorded decision marks a drop decided. Text that cannot be read is named and stays in the box. The list holds 40 drops and lasts only while the page is open. No new events or stored data. Browser verification is pending.

## Content first (B-637)

R9-01 (#372) moves the companion window link and the HTML snapshot export below Today's content, puts the Inventory availability policy in a closed section below the table that says when custom rules are in use, groups the Characters journal and comparison links in one row, puts the roster before the role editor, and hides four Market screener columns by default. Shorter age and confidence badges let the Market table fit at 1440 px in English and Norwegian. Saved column choices are kept. No control, URL, event or stored data is removed. Checked in a browser with demo data at 1440 and 390 px in both languages, and the screenshots are retaken.

## Supply drive (B-651, #396)

Groups → Supply drive holds one shared list of needs before a raid: a drive name and date, lines with an item and an amount, and promises and hand-ins per group member. A hand-in reduces that member's own open promise, so an amount never counts twice. Each line shows one bar, one sentence and what your own characters hold in bags and bank; unknown stock is shown as unknown. **Copy open list** copies what is still missing, with names only when you tick the box. Events and backups hold ids, amounts, the date and the drive name, never a member label. See [ADR 0376](decisions/0376-supply-drive.md). Checked in a browser in English and Norwegian at desktop and phone widths, including a failed read, totals after a member is forgotten, and copying.

## Pick a night (B-652, #398)

Groups → Pick a night compares availability before a raid. A poll holds two to seven dates, you note each group member's answer as yes, maybe or no, and one headline names the night, or nights, that suit most. No answer is never counted as no. The question to copy holds the dates and no names. After a night is chosen, **Plan this run** opens the run roster on Agenda → Events with the date filled in. Events and backups hold ids, dates and answers, never a member label. See [ADR 0377](decisions/0377-raid-night-poll.md). Checked in a browser in English and Norwegian at desktop and phone widths.

## Demo rows for splits, anniversaries and guild bank changes (B-670, #425)

A newly created demo workspace has six invented instance runs, two dated journey moments for On this day (a month and a year before the demo is created) and two readings of a guild bank tab. The import rule that keeps guild bank data from other sources out is unchanged; the demo uses its own seed. Run times are written as a clock, boss fights as a short list, and values that were not observed on one line. Settings asks up to five more times, two seconds apart, before it warns that the export check failed, because a workspace that was just created may not be listed yet. Sale timing and raid night cost still leave demo records out. Existing demo workspaces are not backfilled. Checked in a browser in English at desktop width and Norwegian at phone width; the export check was tried with faked empty answers.

## A shorter Today page (B-671, #427)

The ranked list on Today starts with five actions and a button shows the rest. Filters work on the whole list, and Calm Today keeps its own limit. Gold per hour by activity, suggestions that are not shown, goals and constraints, and the downloads are closed sections after the list. The session plan leaves out the fallback column when no step has a fallback. Norwegian text uses *karakter* for a character everywhere, in the app and the addon. No control, URL, event or stored data is removed. Checked in a browser in English at desktop width and Norwegian at phone width.

## Shorter rows on phones (B-672, #429)

`NativeCardTable` has a new layout, `brief`: below 600 pixels the name of the row comes first on its own line and the values follow beside each other, each with its column name. Today, Market prices, sell advice, positions, own auctions, Inventory, Gear, Raids, Ledger, gold claims and restore points use it. In the demo workspace at 390 pixels, Today went from about 8,700 to 6,700 pixels, and thirteen inventory rows from 5,200 to 3,200. Settings → Storage shows ten restore points and a button for more; it used to show all of them. Borderless link buttons use the primary colour, so they no longer look like plain text. Tables on wide screens are unchanged. Checked in a browser in Norwegian at phone width, and Today also in English at desktop width; own auctions and the money flow table had no demo rows to look at.

## Shorter Settings, Market sources and Leveling pages (B-673, #431)

Settings lists its sections closed under six headings; the theme button is in Display, and Storage, Accessibility and Diagnostics are direct links. A search result or a link to `/settings#section` opens that section. On Market sources, the limits, rights and capabilities of a source are in a closed section on its card, and the buttons for the order of price sources stand beside each other on phones. Leveling starts with the next steps, and the route preferences, investments and played time are closed sections. In the demo workspace at 390 pixels, Settings went from about 14,500 to 2,400 pixels, Market sources from 13,000 to 5,200 and Leveling from 10,200 to 7,700, where the first step moved from about 4,000 to 950. Section addresses, stored data and events are unchanged. Checked in a browser in Norwegian at phone width and English at desktop width.

## Keep or pass (B-675, #435)

`/groups/keep-or-pass` runs in the browser only: no commands, events or stored data. The drop chance is always typed by the player, because Atlas has no verified drop chances. The link from a gear target carries item ids and the rank, and the page looks up the names. On the gear target board, a typed item ID that is not in the catalog now survives leaving the field, so **Add target** saves it. The rows for the order of price sources on Market sources line up. Checked in the demo workspace in English at desktop width and Norwegian at phone width, including saving a target and following its link.

## Rehearse loot rules, and shorter Week and Diagnostics pages (B-676, #437)

`/groups/loot-rehearsal` runs in the browser only: no commands, events or stored data, and no members or items from the workspace. It plays the same 100 seeded seasons under open roll, MS+1, soft reserve, a priority list and longest wait first, and compares four numbers without naming a best rule. A council that weighs each case cannot be simulated, and the page says so. The seasons have Node specs.

Seven days shows the days right after the filter, date and time zone. The plan, receipts, proposed layout, leveling targets, calendar export and download are closed sections below them; editing a proposal, a dungeon party draft and links to the plan or the calendar export open theirs. On Diagnostics, a list with more than five entries is closed behind a count, times follow the reader's language, and the names of checks and fields are translated. In the demo workspace at 390 pixels, Seven days went from about 8,700 to 2,300 pixels and Diagnostics from 13,800 to 2,900. No control, address, event or stored data is removed. Checked in a browser in Norwegian at phone width and English at desktop width.

## Tonight's dungeon, and shorter Leveling, Recap, Today and Storage pages (B-677, #439)

`/groups/tonights-dungeon` runs in the browser only: no commands, events or stored data. It reads typed wishes and finds the runs that help most players in the time there is, then grants most wishes, then takes the shortest evening. A run starts at 60 minutes, or at the median of the runs seen in the workspace. It does not check levels, roles or quests. The planning has Node specs.

Leveling shows three route steps and folds the rested XP bank and the alt queue. Recap sections with entries are closed and show their title and total. Today shows four plan steps and three ranked actions, each with a button for the rest. Storage folds store sizes, event counts and each retention source, with the source's rule still visible. In the demo workspace at 390 pixels, Leveling went from about 7,700 to 3,500 pixels, Recap from 7,000 to 3,400, Today from 6,700 to 5,900 and Storage from 7,200 to 5,100. No control, address, event or stored data is removed. Checked in a browser in Norwegian at phone width and English at desktop width.

## Be ready on time, and shorter Market, Workshop, Goals and Guide pages (B-678, #441)

`/agenda/be-ready` runs in the browser only: no commands, events or stored data. It counts back from a typed start time through typed steps and spare minutes, also past midnight. Step times are always the player's own, because Atlas has no verified ones. One line it cannot read withholds the whole plan. It does not handle a clock change overnight. The arithmetic has Node specs.

Market deals use the phone row layout, and vendor prices for own stacks and buy rules are closed sections with a count. Market sell shows five stacks first. Each price source is a closed section with its state in the title. Workshop shows five items under Vendor, auction or disenchant, with the evidence on request. Goals folds the form and the details of committed gold, and Guide folds each character, the weights and the forms. A closed section with an error or an unsaved draft says so, and a link into one opens it. In the demo workspace at 390 pixels, Market deals went from about 6,700 to 3,400 pixels, Market sell from 5,600 to 3,700, Market sources from 5,300 to 2,700, Workshop from 5,800 to 4,300, Goals from 5,300 to 2,900 and Guide from 5,400 to 2,800. The button that tracks a collection goal is off until its fields are valid. No control, address, event or stored data is removed. Checked in a browser in Norwegian at phone width and English at desktop width.

## Who does what, and shorter Today, Gear and Catalog coverage pages (B-679, #443)

`/groups/raid-jobs` runs in the browser only: no commands, events or stored data. Each job gets as many different players as it needs when enough can do it, and the jobs are spread as evenly as the typed lists allow. The same text always gives the same plan. Atlas does not check class, role or range. One line it cannot read withholds the whole plan. The planner and the input reader have Node specs.

Today shows the first character in the login order and two information notices, with buttons for the rest; warnings always show. What the plan is based on is a closed section, except for stale, missing or unverified data. Gear shows the best candidate and any goal for each slot, with a button for the rest. The build form is open until a build is chosen and the target form until there is a target; the simulator export and gear sets are closed sections. Catalog coverage shows one line per area on phones, always with missing entries; the wide table keeps its columns. In the demo workspace at 390 pixels, Today went from about 5,900 to 5,400 pixels, Gear from 5,700 to 3,900 and Catalog coverage from 5,800 to 2,000. No control, address, event or stored data is removed. Checked in a browser in Norwegian at phone width and English at desktop width.

## Fair bench, and shorter Storage, Ledger and Restock pages (B-680, #445)

`/groups/fair-bench` runs in the browser only: no commands, events or stored data. Players with the fewest turns out sit out first, unless the raid then lacks a tank or healer it could have had. Each player counts for one role. A repeatable draw settles ties, so the order of the lines does not matter. One line it cannot read withholds the whole plan. The list for next time uses the input format, with tonight's turn added. The planner and the input reader have Node specs.

Storage has its retention rules, prune preview table and before-update backup in closed sections. Ledger closes the gold goal form when there are goals, and folds gold history and how a goal is calculated. Restock shows what each character lacks first, with lines below target on top, and folds the profile editor, templates, swap groups and addon export. A closed section with an error or an unsaved draft says so, and a link to the retention rules opens them. In the demo workspace at 390 pixels, Storage went from about 5,100 to 2,500 pixels, Ledger from 5,000 to 3,500 and Restock from 4,600 to 2,800. No control, address, event or stored data is removed. Checked in a browser in Norwegian at phone width and English at desktop width.

## Settle up, and shorter Farming, Inventory storage and Mail routing pages (B-681, #447)

`/groups/settle-up` runs in the browser only: no commands, events or stored data. It splits each payment in whole copper among everyone or the named players, and gives leftover copper to those who have carried least of it. Equal debts and claims are matched first, then the largest debt pays the largest claim. The list is short, but not proven to be the shortest. One line it cannot read withholds the whole answer. The arithmetic and the input readers have Node specs.

Farming shows the best route, the active session, five sessions and three ranked routes, and folds imports, the log form, the GatherMate2 panels and an unknown vendor floor. Inventory storage keeps the bag and bank planner open with three suggestions; the other sections are closed and show a figure, or "unknown", in the title. Mail routing shows the mail plan first and folds the rules and the addon export. On phones, rows are short and no column is cut off. A closed section with an error or an unsaved draft says so. In the demo workspace at 390 pixels, Farming went from about 4,200 to 3,600 pixels, Inventory storage from 4,200 to 1,800 and Mail routing from 4,400 to 2,600. No control, address, event or stored data is removed. Checked in a browser in Norwegian at phone width and English at desktop width.

## Farm or buy, and shorter Quests, Lockouts and Professions pages (B-682, #449)

`/farming/farm-or-buy` runs in the browser only: no commands, events or stored data. It compares what farming is worth per hour with what the player otherwise earns, and treats rates within 5 % as about the same. Without the other income it gives the farming time and the cost, but no verdict. With a drop chance it assumes independent tries with the same chance, and gives the tries for an even and a nine-in-ten chance of a first drop. Auction house fees are not included. The arithmetic and the input readers have Node specs.

Quests puts quests that are ready to turn in first in the quest log review, and shows five journal rows at a time on phones. Watched quests and quest progress are closed, with a count in the title. Lockouts starts with the weekly matrix; logging an entry, the limits and their sources, world buffs, the realm clock and the regional resets are closed, and the next regional reset stands in the title. A link to the realm clock opens that section. Professions keeps the matrix, the cooldowns and the secondary skills open and closes the rest. On phones, the tables on these pages are short rows with no column cut off. In the demo workspace at 390 pixels, Quests went from about 4,000 to 2,700 pixels, Lockouts from 3,900 to 2,100 and Professions from 3,800 to 2,900. No control, address, event or stored data is removed. Checked in a browser in Norwegian at phone width and English at desktop width.

## One more run?, and shorter Sell, Inventory totals and Ledger pages (B-683, #451)

`/agenda/one-more-run` runs in the browser only: no commands, events or stored data. It compares typed run lengths, plus an optional break, with the time left until a typed stop time. Yes means every typed run would have fit, maybe means some would, and no means none would. The stop time always means the next time the clock shows it, so the page also states the time left. Run lengths are always the player's own. The arithmetic and the input readers have Node specs.

On Sell, the filters, the background to the advice and the empty addon exports are closed. Claim warnings moved into each row's evidence, and a tag on the row says when stock is short or has claims. On phones, Inventory totals shows what is known, transferable and available plus the other values that are not zero, with the rest under Details for each item. Ledger closes its filters and the gold goals; the title shows progress and whether a goal is behind, and links to gold goals open the section. Phones show five cash flows at a time. In the demo workspace at 390 pixels, in Norwegian, Sell went from about 3,700 to 2,800 pixels, Inventory totals from 3,600 to 3,000 and Ledger from 3,500 to 3,000. No control, address, event or stored data is removed. Checked in a browser in Norwegian at phone width and English on a wide screen, with demo data.

## Craft for a player, and shorter Crafting, Gear, Leveling and Market deals pages (B-684, #453)

`/workshop/craft-for-a-player` runs in the browser only: no commands, events or stored data. It adds the crafter's own materials, the value of the time and an optional extra into an asking price, rounded up to whole copper. With an offer, it says what is left after the materials, whether that is a loss, and what it comes to per hour. A material line it cannot read blocks the price and is named by number. All amounts are typed; mail costs are not included. The arithmetic and the input readers have Node specs.

On Crafting, recipe vendors, the price notes and the assumptions are closed, and the title says when auction prices are unknown. Phones show three saved plans and five recipes at a time. The comparison of vendor, auction and disenchant shows only known values there, with the rest in the evidence. Gear closes the build form, the catalog note and the gear goals; phones show what is equipped and the best candidate for each slot, and what blocks the advice stays visible. Leveling keeps the steps, with reasons, numbers and prerequisites under Details, and leaves out charts with no data. Market deals closes the calculation and the deal alerts, tags rows with short or claimed stock, and still says when old scans are left out. In the demo workspace at 390 pixels, in Norwegian, Crafting went from about 4,300 to 3,200 pixels, Gear from 4,000 to 2,500, Leveling from 3,500 to 3,100 and Market deals from 3,400 to 2,200. No control, address, event or stored data is removed. Checked in a browser in Norwegian at phone width and English on a wide screen, with demo data.
