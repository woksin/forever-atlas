# Product backlog

Source: [MASTER_SPEC](MASTER_SPEC.md) §20 (roadmap and priorities) and §22 (defaults). This file is the single prioritized list across milestones. It records priority and target milestone, not delivery state; delivery state lives in [STATUS](../STATUS.md). Update priorities through an ADR when they change (§20).

Priority meanings (§20):

| Priority | Meaning |
| --- | --- |
| P0 | Public alpha: needed for the minimum alpha in §1.2 |
| P1 | Economics and progression expansion |
| P2 | Full guide |
| P3 | Community and advanced |

Milestone designs: [index](../design/milestones/README.md). M2-M4 detail is owned by their own tracks; entries below reflect the spec and should be reconciled with their designs.

Ordering inside a priority follows milestone order. "Blocked by" names the main dependency, not every one.

## P0 - public alpha

| ID | Item | Milestone | Spec | Blocked by |
| --- | --- | --- | --- | --- |
| B-001 | Foundation: scaffold, SQLite Chronicle, Arc proxies, MUI theme and shell, demo, CI | M0 | §4, §20 | Verification pass recorded in STATUS |
| B-002 | Workspace, import idempotency, section merge, roster, account summary, demo workspace | M1 | §7, §8, §10 | B-001 |
| B-003 | Bounded SavedVariables parser, own addon export v1, manual import preview | M1 | §10, §13, §17 | B-001 |
| B-004 | Alts Forever adapter on a pinned upstream schema, A03 dedup | M1 | §10 | B-003, pinned upstream source |
| B-005 | Onboarding wizard and Settings core (installation detection, account folders, consent) | M1 | §11.1 | B-003 |
| B-006 | Connector file watcher and dry-run import | M1 | §13.5 | B-003 |
| B-007 | Real-client verification of the addon (TOC interface, guarded APIs, blank realm) | M1 | §13, §23 | Access to a Forever client |
| B-008 | Source registry, policy matrix, provenance model (`SourceDescriptor`, health, `EvidenceRef`) | M2 | §9.3, §9.4 | B-001 |
| B-009 | Market provider discovery and normalized batch with one documented source; null flow preserved | M2 | §9.2, §12.1 | B-008 |
| B-010 | Analytical SQLite (`market.db`), retention and downsampling. Delivery note (unverified, no build or test run): `market.db` is projected from `MarketSnapshotsObserved` by a reactor; a confirmed prune turns raw observations past the raw window into hourly and daily min/median/max/count buckets; retention is per source for the installation (default 90 / 365 / kept). Forecasts, backtests and price bands read buckets beyond the raw window. Chronicle events are never removed. See [ADR 0201](../decisions/0201-analytical-market-store-retention-and-prune.md). | M2 | §6.2 | B-009 |
| B-011 | Market screener, item detail, depth, charts, watchlist, stale and offline labeling | M2 | §11.5, §15.3 | B-010 |
| B-012 | Inventory holdings across characters with unknown vs empty, reservations | M3 | §11.4 | B-002 |
| B-013 | Recipe catalog, craft graph, vendor/AH/DE valuation, depth-aware cost | M3 | §11.8, §11.9, §12.3 | B-011 |
| B-014 | Profession overview and first skill optimizer; cooldown groups | M3 | §11.7, §12.2 | B-013 |
| B-015 | Farming session journal (manual and own-addon), loot reprice, ranking with variance | M4 | §11.10, §12.4 | B-011 |
| B-016 | Agenda: timers, lockouts, regional reset rules, DST-safe instants | M4 | §11.14, §8.3 | B-003 |
| B-017 | Ledger: personal sale/purchase import, reconciliation, dedup (A16) | M4 | §11.6 | B-003 |
| B-018 | Today advisor: preferences, ranking, deterministic session plan, evidence drawer | M5 | §11.2, §12.6 | B-013, B-015, B-016 |
| B-019 | Recommendation export to addon (`Generated/Recommendations.lua`) and last-advice import | M5 | §13.4 | B-018, B-006 |
| B-020 | Backup, restore, export, workspace deletion procedure | M6 | §17, §6.3 | B-002 |
| B-021 | Loopback hardening: Host, Origin, CSRF, session credential | M6 | §6.3, §17 | B-001 |
| B-022 | Local package and self-hosted Compose with pinned Chronicle, restart test | M6 | §14.2, §6.3 | B-020 |
| B-023 | Addon zip, hashes, fresh-install test, CurseForge release workflow with manual fallback | M6 | §14.1 | B-007 |
| B-024 | Release site, user docs, privacy, known limitations | M6 | §14.2, §21 | B-022 |
| B-025 | Diagnostics, support bundle, observability baseline | M6 | §19 | B-001 |
| B-026 | Security review against the §17 threat list; findings recorded | M6 | §17 | B-021 |
| B-027 | Playwright core routes at 1440/1024/390, keyboard, light/dark, no demo values in real mode | M6 | §18, §15.5 | B-018 |
| B-028 | Self-hosted device pairing and revocation | M6 | §6.3, §7.2 | B-020 |

## P1 - economics and progression expansion

| ID | Item | Milestone | Spec | Blocked by |
| --- | --- | --- | --- | --- |
| B-101 | Second market and cross-market context; additional permitted providers (Auctionator import) | M2 | §9.1 | B-009 |
| B-102 | Journalator adapter for realized profit | M2 / M4 | §9.1, §11.6 | B-017 |
| B-103 | Transfer and logistics planner (reservations, mail, unobserved-bank blockers) | M3 | §11.4 | B-012 |
| B-104 | Portfolio and trading views, sell-through, expiry estimates | M4 | §11.6 | B-017 |
| B-105 | Calendar and notifications: quiet hours, grouping, OS notifications, addon timer export | M4 | §11.14 | B-016 |
| B-106 | Gear compare, weight sets, upgrade candidates, acquisition costs | M7 | §11.11 | Catalog versions |
| B-107 | Raid readiness, prep checklist, lockouts, ICS export | M7 | §11.13 | B-016 |
| B-108 | Quest, reputation and attunement import sections | M7 | §11.12, §11.13 | B-003 |
| B-109 | Reputation goals and estimates | M7 | §11.13 | B-108 |
| B-110 | Content timeline, verified facts, reschedules, impact graph | M8 | §11.15 | B-008 |
| B-111 | Baseline forecasts and walk-forward backtests with scorecard | M8 | §12.5 | B-010 |
| B-112 | Fixed-basket inflation index, scenarios, investment simulation | M8 | §12.5 | B-111 |
| B-113 | Global search across features | M8 | §11.15 | B-110 |
| B-114 | Application MCP server and tool layer (read-only) | M9 | §16.2 | B-018 |
| B-115 | Provider gateway, consent, advisor with evidence validation | M9 | §16.1 | B-114 |
| B-116 | Injection and cross-workspace leakage test suite | M9 | §16, A19, A20 | B-114 |
| B-117 | Optional anonymous crash reporting with preview and redaction | M6+ | §17 | B-025 |
| B-118 | Windows CI matrix for connector paths | M6 | §19 | B-022 |
| B-119 | Linux (Proton/Bazzite) support verification | M6+ | §6.3 | B-022 |
| B-327 | Gold goals: player-entered target, scope and deadline against observed gold and realized ledger pace | M4 / M5 | §11.2, §11.6, §22 | B-002, B-017 |

