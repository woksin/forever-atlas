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
| B-010 | Analytical SQLite (`market.db`), retention and downsampling | M2 | §6.2 | B-009 |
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