## P2 - full guide

| ID | Item | Milestone | Spec | Blocked by |
| --- | --- | --- | --- | --- |
| B-201 | Versioned quest and activity graph with prerequisites | M7 | §11.12 | Permitted data source |
| B-202 | Leveling route with style preferences, skip and defer | M7 | §11.12 | B-201, B-108 |
| B-203 | Training and riding assistant | M7 | §11.12 | B-201 |
| B-204 | Leveling investment analysis | M7 | §11.12 | B-202, B-018 |
| B-205 | Knowledge corrections with evidence and audit | M8 | §11.15 | B-110 |
| B-206 | Event-aware forecast adjustments, cold-start analog scenarios | M8 | §12.5 | B-111, B-110 |
| B-207 | Warcraft Logs opt-in evidence (verify Forever support) | M7 | §9.1, §11.13 | Terms review |
| B-208 | Class-specific plugin capabilities (for example hunter pets) after verified rules | M7 | §11.11 | Verified mechanics |
| B-209 | Collections: observed sections, catalog, progress | M10 | §11.16 | Verified account scope |
| B-210 | Goal tree and opportunity planning | M10 | §11.16 | B-018 |
| B-211 | Secondary and class professions where verified | M10 | §11.7 | B-014 |
| B-212 | Rich routes, TomTom waypoint export, existing leveling addon link | M10 | §11.12 | B-202 |
| B-213 | Multi-goal, multi-day scheduling | M10 | §12.6 | B-210 |
| B-214 | Accessibility audit and fixes (keyboard, screen reader, contrast, motion) | M10 | §15.5 | B-027 |
| B-215 | Localization infrastructure and locale fallback | M10 | §11.16 | None |
| B-216 | Catalog coverage report | M10 | §11.15 | B-201 |
| B-217 | Mobile-oriented reduced views for planning and reading | M6+ | §11 | B-027 |

## P3 - community and advanced

| ID | Item | Milestone | Spec | Blocked by |
| --- | --- | --- | --- | --- |
| B-301 | Outbound community contributions with preview-equals-payload | M10 | §11.15, §11.16 | Policy review |
| B-302 | Inbound moderated contributions with license, quality score, source trace | M10 | §11.15 | B-301, legal review |
| B-303 | MCP write tools, narrowly scoped and approved | M9 | §16.2 | B-114 |
| B-304 | Remote MCP over HTTPS with scoped auth | M9 | §16.2 | B-114, security review |
| B-305 | Native Chronicle kernel bundling | M6+ | §6.3, §14.2 | Supported kernel binary and license check |
| B-306 | macOS and ARM builds | M6+ | §14.2 | Client behavior verified |
| B-307 | Hosted community service (Mode C) | Post-M10 | §6.3 | Separate product decision; tenancy and privacy review |
| B-308 | Additional game flavors | Post-M10 | §11.16 | Forever stable |
| B-309 | Raid roster with member consent | Post-M10 | §11.13 | Provider terms and consent flow |
| B-310 | Supported server database after load tests | Post-M10 | §6.3 | Measured need |

## Addon landscape opportunities

Source: [ADDON_LANDSCAPE](ADDON_LANDSCAPE.md) section 6. Rows are in rank order. Effort (S, M, L) and priority are suggestions pending an ADR (see §20). The Spec column cites the existing design they extend; every adapter needs a pinned upstream schema and a consented fixture, and complements the in-game addon rather than duplicating it.

| ID | Item | Milestone | Spec | Blocked by |
| --- | --- | --- | --- | --- |
| B-311 | [P1, M] Auctionator price adapter: aged, labelled price snapshot from a user-chosen SavedVariables file | M2 | §9.1, §10 | B-008, B-009, consented sample and verified schema |
| B-312 | [P0/P1, S] Addon compatibility and coexistence center: TOC scan of approved AddOns folder, Interface and SavedVariables age, overlap and adapter status | M1 / M6 | §10, §11.1 | B-005 |
| B-313 | [P1, M] Syndicator and BagSync inventory adapters with dedup against Alts Forever (auctions, guild banks, currencies). Syndicator bags, bank, mail, own auctions and money are written (not compiled, see `docs/integrations/syndicator.md`); BagSync bags, bank, mail, own auctions, money and named currencies are written (not compiled, see `docs/integrations/bagsync.md`); guild bank and BagSync equipment (no slot stored) remain | M1 / M3 | §10 | B-004, B-012, verified schemas |
| B-314 | [P1, M] Lockout and instance-cap import (own addon, Alts Forever, AltStable, Nova Instance Tracker) into Agenda; verify the 10-per-hour account cap | M4 | §8.3, §11.14 | B-016, live client verification |
| B-315 | [P1, M] Quest progress adapters (Questie, Guidelime, RestedXP) and addon export of quests, reputation and attunement sections | M7 | §11.12, §11.13 | B-108, verified schemas, licence review |
| B-316 | [P1, M] Shopping-list export from Workshop plans to Auctionator; TSM groups only after terms review | M3 / M5 | §11.8 | B-013, verified import formats |
| B-317 | [P1, M] Farm-session importers (Gathering, LootAppraiser Reloaded, Kiwi Farm) | M4 | §11.10 | B-015, verified schemas |
| B-318 | [P2, L] Real recipe catalog and known-recipe import (Alts Forever, AltStable, Forever Alts, Recipe Master) | M3 | §11.7, §11.8 | B-013, permitted recipe dataset |
| B-319 | [P2, M] GatherMate2 node import for farm route ranking by zone and node density | M4 | §11.10 | B-015, verified schema, data provenance |
| B-320 | [P2, L] AllTheThings collection adapter and ATT-derived collectible catalog evaluation (MIT) | M10 | §11.16 | B-209, bounded parser limits |
| B-321 | [P2, M] Forever-only progression observers: Legacy points and challenges, Well Rested rank, library books, new-in-Forever quests | M7 | §11.12, §13 | B-007, verified APIs |
| B-322 | [P2, L] Item source and drop lookup from a permissive dataset (ATT first; AtlasLoot is GPL-2.0) | M7 | §11.11 | Licence review |
| B-323 | [P2, S] AutoBiographer character journey import (timeline of levels, travel, events) | M10 | §11.16 | B-003, licence check |
| B-324 | [P2, S] Mail expiry and cooldown reminders in Agenda with OS notification | M4 | §11.14 | B-105 |
| B-325 | [P3, S review then M] Terms review and optional adapters for TradeSkillMaster, Auctioneer and Auction House DataBase | M2 | §9.1 | Terms review |
| B-326 | [P3, S] Ruleset and flavor probe: confirm Forever rulesets (including any Hardcore-like mode), Classic Era and Anniversary clients as separate flavors | M1 / Post-M10 | §11.16, §22 | Live clients, B-308 |

## Proposed companion slices (landscape refresh)

New slices from the player and product review of [STATUS](../STATUS.md), the [landscape](ADDON_LANDSCAPE.md) and the non-goals. None needs unverified game data except those marked Blocked. All addon items are read-only and never act in the game. Priority and size are in the first bracket (S under 1 week, M 1 to 3 weeks).

| ID | Item | Milestone | Spec | Blocked by |
| --- | --- | --- | --- | --- |
| B-328 | [P1, S] Command palette actions, not only navigation: "Add reminder", "Log farm session", "Add gold goal", "Switch character filter", "Copy recap". Value: keyboard-first use of the commands players repeat. Builds on: palette (B-113), reminder, farm journal and goal commands, Characters filter. Data: user-entered only. | M8 | §11.2, §15.5 | B-113 |
| B-329 | [P1, S] Per-character login checklist: one card of what to do when logging in as this character (ready cooldowns, mail expiring, repair needed, near-full bags, timers due, Today picks). Value: the answer to "what do I do on this alt". Builds on: Today candidates, Agenda items (`useAgendaItems`), equipment audit, storage capacity, character hub. Data: already observed; stale sections shown as stale, never as done. | M5 | §11.2, §11.3 | B-018 |
| B-330 | [P1, M] Estimate-versus-outcome scorecard: compare Today and Farming estimates with realized ledger cash and finished sessions per week, as ranges, without recalibrating rankings. Value: players see whether advice was worth following. Builds on: saved decisions, farm-session links, ledger, Recap. Data: recorded evidence only; needs enough linked sessions, otherwise shows "not enough history". | M5 / M4 | §11.2, §12.4 | B-018, B-015 |
| B-331 | [P1, S] Data-quality inbox: one list of import problems with a fix action each (unmapped characters, stale or missing sections, uncatalogued IDs, adapter files older than the game data, skipped rows counted by importers). Value: players trust the numbers. Builds on: Data coverage, setup checklist, connector source history, import previews. Data: already recorded by importers. | M1 / M6 | §10, §11.1 | B-005 |
| B-332 | [P1, S] "Where is it?" answer card in global search: an item hit expands to holders, mail in transit, gear-set membership, reserves and keep rules, watchlist and latest labelled ask. Value: one answer instead of five pages. Builds on: `SearchWorkspace`, holdings, outgoing mail, gear sets, Sell keep items, market read models. Data: observed; unknown stays unknown. | M8 | §11.4, §11.15 | B-113 |
| B-333 | [P1, M] Gold goal feasibility: for a goal with a deadline show the required gold per day against realized ledger pace, observed farm rates and liquid sell-advice stock, as ranges with evidence. Value: tells the player if the deadline is realistic and what would close the gap. Builds on: gold goals (B-327), farming ranking, Sell advisor, Ledger. Data: observed or user-entered; no forecast promised without history (non-goal). | M5 | §11.2, §11.6 | B-327, B-015 |
| B-334 | [P2, S] Since-last-visit digest: on opening the app, list what changed since the previous visit (new imports, expired or newly ready timers, alert changes, goal progress). Value: orients a returning player in seconds. Builds on: Recap blocks, notifications, import history, Agenda. Data: stored events with timestamps; per-browser last-visit mark. | M5 | §11.2 | B-018 |
| B-335 | [P2, S] Goal-driven onboarding presets: during `/welcome` ask what the player wants first (level an alt, earn gold, level professions, raid readiness, collect) and set Today preferences, nav emphasis and the first checklist steps. Value: a useful first session without reading docs. Builds on: setup checklist, Today preferences, goal tree. Data: user-entered; everything stays editable. | M1 / M5 | §11.1 | B-005 |
| B-336 | [P2, S] Saved views: named per-workspace filter sets (character, kind, scope) for Today, Agenda, Inventory and Progression, pinned to navigation and the palette. Value: one click to "my main's raid prep". Builds on: URL filters, Characters filter, palette. Data: user-entered, stored per workspace. | M10 | §15.3, §15.5 | B-027 |
| B-337 | [P1, S] Addon `/atlas stale` self-check (read-only): list which sections have not been observed on this character recently and the in-game step to refresh each, using the Data coverage guidance wording. Value: fix gaps at the keyboard before alt-tabbing. Builds on: addon observers and their timestamps, coverage guidance. Data: own observation times only. | M1 | §13.2, §13.3 | B-007 |
| B-338 | [P2, M] Addon tooltip line "Also on: <alt> bags 3, mail 2 (age)" from a cached holdings export, shown only when no Syndicator or BagSync is loaded. Value: alt ownership without another bag addon. Builds on: generated caches (mail, shopping), holdings read models, coexistence rules. Data: observed holdings with age. Blocked: tooltip hook behaviour on Forever and cache size limits unverified. | M5 | §13.3, §13.4 | B-007, B-019 |
| B-339 | [P3, S] Addon Data Broker text feed ("Atlas: 3 due") from the last cached recommendations, for Titan Panel and similar bars. Value: cheap in-game exposure. Builds on: Recommendations cache and last-advice import. Data: cached advice with its age. Blocked: LibDataBroker availability and display addons on Forever unverified. | M5 | §13.4 | B-019, B-007 |
| B-340 | [P1, S] Source preference per section: when Alts Forever, the own addon or another adapter disagree on gold, professions or bags, show both values with ages and let the player pin the preferred source. Value: removes silent double counting doubts. Builds on: A03 dedup, import history, adapter labels. Data: already imported; choice is user-entered. Written, not built or run: per-character pin for gold, professions, bags and bank, see [ADR 0151](../decisions/0151-section-source-preference.md). | M1 / M3 | §10, §10.1 | B-004 |
| B-341 | [P2, M] Leveling ETA per character: range to the level cap from played-time snapshots and AutoBiographer level moments, with sample size shown. Value: realistic expectations for alts. Builds on: Progression → Leveling pace, journey timeline, played-time section. Data: observed snapshots; hidden below a minimum number of level samples. | M7 | §11.12 | B-202 |
| B-342 | [P2, S] Recap comparison and personal records: this period against the previous one and the best week for realized cash, farming hours and levels gained. Value: motivation without gamified nagging. Builds on: Recap blocks and period selection, ledger, farm sessions, journey. Data: already recorded; unknown periods shown as such. | M5 / M10 | §11.2, §11.16 | B-018 |
| B-343 | [P1, S] Edit goals in place: change a goal's measure, owners, scope and deadline with an audit line, instead of archive and redefine (known gap in STATUS Goal tree). Value: plans change weekly and re-entering them is why trackers get abandoned. Builds on: goal tree, gold goals, goal feasibility. Data: user-entered. | M10 / M5 | §11.16 | B-210 |
| B-344 | [P2, S] Keyboard map: a `?` overlay listing shortcuts, plus `g` then a letter navigation (g t Today, g a Agenda, g i Inventory) and `/` to focus search, with a Settings toggle. Value: the keyboard-first habit players know from addons and bag search. Builds on: command palette and its actions (B-328), accessibility audit. Data: none. | M10 | §15.5 | B-027 |
| B-345 | [P1, S] Honest empty states: every list screen says why it is empty (nothing imported, section never observed, filter hides everything, genuinely none) and offers one action (import, open Data coverage, clear filter). Value: new players stop reading blank pages as broken. Builds on: `QueryState`, Data coverage, setup checklist, saved filters. Data: none; reuses coverage state. | M1 / M6 | §2.1, §15.3 | B-005 |
| B-346 | [P2, M] Narrow-screen shell: bottom tab bar for Today, Agenda, Inventory, Market and More, tables that collapse to cards, sticky primary action. Value: check timers and the shopping list on a phone beside the game. Builds on: partial mobile views (B-217), 390 px Playwright routes. Data: none. | M6 / M10 | §15.5, §18 | B-027 |
| B-347 | [P2, M] Import into an existing workspace: preview a workspace export against a live workspace (new, identical, conflicting rows by identity), then merge with per-section choice. Value: combine a laptop and a desktop workspace without re-entering goals. Builds on: workspace import (ADR 0136), import idempotency and section merge, source preference (B-340). Data: exported files only. Needs an ADR on conflict rules. | M6 | §6.3, §10 | B-020 |
| B-348 | [P1, M] Character identity hygiene: rename, realm transfer and faction change as a user-confirmed link between two roster entries, plus archive for alts not observed for N days (hidden from Today and totals, history kept). Value: stops double counted gold and ghost alts after a transfer or deleted character. Builds on: roster, A03 dedup, Data-quality inbox (B-331), retention prune. Data: user-confirmed; never inferred automatically. | M1 / M6 | §8, §10 | B-002 |
| B-349 | [P2, M] Week planner across features: lay out the week from the player's stated hours, placing cooldown crafts, goal deadlines, raid plans, expiring mail and farm blocks on the Agenda week, with the reason for each placement. Value: one plan instead of five tabs; matches how alt-heavy players schedule. Builds on: Agenda week, Today deterministic planner, Workshop plans, goal feasibility. Data: already stored; no new game data. Ranges, no promises. | M5 / M4 | §11.2, §11.14 | B-018 |
| B-350 | [P2, M] Profession level-up affordability: cost range to reach a target skill next to cash reserve, gold goals and expected farm income, with who is short. Value: answers "can I afford to level alchemy this week". Builds on: Professions optimizer, Workshop depth-aware cost, gold goals, reserves. Data: user-entered target and observed skill. Blocked: real recipe catalog (B-318). Until then only recipes the player entered. | M3 / M5 | §11.7, §12.3 | B-318 |
| B-351 | [P2, S] Addon login panel instead of chat spam: opt-in small frame once per login with this character's due timers, expiring mail and cached login checklist (B-329), dismissible and rate limited, nothing printed to chat. Value: the reminder players expect from alt addons, without noise. Builds on: cached Agenda export, login count, Atlas hub. Data: cached export with age; shows "stale" when old. Blocked: frame behaviour on Forever unverified. | M5 | §13.4 | B-007, B-329 |
| B-352 | [P3, S] Minimap and Data Broker tooltip detail: hovering the launcher lists the next five due items across alts with ages, and matching Titan or ChocolateBar text from B-339. Value: glanceable status without opening a window. Builds on: launcher, cached Agenda and Recommendations, B-339. Data: cached export only. Blocked: display addons on Forever unverified. | M5 | §13.4 | B-339, B-007 |
| B-353 | [P2, S] Addon hub "Where is it?" box: type an item name or ID and see alts, containers, mail and age from the cached holdings (B-338), inside the Atlas hub, read-only. Value: the answer without leaving the game when no bag-search addon is installed. Builds on: alt holdings cache, search ranking from the app, coexistence rules. Data: observed holdings with age. Blocked: cache size limits on Forever unverified. | M5 | §13.3, §13.4 | B-338 |
| B-354 | [P2, S] MCP prompts and resources: named read-only prompts ("plan my session", "weekly review", "why is this stale") and a workspace summary resource, each instructing the model to cite evidence references. Value: assistants answer well without the player writing a prompt. Builds on: application MCP server and tool layer, evidence drawer, injection test suite. Data: existing read tools; no new data. | M9 | §16.2 | B-114, B-116 |
| B-355 | [P2, M] MCP `explain_figure` tool: given a figure id from a screen or tool result, returns inputs, source labels, ages and assumptions, or says it is unknown. Value: lets an assistant and the player check a number rather than trust it. Builds on: provenance and `EvidenceRef`, evidence drawer, scorecard. Data: existing evidence; needs stable figure ids on cards. | M9 | §9.4, §16.2 | B-114 |
| B-356 | [P1, S] Connector doctor: one check of the configured WTF paths that reports missing account or realm folders, SavedVariables files older than the last play, unreadable or locked files, and the last import per file, with the next step. Value: first thing a player runs when "nothing imports". Builds on: watcher and dry-run import, installation detection, diagnostics. Data: local file metadata only. | M1 / M6 | §11.1, §13.5 | B-006 |
| B-357 | [P2, S] Connector "waiting for logout or reload" hint: when the game is running and the file has not changed, show that SavedVariables are written on reload or logout, and offer the import after the next write. Value: removes the main cause of "my data is old". Builds on: Connector watcher, Data coverage guidance. Data: local process and file time only. Blocked: process detection per OS (Windows first). | M1 | §13.5 | B-006 |

## Batch 3 (CurseForge category review: alts, bags, auction, gold, reminders)

Source: review of popular addon categories in [ADDON_LANDSCAPE](ADDON_LANDSCAPE.md) against the gaps listed in [STATUS](../STATUS.md). Rows are read-only and never act in the game. No row ships item lists, recipe data or prices; items come from the observed catalog or the player. Rows marked Blocked need verification before their blocked part starts.

| ID | Item | Milestone | Spec | Blocked by |
| --- | --- | --- | --- | --- |
| B-358 | [P1, S] Goal tree gaps closed: goal deadlines appear in Agenda, a parent goal completes from its sub-goals, and item goals can be found by name from the observed catalog. Value: goals show up where the player already looks and finish by themselves. Builds on: goal tree, gold goal deadlines, Agenda, item catalog. Data: user-entered goals; observed catalog names. | M10 / M4 | §11.14, §11.16 | B-210, B-343 |
| B-359 | [P1, M] Per-goal next steps with real rows: a goal step links to the exact shopping need, route, recipe or character it concerns, not only a screen. Value: "what do I do for this goal today" has one click as an answer. Builds on: goal tree, shopping list, Workshop plans, restock targets. Data: already stored; steps without a known row say so. | M10 / M5 | §11.16, §12.6 | B-210 |
| B-360 | [P1, S] Recurring custom reminders: daily, weekly or every N days at a chosen local time or regional reset, per character or account, with snooze and skip once. Value: the repeating chores players set in reminder addons (weekly raid night, cooldown craft) without re-adding them. Builds on: Agenda timers, regional reset rules, DST-safe instants, notification quiet hours. Data: user-entered rule; next instant computed, never invented. | M4 | §8.3, §11.14 | B-016, B-105 |
| B-361 | [P1, S] Raid prep to restock bridge: a raid prep checklist item can name consumables the player chooses, create restock targets for the raiders, and show each alt's shortfall from observed holdings. Value: the consumables-before-raid routine from raiding addons, from data already stored. Builds on: raid prep, restock targets, holdings, Mail routing. Data: player-chosen items and amounts; holdings with age; unobserved bank shown as unknown. | M7 / M3 | §11.4, §11.13 | B-107, B-012 |
| B-362 | [P2, S] Character roles: tag a character as main, banker, crafter, farmer or custom, used as a default in Mail routing, Storage, Today and filters. Value: banker and crafter alts are how players organize accounts; Atlas should follow it. Builds on: roster, saved views, Mail routing rules. Data: user-entered, stored per workspace. | M1 / M3 | §11.3, §11.4 | B-002 |
| B-363 | [P1, S] Mail routing capacity guard: before a route is shown as ready, warn when the target character's observed free bag slots or mail capacity cannot take it. Value: avoids routes that fail at the mailbox. Builds on: Mail routing, per-container capacity and free slots, login checklist. Data: observed capacity with age; unknown capacity shown as unknown, not as room. | M3 | §11.4 | B-103 |
| B-364 | [P2, S] Wanted items list: items the player wants (by id from the observed catalog) with an owner character, optional target price and note; marked done when observed in holdings and surfaced when a labelled ask is at or below target. Value: the wishlist players keep in notes, tied to Market and holdings. Builds on: watchlist, deal finder, holdings, item catalog. Data: user-entered; asks are labelled with source and age. | M2 / M3 | §11.4, §11.5 | B-011, B-012 |
| B-365 | [P2, S] Alt gold distribution: gold per character beside a per-character reserve the player sets, role (B-362) and goal needs, listing spare and short amounts with ages, as a suggestion to move gold by hand. Value: answers "which alt should hold the gold" without a spreadsheet. Builds on: gold history, gold goals, roster. Data: observed gold with age; reserve user-entered; no transfers are made. | M5 | §11.3, §11.6 | B-362, B-327 |
| B-366 | [P1, M] Deposit and cut aware net on sell advice and Market deals: subtract auction deposit and house cut from labelled asks so the net matches what the player receives. Value: closes the known deal finder gap that overstates margins. Builds on: deal finder, sell advice, ledger realized net. Data: observed deposit from own auctions where recorded. Blocked: Forever deposit and cut rules and duration options are unverified; no rates are assumed. | M2 / M4 | §11.5, §12.1 | B-009, B-007 |
| B-367 | [P1, S] Own-auction relist worklist: per character, auctions that expired, were undercut or are about to end, ordered by value at risk with the current labelled ask and sell-through band, for the player to relist by hand. Value: the daily auction chore as one list instead of checking each alt. Builds on: own auctions from addon and adapters, undercut alerts, sell-through bands. Data: observed auctions with age; stale auction data is labelled and not ranked. | M4 | §11.6, §11.14 | B-017, B-105 |
| B-368 | [P2, S] Alt leveling queue: rank the alts the player marks as leveling by ETA to cap (B-341), time since last played and professions waiting on level, with the reason per row. Value: picks tonight's alt from data. Builds on: leveling ETA, played-time pace, roster, Today preferences. Data: observed snapshots; hidden below minimum samples. Rested state is shown only if the addon records it; its API on Forever is unverified. | M7 / M5 | §11.12, §11.2 | B-341 |
| B-369 | [P2, M] Addon tooltip line "Needed for": restock target, goal, production plan or keep rule that mentions the hovered item, from a cached export and shown only when no other addon owns that line. Value: stops selling something an alt needs. Builds on: generated caches, restock targets, Never sell list, goal steps. Data: cached export with age. Blocked: tooltip hook and cache size limits on Forever unverified. | M5 | §13.3, §13.4 | B-338, B-007 |
| B-370 | [P1, M] Login route: the order of characters to log into this session by due value (ready cooldowns, expiring mail, lockout resets, auction relists, login checklist rows), with the reason and an estimate range per stop. Value: alt addons list tasks; this answers which alts are worth logging in and in what order. Builds on: login checklist, Today ranking, Agenda, B-367, session length preference. Data: already stored; characters with stale data are listed last and labelled. | M5 | §11.2, §12.6 | B-329, B-018 |
| B-371 | [P2, S] Import diff summary: after each import, show what changed per character and section (gold, items, professions, quests, skipped rows) against the previous import, with a link to the Data-quality inbox. Value: confirms the import did what the player expects. Builds on: import history, idempotent section merge, data-quality inbox. Data: stored imports; unchanged sections say unchanged. | M1 | §10.1, §11.1 | B-331 |
| B-372 | [P2, M] Consumption rate estimates for restock targets: ranges for how fast an item decreases between observations on a character, shown with sample count next to the target and withheld under a minimum. Value: sets sensible restock amounts from the player's own use, not guessed numbers. Builds on: restock targets, inventory snapshots, mail and auction observations to rule out transfers. Data: observed holdings only; deltas explained by mail, auctions or trades are excluded and counted. | M3 | §11.4, §12.1 | B-012 |

### Queue order (Batch 3, unblocked rows by priority)

1. P1: B-370 login route, B-367 own-auction relist worklist, B-358 goal tree gaps, B-360 recurring reminders, B-363 mail routing capacity guard, B-361 raid prep to restock, B-359 per-goal next steps.
2. P2: B-362 character roles, B-371 import diff summary, B-364 wanted items, B-365 alt gold distribution, B-368 alt leveling queue (rested part waits on verification), B-372 consumption rate estimates.
3. Blocked, not queued: B-366 (deposit and cut rules), B-369 (tooltip hook on Forever).

## Batch 4 (hygiene, quality of life, cross-feature analytics, in-game reads)

Source: review of Batch 1 to 3 against [STATUS](../STATUS.md) and the categories in [ADDON_LANDSCAPE](ADDON_LANDSCAPE.md) (instances, reputation, cooldowns, collections, group prep, class helpers, accessibility, onboarding, assistants). Rows are read-only and never act in the game: addon rows print or show cached data and never target, trade, mail, queue or click. No row ships item lists, recipe data, reputation thresholds or collectible catalogs; those come from the observed catalog or the player, and rows that need a catalog or an unverified Forever API are marked Blocked.

| ID | Item | Milestone | Spec | Blocked by |
| --- | --- | --- | --- | --- |
| B-373 | [P1, S] Undo for player-entered changes: after deleting or archiving a goal, reminder, restock target, wanted item, keep rule, character link or saved view, show an "Undo" toast and a per-workspace "Recent changes" list that reverses the change with a compensating event. Value: players stop fearing the delete button and abandoning trackers after a mistake. Builds on: event model compensating events (§8), goal edit audit lines (B-343), archive commands. Data: user-entered; undo window and list length are settings; imported observations are never undone this way. | M10 | §8, §15.5 | B-343 |
| B-374 | [P1, S] Bulk edit on list screens: select several restock targets, reminders, wanted items, goals or saved views and change character, scope, role or archive state in one step, with a preview of each row before and after and one Undo. Value: alt-heavy players maintain dozens of near-identical rows. Builds on: restock targets applied to several characters, character roles (B-362), Undo (B-373). Data: user-entered; rows the player cannot change (observed) are not selectable. | M10 | §11.4, §15.3 | B-373, B-362 |
| B-375 | [P2, S] Print and plain-text views: printable shopping list, login route, raid prep checklist, week plan and mail routes with a print stylesheet (no colour-only meaning, ages kept) and "Copy as text" for each. Value: a sheet beside the keyboard or a note for a guildmate, without a screenshot. Builds on: shopping list text and CSV export, login route (B-370), raid prep, week planner, mail routing. Data: the figures shown on the screen with their ages and labels. | M6+ | §11.2, §15.5 | B-370 |
| B-376 | [P2, M] Reputation rate and ETA from sessions: link a farm session to a reputation goal and show reputation gained per hour as a range from observed standing values before and after, with sample count and the goal ETA. Value: tells the player whether a rep grind is hours or weeks, from their own play. Builds on: reputation section and goals (B-109), farm sessions, journal, Agenda. Data: observed standings with ages; withheld under a minimum of sessions; no turn-in or source tables shipped, and a standing without observed numbers stays unknown. [Implemented, unverified](../STATUS.md#reputation-rate-and-eta-from-sessions-b-376). | M7 / M4 | §11.10, §11.13 | B-109, B-015 |
| B-377 | [P2, L] "Who still needs it" collections view: for mounts, pets and appearances, list which alts or the account still lack an observed collectible, with the evidence and age. Value: the transmog and mount hunter's question across alts. Builds on: collections section (B-209), ATT-derived catalog evaluation (B-320). Data: observed collections only. Blocked: account versus character scope, collection APIs and a permitted collectible catalog on Forever are unverified. | M10 | §11.16 | B-209, B-320, B-007 |
| B-378 | [P1, S] Group run prep card: for a planned raid or dungeon run, one card per character with lockout state, shortfall against the raid prep consumables, repair and gear-audit flags, ready cooldowns and a "Copy as text" summary the player may paste to the party by hand. Value: arrive prepared instead of discovering the gap at the door; the answer to group-finder prep. Builds on: raid prep, Restock bridge (B-361), Agenda lockouts, equipment audit, login checklist. Data: already stored; stale sections are labelled, never assumed ready. | M7 / M5 | §11.13, §11.2 | B-361, B-329 |
| B-379 | [P1, S] Weekly lockout matrix: instance by character grid for this reset showing saved, unsaved, resetting soon and unknown, with the account entry-cap state from B-314 and the alts that could still run each instance. Value: the per-reset sweep across alts without logging in to each. Builds on: Agenda lockouts, instance entry log (B-314), regional reset rules, character roles. Data: recorded or observed lockouts only; no instance list shipped, instances come from observations. | M4 | §8.3, §11.14 | B-314, B-016 |
| B-380 | [P1, S] Idle cooldown tracker: for each profession cooldown craft, the days a character was ready but not used, with the value range left on the table from Workshop output values and sample count. Value: shows which alts' cooldowns are being wasted. Builds on: Agenda cooldown states, cooldown groups, Workshop valuation, ledger. Data: observed cooldown readiness and later use; characters with unknown cooldown state are excluded and counted. | M4 | §11.7, §11.14 | B-014, B-016 |
| B-381 | [P2, S] Class restock templates: player-defined named sets of restock targets applied to every character of a class or role and re-applied when a new alt appears. Value: one definition for every hunter or healer alt instead of copying lists. Builds on: restock targets, character roles (B-362), class from the roster. Data: user-entered; Atlas ships no item lists and the player picks items from the observed catalog. | M3 | §11.4 | B-362, B-012 |
| B-382 | [P2, M] Storage and retention view: size of each local SQLite store and event category, per-source retention settings, a dry-run that previews what a prune removes, and honest notes on what immutable events cannot erase. Value: long-term users keep the app fast and know where disk goes. Builds on: analytical retention (B-010), connector backup retention, workspace deletion (B-020), diagnostics. Data: local file metadata and counts; a prune never touches player-entered goals or ledger rows. Delivery note (unverified, no build or test run): the read-only view is ADR 0188; per-source retention settings, the dry-run preview (rows by source, resolution and age) and the confirmed prune of `market.db` are [ADR 0201](../decisions/0201-analytical-market-store-retention-and-prune.md). The prune can delete only rows of the two analytical tables. Open: connector backup counts and sizes are still not reported to Atlas. | M6 | §6.2, §17 | B-010, B-020 |
| B-383 | [P2, S] Guided tour and evidence glossary: a replayable first-run tour on the demo workspace (import, Today, Agenda, Inventory, Market) and glossary popovers for labels such as range, inferred, stale, observed and fixture. Value: new players learn why figures carry ranges and ages. Builds on: onboarding presets (B-335), honest empty states (B-345), completeness chips. Data: none; the tour only uses labelled demo data and never real values. | M1 / M10 | §11.1, §15.5 | B-335, B-345 |
| B-384 | [P2, S] Display preferences: text size, row density, high contrast, reduced motion and chips that carry text or icon so no state depends on colour alone, stored per device. Value: readable for colour-blind, low-vision and motion-sensitive players beyond the audit baseline. Builds on: accessibility audit (B-214), theme, completeness and confidence chips. Data: user-entered settings only. | M10 | §15.5 | B-214 |
| B-385 | [P2, S] Addon `/atlas due [character]`: on request, print the next few due items for this or a named alt (timers, expiring mail, lockout resets, login checklist rows) from the cached Agenda and Recommendations exports, each with its age; nothing prints on login. Value: ask the question in game without alt-tabbing, unlike login spam. Builds on: generated caches, `/atlas stale` (B-337), login checklist (B-329). Data: cached export with age; an older cache says how old and that the app should be refreshed. | M5 | §13.3, §13.4 | B-329, B-019 |
| B-386 | [P2, S] MCP hygiene tools: `what_changed_since` (the since-last-visit digest of B-334 as data) and `list_data_gaps` (the Data-quality inbox of B-331 with fix hints), read-only, each result citing evidence references. Value: an assistant can answer "what changed and what should I fix first" without scraping screens. Builds on: application MCP server, since-last-visit digest, Data-quality inbox, `explain_figure` (B-355). Data: stored events and quality findings; unknown stays unknown. Delivery: [implemented, unverified](../STATUS.md#m9--ai-advisor-and-application-mcp-track-h). | M9 | §16.2 | B-334, B-331, B-114 |
| B-387 | [P2, M] Activity yield comparison: realized gold per hour by activity (farm sessions, cooldown crafts, auction trading, raid cash) over a chosen period as ranges with session counts, beside the Today estimates. Value: shows what actually paid for this player instead of the generic best-farm answer. Builds on: farm sessions, ledger, Recap comparison (B-342), scorecard (B-330). Data: recorded sessions and realized ledger only; activities with too few samples are listed as insufficient and not ranked. [Implemented with farming ranges; other activities lack paired cash and time evidence](../STATUS.md#activity-yield-comparison-b-387). | M4 / M5 | §11.6, §11.10, §12.4 | B-330, B-342 |

### Queue order (Batch 4, unblocked rows by priority)

1. P1: B-379 weekly lockout matrix, B-378 group run prep card, B-380 idle cooldown tracker, B-373 undo for player-entered changes, B-374 bulk edit (after B-373 and roles).
2. P2: B-385 addon `/atlas due`, B-387 activity yield comparison, B-376 reputation rate and ETA, B-375 print and plain-text views, B-381 class restock templates, B-384 display preferences, B-383 guided tour and glossary, B-382 storage and retention view.
3. Blocked, not queued: B-377 (collections scope, APIs and a permitted catalog unverified).

## Batch 5 (glue, consistency, completeness, scale)

Source: review of Batches 1 to 4 against [STATUS](../STATUS.md), [ADDON_LANDSCAPE](ADDON_LANDSCAPE.md) and the sections `WorkspaceMerge.NotMergedSections` and the export audit ([ADR 0136](../decisions/0136-workspace-import.md)) still leave out. Most rows join shipped slices: one vocabulary for ranges and ages, links between screens, claims that overlap, large workspaces, merge and export coverage, addon capture gaps and MCP parity. Rows are read-only and never act in the game. Nothing ships item, recipe or source tables; unknown stays unknown and every figure keeps its range and age. AI privacy settings, advisor credentials and crash consent stay out of files by design (ADR 0136).

| ID | Item | Milestone | Spec | Blocked by |
| --- | --- | --- | --- | --- |
| B-388 | [P1, M] Merge the remaining player-entered sections: bring week blocks, character roles, wanted items, gold reserves and identity decisions (links, dismissed suggestions, archived characters) from an export into an existing workspace with per-row new, identical and conflicting choices, as B-347 does for the earlier sections. Value: a second computer or a restored backup no longer drops the newest planning rows or forces a full new-workspace import. Builds on: import into an existing workspace (B-347), `NotMergedSections`, character identity hygiene (B-348), roles (B-362), wanted items (B-364), alt gold distribution (B-365). Data: player-entered rows only; identity decisions that point at a character the target lacks are held and listed. World buff timers and the loot log stay out because the SavedVariables import brings them in per account (they remain named in the preview). | M6 | §7, §8, §17 | B-347, B-348 |
| B-389 | [P2, M] Export and import for saved production plans and currency history: add saved production plans with their step inputs and older retained currency snapshots to the workspace export, new-workspace import and merge, with the original price ages and a note that restored prices are old. Value: closes the two data gaps ADR 0136 still lists, so a backup restores what the player planned. Builds on: saved production plan snapshots (ADR 0028), character currencies (ADR 0139), workspace export and import, merge preview. Data: user-saved plans and observed snapshots with their own ages; a restored plan is advice from its saved date and is never repriced silently. | M6 / M3 | §8, §11.8, §17 | B-347 |
| B-390 | [P1, M] Large workspace performance budget: a generated stress workspace (for example 60 characters, several hundred thousand stacks and two years of observations), measured budgets for opening Today, Inventory, Market and global search, import and projection rebuild, and list virtualization or paging where a budget is missed. Value: long-term alt collectors keep a fast app instead of a slow one that they abandon. Builds on: synthetic fixtures (ADR 0023), storage view (B-382), global search, Chronicle read models. Data: synthetic only, labelled as such and never mixed into a real workspace; budgets are recorded in docs and a CI check reports regressions. | M10 | §4, §15.4, §19 | B-382 |
| B-391 | [P1, M] One evidence vocabulary: a shared age, range and confidence label (observed, inferred, estimated, fixture, stale, unknown) with one set of per-section staleness limits, used by every screen, export, MCP result and addon line, plus an audit that lists screens still formatting figures their own way. Value: the same number reads the same on Today, Inventory, Market, Agenda, Recap and in-game, so ages and ranges are comparable across screens. Builds on: completeness chips, honest empty states (B-345), explain_figure (B-355), glossary (B-383). Data: none new; the limits are settings with the current values as defaults, and no screen shows a point value where the source holds a range. | M10 | §9.4, §15.5 | B-345 |
| B-392 | [P1, S] Cross-screen item, character and goal links: every item, character, goal and timer name opens a small card with the same four answers (where is it, what needs it, what is it worth with range and age, what is due) and "Open in" jumps to the owning screen with the filters kept and a back path. Value: the player follows a question across Inventory, Workshop, Market, Agenda and goals without retyping a search. Builds on: "Where is it?" (B-332), "Needed for" (B-369), goal next-step links (ADR 0172), saved views (B-336), global search. Data: already stored; an item the catalog has never observed shows its id only and says so. | M10 | §11.2, §15.3 | B-332, B-336 |
| B-393 | [P1, S] Capture gap hints: per character and section, say why data is missing and what the player can do in game (open the Trade Skill window once, open the bank, open the mailbox, log out to write SavedVariables, enable the observer), with the age of the last capture and the addon version that wrote it. Value: most missing numbers are a window the player never opened, so the fix becomes a clear step. Builds on: Data coverage, Data-quality inbox (B-331), `/atlas stale` (B-337), observed recipes (B-318), connector doctor (B-356). Data: capture metadata already exported; withheld when the addon is too old to say, which is shown as unknown. | M1 / M5 | §10, §13.3 | B-331, B-337 |
| B-394 | [P2, M] MCP coverage parity: read-only tools or resources for the screens added since the MCP server shipped (login route, lockout matrix, group run prep, idle cooldowns, alt gold distribution, goal tree gaps, alt leveling queue, restock gaps, activity yield), each result with evidence references, ages and ranges, and a test that lists any screen without an MCP twin or a recorded reason. Value: an assistant can answer what the screens answer, with the same honesty. Builds on: application MCP server, MCP hygiene tools (B-386), `explain_figure` (B-355), advisor trust boundaries (ADR 0080). Data: stored events and read models; no write path, and no figure without its evidence. | M9 | §16.2 | B-386, B-355 |
| B-395 | [P1, M] Adapter drift report: when a third-party SavedVariables file or the addon export no longer matches the pinned layout (missing field, new version, changed shape after a Forever patch), name the adapter, the missing fields and the last good import, keep the older data with its age and stop silently importing partial rows. Value: the first Forever hotfix that changes an addon file explains itself instead of showing wrong or empty numbers. Builds on: compatibility center (B-312), import preview, own export version checks, connector doctor (B-356). Data: file structure only; no file content is stored in the report, and an adapter is never loosened to guess. | M1 / M6 | §10, §13.5 | B-312, B-356 |
| B-396 | [P2, S] Build change markers: show the client build, Interface and season values the addon reports (B-326) as dated markers on price history, forecasts, yield comparisons and farm rates, and note when a comparison spans a build change. Value: Forever patches move prices and drop rates, so a trend across a patch is read with that in mind. Builds on: ruleset and flavor probe (B-326), market forecasts, activity yield (B-387), scorecard (B-330). Data: reported values with ages only; no patch notes are shipped and a missing build stays unknown. | M2 / M4 | §12.1, §12.4 | B-326 |
| B-397 | [P1, M] Committed gold view: one list of the claims on the same gold (gold goals, restock targets, mail routing, planned crafts and profession level-up affordability, relist deposits, character reserves), per character and for the account, with the overlap between them as a range and the age of each claim's inputs. Value: stops the same coins being counted for three plans. Builds on: gold goal feasibility (B-333), alt gold distribution (B-365), reserves (ADR 0022), profession affordability (B-350), restock targets, relist worklist (B-367). Data: stored plans and observed gold; unknown balances are excluded and counted. | M3 / M5 | §11.4, §11.8, §12.4 | B-333, B-365 |
| B-398 | [P1, S] Claimed versus free stock: for an item, how much the player holds across alts and how much is claimed by keep rules, restock targets, planned crafts, wanted items and goals, so Market deals and sell advice show the free amount. Value: avoids selling an item another plan needs. Builds on: keep rules, restock targets, wanted items (B-364), production plans, "Needed for" (B-369), sell advice. Data: observed holdings with their ages; a claim without a quantity is shown as a name and never counted. | M3 | §11.4, §11.9 | B-364, B-369 |
| B-399 | [P2, L] Workspace on more than one computer: decide how a player keeps one workspace on a desktop and a laptop (a folder the player syncs themselves, a documented export and merge routine, or an opt-in sync service). Value: many players play on two machines. Builds on: merge import (B-347, B-388), backup (B-020), single-machine alpha distribution (ADR 0090). Data: depends on the decision. Blocked: question for the product owner: is a shared workspace file in a player-synced folder acceptable (concurrent writers corrupt SQLite and Chronicle files), is export and merge the supported answer, or is a sync service in scope given the local-first and no-required-account principles (§3, §17)? | M6+ | §3, §6.3, §17 | Product decision |

### Queue order (Batch 5, unblocked rows by priority)

1. P1: B-391 one evidence vocabulary, B-395 adapter drift report, B-393 capture gap hints, B-392 cross-screen links, B-388 merge remaining sections, B-398 claimed versus free stock, B-397 committed gold view (after B-398), B-390 large workspace performance budget.
2. P2: B-389 export of saved plans and currency history, B-394 MCP coverage parity, B-396 build change markers.
3. Blocked, not queued: B-399 (decision on multi-computer workspaces).

## Non-goals (§3, §22)

Live combat decisions, automated actions or purchases, automatic account login, remote game client control, unapproved cross-account or guild bank transactions, a public multi-tenant service without review, copying premium guide text, forecasts promised without history, a required AI provider, a required cloud account, any monetization decision before the policy review in §17.

## Product defaults (§22) that constrain the backlog

- Local-first, single-workspace default; multiple game accounts and devices supported; self-hosted supported; hosted deferred.
- Free addon and free core product; no required AI or cloud; no ads or donation prompts in-game.
- SQLite kernel plus separate catalog and analytical SQLite; no mandatory external database.
- Own addon first; other addon adapters optional (Alts Forever first).
- User-selectable goals, not gold-only.
- Windows first, then Linux; macOS later.
- Real user data and repository visibility changes need explicit review. Demo data is synthetic and labeled.

## Open risks and validation gates (§23) tied to backlog items

| Gate | Items |
| --- | --- |
| Forever APIs, secret values, blank realm, identity | B-007, B-108 |
| Provider rights and retention | B-008, B-009, B-110 |
| Price and sales estimation accuracy | B-011, B-111 |
| Native Chronicle packaging | B-022, B-305 |
| Immutable data erasure | B-020 |
| CurseForge account, project and game version ID | B-023 |
| AI hallucination and prompt injection | B-115, B-116 |
