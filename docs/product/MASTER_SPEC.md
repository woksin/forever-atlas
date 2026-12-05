# FOREVER ATLAS
## Master product specification, architecture, UX system and implementation directive

**Revision:** 1.0 · 4 December 2026  
**Working repository:** `woksin/forever-atlas`  
**Working product/addon names:** Forever Atlas / `ForeverAtlas`  
**Audience:** Autonomous coding agent, maintainer, contributor, designer and reviewer  
**Status:** Implementation brief, not an existing application or published addon.  
**Scope:** World of Warcraft: Forever first; designed for all supported regions, rulesets, factions, classes and accounts.

This file is deliberately self-contained. Give it to your coding agent as its master prompt. The accompanying `design-preview.html` is an offline, clickable visual reference; `design-tokens.json` supplies initial design tokens; `START_HERE.md` is a short launch prompt. All example characters, market numbers, encounter dates and screenshots in the design are synthetic, illustrative or historical examples, not current production data. A real implementation must discover the user's data and fresh game facts.

---

# PART I — MISSION AND DELIVERY DIRECTIVE

## 1. Your assignment as the implementation agent

You are the principal product engineer, architect, designer and delivery agent for Forever Atlas. **Build and ship the product, not merely a plan.** Start from the current supported Cratis application template. Use the actual installed Cratis AI instructions, documentation, source and release notes; do not guess framework APIs. Own the full vertical slice from event model through tested domain logic, projections, generated proxies, frontend, deployment, addon and documentation.

The desired outcome is a reusable, local-first companion for WoW Forever players. Market analysis is the initial wedge, but the architecture must support a complete player and account intelligence platform: progression, inventory, gearing, professions, leveling, quests, reputation, attunement, raiding, timers, cooldowns, travel, collection goals, farming, economics and optional AI. The application should continually turn fragmented data into prioritized, explainable and practical actions for the actual player. It must not require knowledge of the commissioning user's account, region, server, character names or classes. Do not seed production with their characters. Do not hard-code Hunter, Horde, EU, PvP, December raid release, or any particular price.

### 1.1 Non-negotiable execution rules

- Inspect the machine, current workspace, GitHub authentication and Cratis CLI before changing anything. Use a new directory; never overwrite a preexisting project. Prefer CLI-supported scaffolding. Check actual package compatibility and lock dependencies.
- Create or reuse the repository `woksin/forever-atlas` after verifying owner and availability. The working name is provisional; check for conflicts with existing addon projects, domains and trademark policy. If occupied by unrelated work, do not overwrite or force-push; report a blocker and continue locally in a new safe directory.
- Install the correct Cratis **application** AI profiles for C# and TypeScript/React, documentation, and Screenplay where the current manifest supports it. Do not use Cratis framework-maintainer profiles for this application. Read installed guidance before implementing any slice.
- Prefer official Cratis patterns and generated Arc proxies. Keep feature logic in vertical slices; frontend MVVM where required by installed profiles. Chronicle records domain facts and drives projections, reactors and jobs. Cratis Components owns command/query-driven UI composites. Use the MUI renderer adapter and product theme described below; do not invent a parallel generic application framework.
- Follow current supported API contracts. Make uncertainty explicit. Verify official game and addon APIs against the actual Forever client and provider responses. Do not use private endpoints, anti-cheat bypasses, combat-secret extraction, memory reads, packet interception, account password collection, or automatic gameplay/purchases. Do not automate CurseForge account login or approval bypass.
- The app must be useful with no AI key, no Blizzard OAuth, no installed third-party addons, and no externally hosted Forever Atlas service. Integrations are optional capability providers; an offline demo and cached mode must work independently of the network.
- Treat imported Lua, external data, AI text and guides as untrusted. Never execute imported Lua or AI-generated addon code. Implement a bounded parser and validated data-only export. Verify all secrets stay out of repository, event payloads, logs, addon files and AI prompts.
- Do not claim live integration, release, upload, tests or publication that did not occur. Record evidence, commands run, test results and outstanding blockers. If credentials or human approvals are unavailable, still deliver working local code, tests and release artifacts with exact manual steps. Do not create placeholder projects that merely look implemented.
- Work in small reviewable commits. Finish the first working slice before attempting all future modules. Maintain `docs/STATUS.md`, `docs/decisions/`, a product backlog, a traceable requirement-to-test matrix, and the current integration capability matrix. Do not publish broken or untested releases; do not destroy existing data.

### 1.2 Success definition

A player downloads the free addon from CurseForge (after approval) and the local companion from the project's release page, or uses a self-hosted server with a local connector. First launch identifies a WoW Forever installation or allows choosing it; selects/imports an account folder without exposing its name; detects installed supported addons; imports previously observed characters and data; explains any missing data; lets the player log in to characters to fill the gaps. The player sees a beautiful dashboard that can switch between account, region/ruleset/faction and character context. It ranks actionable activities and explains economic or progression tradeoffs. It works before AI setup. It gracefully degrades when market sources fail, a game patch changes APIs, a character has not logged in, or only part of the account has been observed.

Minimum public alpha: real import of own addon + one supported third-party account source; market discovery, historical observations and screen; inventory/gear/profession overview; craft-vendor-disenchant comparison; personal session tracker; cooldown and lockout agenda; source health and freshness; first recommendation slice; deterministic demo; working local SQLite-backed deployment; signed/checksummed release artifacts where infrastructure supports it; tested addon zip and human-reviewable CurseForge submission. Everything else in the roadmap remains visible as real implementation milestones, not falsely advertised as shipped.

## 2. Product vision

**One account. One living picture of the game. One ranked set of choices.**

Forever Atlas is a personal command center that learns from player-observed facts, documented game mechanics, permitted market data and player goals. It combines the best aspects of an altoholic inventory manager, market terminal, profession optimizer, raid planner, farming journal and walkthrough guide. It is not a bot, combat assistant, gold-selling service, price manipulation service or game client replacement.

The core question is not "what is the most expensive item?" but "what is the best use of my next 30/60/120 minutes given my characters, my goals, my resources, my expected return, what I have already done, and what's coming next?" The engine should handle competing goals without deciding that all players want to maximize gold. Support casual collectors, solo players, PvPers, group players, raid progression players, profession specialists, and multi-alt power users.

### 2.1 Product principles

1. **Personalized without being tied to one account.** The same binary works for any supported player, language, account, faction and market. Unknown is a first-class state.
2. **Local by default.** Player data stays on the machine unless the player opts into a self-hosted destination, official OAuth or AI provider. No required account on our service. Offline-first read experience; never pretend cached values are live.
3. **Evidence over guesses.** Every meaningful recommendation exposes timestamp, market, game build, source, model version, confidence, assumptions and actual alternatives. A guide claim is not an observed fact. An auction disappearing is not a confirmed sale.
4. **Progression over endless gold maximization.** Support tradeoffs among liquid income, saved spending, gear, XP, unlocks, account milestones, fun, risk and time. Never silently convert subjective progression value into guaranteed gold.
5. **Composable and extensible.** Versioned modules, provider adapters, stable identities, explicit capability declarations. New activities, rulesets, game phases, game builds and class mechanics should be data-driven.
6. **Respect Blizzard and creator policies.** Free, source-visible addon, no automation, no paywall, no ads or donation prompts in-game. Reuse permitted data and interoperability APIs; no bundling third-party addon code or paid guides without rights.
7. **Joyful, dense, fast design.** Premium dark game-adjacent aesthetic with clear typography, high-quality graphs, responsive layout and keyboard navigation; useful on a second monitor and on mobile.

### 2.2 What the application should eventually know

The current player context: available characters, level, class/spec/role, gear, stat profile, talents, pets, skills, professions, specializations, known recipes, cooldowns, reputations, completed/active quests, unlocks, gold and currencies, bag/bank/mail/auction contents, known mounts, played time, rested XP and lockouts. Distinguish character vs account-shared vs guild-owned assets and stale snapshots. The player's chosen priorities, available time and gold, preferred activities, tolerated risk, goals and completed tasks. Relevant market and content facts: price distributions, traded volume estimates, listing depth, raw material flows, recipes, vendor alternatives, loot tables, encounter mechanics, patch history, upcoming content, daily/weekly resets, time zones, drop rates and travel costs. And its own predictions and actual outcomes, so it can improve and be audited.

## 3. Deliverables and scope boundaries

| Deliverable | Description |
|---|---|
| Local companion | Cross-platform .NET process; detects game installations, parses and syncs addon exports, controls local services or connects to self-hosted endpoint; optional tray UI |
| Web application | React + TypeScript, Arc generated proxies, Cratis Components + MUI adapter, responsive/PWA where useful; full features available without a native window |
| Server | ASP.NET Core and Cratis Arc modular monolith with Chronicle event sourcing; deterministic optimization, integrations, read models, AI gateway and application MCP |
| Storage | Chronicle's supported SQLite storage plus dedicated app-owned SQLite databases for catalog and analytical observations; optional hosted storage later |
| Addon | `ForeverAtlas` Lua addon, compatible with the current tested Forever interface, documented import/export, standalone useful UI, optional addon adapters and free CurseForge distribution |
| Release site | GitHub Releases + documentation website / simple project page; download matrix, hashes, setup guide, privacy, source and known issues; link to official CurseForge listing only after publication |
| Developer system | Monorepo, Cratis AI profiles, Screenplay models where appropriate, test fixtures, CI, dependency lockfiles, supply-chain audit, release workflows, troubleshooting and clear status |
| Optional AI | Provider-independent AI advisor and scoped MCP tools; evidence-grounded, opt-in data sharing and no required cloud model |

Non-goals for first release: live combat rotation/timing decisions, automated actions, automatic account login, remote game client control, unapproved cross-account/guild bank transactions, full multi-game support, hosting a public multi-tenant SaaS without security review, copying premium guide text, or promising reliable forecasts without history. Do not build a giant generic workflow platform. Build actual Forever use cases.

---

# PART II — BOOTSTRAP THE REPOSITORY AND CRATIS

## 4. Bootstrap on the work computer

### 4.1 Inventory and safe preflight

Check `git`, `gh`, .NET SDK, Node (supported by the template), package manager, Docker/Podman and whether ports are free. Read any parent-directory `AGENTS.md` that legitimately applies. Identify OS, CPU architecture, game installation, current directory, available disk, and whether GitHub CLI is authenticated as an authorized `woksin` account. Never print tokens or edit unrelated global config. If dependencies are missing, use supported installers with consent for system-wide changes, and document the missing dependency instead of failing silently. Target .NET 10 and React 19 only if current Cratis dependencies support those; template and lockfiles are authoritative.

The commands below are a verified documented starting point, not a promise the installed CLI has identical flags. Inspect `--help` and `cratis new list` first. [R01–R05]

```bash
# Run commands individually; adapt shell quoting for PowerShell.
dotnet --info
node --version
git --version
gh auth status
gh repo view woksin/forever-atlas --json nameWithOwner,url,visibility
cratis --help
# If absent, on a machine with the required .NET SDK:
dotnet tool install -g Cratis.Cli
cratis new list --format json
cratis new cratis --language csharp --parameters
cratis ai profiles list
cratis ai install --help
```

If `gh repo view` fails, distinguish a real 404 from lack of authorization or network failure. If a repository already exists for this exact project, clone/read its existing instructions and reconcile; do not scaffold into it blindly. If absent and authorized, scaffold locally first. Recommended `cratis new` database option is `sqlite` (the current docs list it among options; confirm this specific template supports it). Choose npm/pnpm according to the supported template. Use a clean directory. Inspect dry run; allow template script actions only after reviewing what they execute.

```bash
cratis new cratis --language csharp --database sqlite -n ForeverAtlas -o ForeverAtlas --Framework net10.0 --packageManager pnpm --dry-run
# Only after the dry run and template inspection succeed:
cratis new cratis --language csharp --database sqlite -n ForeverAtlas -o ForeverAtlas --Framework net10.0 --packageManager pnpm
cd ForeverAtlas
```

If a suitable Aspire scaffold is present, prefer it for development, provided it supports SQLite or the conversion below. Otherwise use the standard app template and add an AppHost or documented compose configuration later. If the CLI's current template lacks SQLite, use the standard template then replace *all* MongoDB-specific persistence paths with documented Chronicle SQLite and application-owned SQLite. Do not leave a hidden MongoDB requirement. Alternative documented scaffold: `dotnet new install Cratis.Templates`, `dotnet new cratis -h`, `dotnet new cratis -n ForeverAtlas --packageManager pnpm --Framework net10.0`. The .NET template might default to MongoDB; verify and adapt. Use the framework's documented read-model querying mechanism for SQLite; do not query Chronicle's private tables.

### 4.2 Install the Cratis AI guidance correctly

Current profile documentation identifies `cratis/application/csharp` for Arc + Chronicle with React and `cratis/documentation` as the documentation companion. The actual CLI corpus manifest is the authority. Earlier docs use umbrella profiles; do not assume names remain valid. [R03–R06]

1. Inspect `.cratis/ai.json` produced by the template and run `cratis ai status`. If the template already installed guidance, do not duplicate it. Prefer `cratis ai update` for the template configuration after checking selections.
2. Select application C# + documentation; select C# and TypeScript, and React if the manifest explicitly offers a React language selector. Include harnesses actually used (Codex, Claude Code, Copilot, Cursor, OpenCode, Pi as available). Select Screenplay-specific guidance if the manifest lists an appropriate profile that can be composed with the app profile; do not invent a profile ID. Confirm Components/Arc/Chronicle skills are present from the composed selection and add only missing supported profiles if necessary. Lua and SQL product-specific rules can live in our own guidance if no Cratis language profile exists for them.
3. Example command, documented core selections as of this brief:

```bash
cratis ai install --harnesses claude,codex,copilot,cursor,opencode,pi --profiles cratis/application/csharp,cratis/documentation --languages csharp,typescript
cratis ai status
# For a scaffolded repository with the desired selections already configured:
cratis ai update
```

The installer is managed. Read `.cratis/ai/`, `.cratis/ai.manifest.json`, root `AGENTS.md` and harness-native entry files. Keep the template's own managed instructions and symlinks intact. Commit `.cratis/ai.json`, managed corpus, manifest and intended adapters according to current docs; confirm symlinks work on Windows and Linux (configure checkout appropriately, do not manually copy stale rules into every harness). Put project-owned instructions outside managed paths, e.g. `docs/engineering/` and an unowned linked section/file. Do not overwrite a file the installer refuses to own. For Screenplay MCP, use the supported profile installer and its actual managed MCP settings if offered; otherwise document the separate supported installation. Maintain a `docs/engineering/cratis-baseline.md` listing actual CLI/package versions, selected profiles, skills, scaffold command and relevant documentation links. Read the relevant task skill before implementing commands, queries, projections, reducers, jobs, React MVVM, component styling and specifications.

### 4.3 Repository and initial commit

Choose MIT for original application/addon code as the default proposal; dependency and data licenses are separate. Check license compatibility before copying/reusing any code. Public source is important for a CurseForge addon. Start private if the agent cannot verify secret/data scans or the owner hasn't authorized public exposure; the user explicitly wants a reusable publicly downloadable addon, so prepare a public release of original addon source, but perform a clean review before making the whole repository public. A maintainer may choose AGPL or another suitable license deliberately; document the choice in an ADR. Use a private repository until clean review if uncertain. Do not add real account exports, savedvariables, API keys or full third-party datasets to git. Only synthetic fixtures or permission-cleared small test samples.

```bash
# If the scaffold did not initialize git:
git init -b main
# Check git status; create .gitignore, LICENSE, README, security docs.
# Stage only reviewed project files. Run secret scan before first push.
git add <reviewed-files>
git commit -m "Bootstrap Forever Atlas on Cratis"
# After owner/visibility review, if absent and authenticated:
gh repo create woksin/forever-atlas --private --source=. --remote=origin --push
# Change visibility only after a separate explicit release/secret/license review.
```

`<reviewed-files>` is a placeholder, not literal shell syntax; list actual files. If the owner already authorized public creation and the repository passes review, `--public` may be used instead. Confirm remote URL before pushing. Do not change an unrelated repo's visibility, enable billing, or modify organization secrets. GitHub authentication failures are blockers only for remote actions; continue local commits and deliver exact push instructions. Set protected main with required CI once repository access permits; never disable existing protections. Use branch/PR workflows and issue/milestone tracking for phases.

### 4.4 Engineering definition of done for bootstrap

- Standard template runs unchanged first; record exact baseline. Then switch to validated SQLite if necessary. Demonstrate appending a test fact, projecting it, querying through Arc generated proxies and observing React updates, then restart and show persistence.
- `dotnet restore/build/test`, package install with locked dependencies, proxy generation and frontend build succeed; commands stored in README or scripts. Add CI for same clean-checkout process on Linux and Windows. Versions pinned through actual template mechanisms; no floating `latest` for releases.
- Start local server + Chronicle with one documented command and stop without deleting data. Health, readiness, source status and logs visible. Separate test database path.
- Add deterministic demo dataset with clearly synthetic identifiers, fixed seed, fake source provider and simulated clock; no external network required.
- Complete a first Screenplay/event-model or human-readable behavioral scenario for character discovery and a market observation. Validate model with actual tooling; do not invent unsupported `.play` syntax. Select hand-written vertical slices when model generation is not mature for the needed behavior.

## 5. Proposed repository topology

Adapt to the official scaffold and installed rules, rather than moving its files needlessly. The following is a responsibility map, not a demand for a fixed number of projects.

```text
ForeverAtlas/
  .cratis/                     managed AI guidance and manifest
  .github/workflows/           CI, packaging, release approval
  AGENTS.md                    root instructions / links
  README.md  LICENSE  SECURITY.md  CONTRIBUTING.md
  src/
    AppHost/                   dev orchestration (if supported)
    Server/                    Arc host + Chronicle client
      Accounts/ Characters/ Inventory/ Gear/ Professions/
      Markets/ Catalog/ Crafting/ Farming/ Trading/
      Content/ Quests/ Reputation/ Leveling/ Raids/ Timers/
      Goals/ Planning/ Forecasting/ Recommendations/ Advisor/
      Providers/ Sync/ Settings/ Diagnostics/
    Analytics/                 pure economic/optimization code
    Integrations/              provider-specific adapters
    Companion/                 local connector, updater, sync, service/tray
    Mcp/                       application-facing MCP, scoped tools
    Web/                       scaffolded React app
      features/                co-located feature view and view model
      app/ design/ generated/  shell, tokens, generated proxies
  addon/ForeverAtlas/          source-visible Lua, TOC, assets and locales
  models/                     Screenplay and/or event-model sources
  tests/                      specs, integration, frontend, parser, Lua, E2E
  fixtures/                   synthetic data; sample schema version variants
  deployment/                 compose, Windows/Linux/macOS packaging
  docs/                       product, architecture, runbooks, release
  design/                     design reference, token file, screenshots
  scripts/                    verify, package, smoke-test, setup
```

Use feature vertical slices with their commands/events/read models/projections/specs together and co-located frontend View/VM. Avoid generic repository wrappers around Chronicle or a second REST-client abstraction over generated proxies. Shared abstractions must earn their place (money, identities, evidence, time, source capability, game version, item identity). No business decisions in React renderers or Lua tooltips: the deterministic engine supplies them, while local Lua can do simple safe valuation against cached data. Document how generated files are refreshed and checked in CI; never hand-edit generated proxies.

---

# PART III — ARCHITECTURE AND HOSTING

## 6. Architectural overview

Use a modular monolith plus Chronicle kernel, a connector process and a game addon. Deploy modules together initially. The local app is the same server that can be self-hosted. Keep high-volume market ingestion out of the domain event firehose. Use explicit ports between modules, stable data contracts and typed IDs. Avoid distributed infrastructure until justified.

```mermaid
flowchart TD
    A[Public market and permitted game APIs] --> P[Provider adapters / normalization]
    B[Official patch and content sources] --> P
    C[Optional OAuth account profile] --> P
    D[Existing addon saved data] --> L[Local companion: parser and sync]
    E[ForeverAtlas addon] -->|logout or reload: SavedVariables| L
    L -->|authenticated import batches| I[Arc commands / ingestion]
    P --> I
    I --> K[Chronicle kernel: domain facts]
    I --> W[App-owned SQLite: market and catalog]
    K --> R[Projections / reducers / read models]
    W --> Q[Analytics / valuation / optimization]
    R --> Q
    Q --> K
    R --> U[Arc queries and React + Cratis Components]
    Q --> U
    Q --> M[Scoped application MCP and optional AI]
    M --> U
    Q --> L
    L -->|validated data-only file / next reload| E
```

**Important:** not every upstream import becomes an event. An immutable log can violate data retention policies and grow uncontrollably. Store permitted source metadata, normalized summaries and domain facts; use content-addressed references to bounded analytical snapshots only where retention allows. Keep raw provider data separate and deletable. If data retention forbids durable derived facts, do not retain those facts at all. Chronicle projections are rebuilt from permitted domain facts. If a referenced external snapshot has expired, a recommendation may be explainable only at an allowed summary level; show that clearly.

### 6.1 Technology choices and validated boundaries

- .NET/C#, ASP.NET Core, Cratis Arc for model-bound commands, authorization, query and generated proxies; Cratis Chronicle for event streams, projections, reducers, reactors, jobs, observer lifecycle; Cratis Components with optional MUI presentation adapter; React/TypeScript (Vite template); Screenplay for scenarios and event models where supported; Cratis Specifications or official current specification tooling, actual integration tests; OpenTelemetry and Chronicle Workbench for development/diagnostics; Aspire or Compose for orchestration. Do not assume every feature is supported by each storage engine; run tests.
- Chronicle supports SQLite with a separate kernel, including separate store/read-model database files. Use supported storage config; pin kernel version compatible with the SDK. Verify whether in-process or supported standalone hosting is offered on desired OS; don't assume native single-file packaging simply because SQLite is file-based. SQLite is not a clustered HA database. [R07–R09]
- Dedicated analytical storage: Microsoft.Data.Sqlite or supported equivalent, SQL migrations and indexes owned by app. Keep analytics database writers controlled, batches transactional, WAL/timeout configured; use integer copper and UTC time. Avoid sharing Chronicle internal files. Use Parquet or DuckDB for optional large allowed archives/backtests only after measurement; not required for normal installation.
- C# deterministic optimization and forecasting, separate pure library if justified. Optional OR-Tools for constrained scheduling after simple methods. Do not require a Python service for MVP. Prefer tested basic statistical algorithms to heavyweight ML and opaque AI.
- Optional embedded AI through `Microsoft.Extensions.AI` or a current supported abstraction and current MCP .NET SDK; provider-agnostic interfaces. AI provider setup and credentials independent from coding agent's Cratis AI profile installation.

### 6.2 Chronicle and analytical data transaction boundary

Do not pretend SQLite and Chronicle share a distributed transaction. For batch ingestion: write normalized permitted observations + batch journal (status `Prepared`) in one analytics transaction; commit; append `MarketObservationBatchAvailable` with deterministic ID/reference and counts if allowed; mark `Published` in journal. Retry on crash; make append and downstream processing idempotent using supported Chronicle concurrency/idempotency mechanisms (verify exact contract). Reconcile orphaned prepared/published batches with a safe job. Reverse order if a particular domain fact demands event-first, using a clearly specified outbox and replayable subscriber. Never expose partially written snapshots to queries. Keep content hashes and schema versions; track failures separately. Do not use a SQL transaction across both stores. Test crash after every step.

Example storage outline (names are logical, not Chronicle's actual filenames):

| Storage | Contents | Retention |
|---|---|---|
| Chronicle per-workspace namespace/store | Player-owned facts, explicit goals, account mappings, recommendation decisions, personal outcomes | Until user deletion/export policy; avoid PII and restrictive provider data |
| Chronicle app-global domain | Source health summaries, allowed content version observations, job lifecycle, model versions | Configurable, non-sensitive |
| `market.db` | House metadata, observation series, depth buckets, candles, estimated flow, model outputs | Provider-specific; compact older permitted data |
| `catalog.db` | Versioned items, variants, recipes, NPC, quests, abilities, travel links, acquisition facts | License- and build-aware, delete invalidated source material |
| `ingest.db` (or analytics schema) | Import hashes, connector/device cursors, batches, capabilities, reconciliation | Bounded, no raw secrets |
| OS keystore or mounted secret files | API tokens, encryption keys, pairing secret | Never in event log, repo, browser storage or addon |
| Local permitted cache | Raw snapshots and temporary parsed imports | TTL; delete/quarantine promptly, enforce quotas |

At 7,000 item IDs per house and hourly observations, naive storage is ~61 million item-hour rows per year per house. This motivates bulk writes, delta/compression, sparse observation series and downsampling (e.g. permitted hourly for 30 days, daily afterward). Only track selected houses and watchlist deep books by default; discover all houses without ingesting every snapshot. Use provider terms for all retention decisions, not a global arbitrary TTL. Query charts by date and resolution; server-side pagination/filtering. Bound startup backfill and concurrency. Set configurable cache size (initial 1–5 GB target, benchmark), disk-space warning, cleanup jobs, `VACUUM` only as safe maintenance. WAL files need consistent backup.

### 6.3 Hosting modes

**Mode A — personal desktop (default):** Single-user local loopback server, local Chronicle kernel, local SQLite and connector. Browser/PWA dashboard; optional tray or OS service with launch/stop/open dashboard/logs. Support Windows first and Linux/Proton or Bazzite second; macOS when distribution/client behavior tested. Initial documented deployment can use Docker Compose or Aspire for developers; provide a true end-user launcher once supported kernel binaries or an acceptable bundled runtime are validated. Never require end-users to install a dev SDK or npm for a release. Do not advertise a standalone no-Docker installer until tested clean machines prove it. Bind loopback only, generate local session credential, restrict origins and validate host/CSRF even on loopback (malicious web pages can target localhost). No privileged background process by default.

**Mode B — self-hosted:** Compose with app and compatible slim Chronicle kernel, separate persistent volumes, app reverse proxy/HTTPS and login. Connector stays on gaming PC and sends batches over an authenticated API. No exposure of Chronicle admin/Workbench/metrics to WAN. Server URL configured explicitly; pair with a short-lived one-time code or authenticated device registration. TLS verification, least-privilege tokens, revoke devices, token rotation. LAN-only deployment guidance plus secure remote access. Server cannot read client files; connector requests only user-selected addon data. Desktop web UI same as local. Mobile is planning/read experience, not filesystem integration. SQLite only one server writer/process owner per instance; no sharing DB over network FS, no multi-replica deployment. Later use a supported server database after load tests if scale requires.

**Mode C — potential hosted community service:** Separate optional future product; per-tenant auth/data isolation, deletion and retention, quotas, abuse protections, permitted public market cache, privacy controls, backups, tenancy tests and security review. No required Forever Atlas cloud account; no monetization decision before verifying Blizzard policies, provider rights and trademarks. A free downloadable self-hosted/local release is primary.

Document a supported SQLite compose config; current hosting docs show environment keys below. Replace `latest-development-slim` example with a pinned compatible tested tag for release, configure real paths/auth/TLS using current docs. Keep internal port mappings private. [R08]

```yaml
# Illustrative local-dev Chronicle service; complete with actual generated app service.
services:
  chronicle:
    image: cratis/chronicle:latest-development-slim # dev example only; pin on release
    environment:
      Cratis__Chronicle__Storage__Type: Sqlite
      Cratis__Chronicle__Storage__ConnectionDetails: Data Source=/data/chronicle.db
    volumes:
      - chronicle-data:/data
    ports:
      - 127.0.0.1:35000:35000
volumes:
  chronicle-data:
```

The local companion can detect existing server services and attach rather than starting duplicates. Health readiness requires storage and Chronicle connection; UI may show degraded provider health without being unready. Use OS-specific data paths (Windows LocalAppData, Linux XDG, macOS Application Support), user-configurable, never inside the installed app binary or WoW directories except the intended addon files. Test path spaces, Unicode, read-only drives, multiple installations and Portable mode. Support backup/export including Chronicle data per official procedure, analytics, settings without secrets, schema manifests and checksums; consistent snapshots via supported backup API or stopped services. Restore to an empty directory; verify rebuilds and versions. `docker compose down -v` is destructive and must never be used for normal stop/update.

## 7. Cross-account and cross-device identity

This is a core product constraint, not a later enhancement. A workspace is a user-owned logical collection of one or more game accounts, not a particular Battle.net login. A physical installation may contain multiple account folders and multiple character records. Never infer ownership across accounts based on names or paths. A workspace may track multiple game markets; context selector chooses a particular market (and optional character) for decisions.

Use typed internal identifiers (`WorkspaceId`, `GameAccountId`, `DeviceId`, `GameInstallationId`, `CharacterId`, `MarketId`, `ItemKey`, `ImportBatchId`). `GameAccountId` is our generated local ID, not a Battle.net email or raw folder name. Store the real folder alias only in connector-local settings; assign pseudonymous source account token. Optional official OAuth links a provider identity with explicit user consent; do not collect passwords or expose account token to addon. Discover player identity by supported GUID/API and explicit mapping, not old realm string. Forever has documented/community-reported blank realm APIs and first/surname identity; layer/GUID obfuscation means realm/layer data cannot be used. A stable player character GUID may be usable if supported and non-secret; validate it on the actual client. If not, use region, ruleset, character name/surname, account-local mapping and explicit user confirmation. Never parse obfuscated creature GUIDs to reconstruct hidden identifiers. [R13–R16]

### 7.1 Identity and merging rules

| Concept | Identity / merge rule |
|---|---|
| Workspace | Random immutable ID; local or self-hosted auth boundary |
| Game account | Generated ID within workspace; explicit account linking across installations |
| Character | Generated immutable ID; observed stable provider ID when available; account + game context + known aliases as supporting evidence |
| Game build | Exact client build + game flavor; versioned catalog, mechanics and provenance |
| Market | Region + provider-discovered ruleset/house/faction mapping, including neutral/blackwater where supported; no realm assumption |
| Item | Game catalog item ID + relevant variant/modifier/suffix/enchant context; commodities normalized per actual game rules; do not collapse unlike gear |
| Device/export | Random source device ID, addon install/export generation, monotonically increasing session/record sequence when available |

Onboarding asks the user to confirm ambiguous account/market mapping. If source data is incomplete, create provisional records and show "needs mapping" rather than invent an association. A character rename or transfer updates aliases through an explicit fact/merge command, not by creating duplicates or deleting history. A name collision across accounts stays separate. Provide a reversible merge review; merging records does not imply trading eligibility. Do not merge neutral market data into Horde/Alliance merely because prices differ. Character factions/rulesets and game restrictions define whether an asset can actually be transferred. No cross-account bank assumption; inventory location and ownership are distinct. Mark bound items, currency scope, unique restrictions, mail restrictions, account-bank eligibility and transfer rules.

### 7.2 Multi-device synchronization

Use per-device import cursor; data imports are observations, not authoritative edits to all character fields. Each section (equipment, bag, bank, mail, quests, profession, cooldown) carries observation time, source and completeness. Merge latest reliable **complete section** or individual observations according to domain rules; absence in incomplete snapshot is not removal. Offline device A syncing older data must not overwrite newer device B observations. Explicit negative observation (e.g. bank fully observed with zero units) differs from unknown bank. Avoid future device clock skew by comparing source observed, received and sequence; expose conflicts and allow resolution. Never add quantities from two providers describing same physical slots. Prefer own recent authoritative export for live state, existing addon import for bootstrap, OAuth for enrichment, manual state only with visible label. Maintain provenance for each projection. If a sync is interrupted, retry idempotently. Tests: blank realm, rename, two accounts same name, two PCs, unobserved bank, old export, duplicate sources, disconnected character, restored backup.

## 8. Core event model and read model conventions

Follow installed Cratis rules for command/model binding, event type declaration, event source identity, validators, projection/reducer registration and specifications. The examples below are semantic names, not copy-paste framework APIs. Facts are past tense, commands express intent, read models are query-specific. Split streams by bounded identity, e.g. character, workspace, goal, session or recommendation. Do not put all game telemetry in one aggregate. Use deterministic import IDs and idempotent consumers. Store actor/source/correlation/causation via framework mechanisms, schema versions and timestamps. Use explicit decisions for derived facts, not event spam from transient UI. Record model versions and rule set revisions. Design upcasting/versioned event strategy with actual Chronicle capabilities. Every behavior has Given/When/Then specifications and replay tests.

| Slice | Commands / triggers | Events (illustrative) | Read model / behavior |
|---|---|---|---|
| Workspace | CreateWorkspace, LinkGameAccount, PairDevice | WorkspaceCreated, GameAccountLinked, DevicePaired | WorkspaceSummary / scope |
| Discovery | ImportCharacterObservation, ResolveCharacterMapping | CharacterObserved, CharacterIdentityLinked | CharacterDirectory, conflicts |
| Inventory | ImportInventorySection, ConfirmManualAdjustment | InventorySectionObserved, InventoryItemObserved (batch when justified) | AccountHoldings, transferable quantities |
| Gear/talents | ObserveEquipment, SetTargetBuild | EquipmentObserved, TargetBuildSelected | EquipmentProfile, UpgradeCandidates |
| Professions | ObserveProfession, SetProfessionGoal | ProfessionObserved, RecipeLearned (only when observed), CooldownObserved | RecipeOwners, CooldownAgenda |
| Personal trading | ImportAuctionMail, ReconcileSale | PersonalAuctionSaleObserved, AuctionPostingObserved, SaleReconciled | ProfitLedger, sale-through |
| Markets | ImportMarketBatch, source job | MarketBatchAvailable, ProviderHealthChanged (only meaningful allowed facts) | LatestPrices, source status; analytical DB for series |
| Catalog | ApplyCatalogVersion, CorrectAcquisitionFact | CatalogVersionActivated, KnowledgeCorrectionAccepted | VersionedItemView, recipe graph |
| Farming | Start/Import/FinishSession | FarmingSessionImported, FarmOutcomeReconciled | FarmPerformance, session journal |
| Quest/raids | ObserveQuestState, ObserveLockout | QuestStateObserved, LockoutObserved | QuestJournal, RaidReadiness, reset agenda |
| Content | Ingest announcement, Approve content fact | ContentAnnouncementObserved, ContentFactVerified, ContentReleaseRescheduled | ContentCalendar, impact graph |
| Goal/plan | SetGoal, GeneratePlan, DismissAction | GoalSet, PlanGenerated, ActionCompleted, ActionDismissed | TodayAgenda, Goals |
| Forecast | GenerateForecast, EvaluateForecast | ForecastPublished, ForecastEvaluated | ForecastHistory, calibration |
| AI | RequestAdvice, SaveApprovedInsight | AdviceRequested (metadata only), InsightAccepted | Advisor sessions; deletable text outside immutable log |
| Preferences | SetPreferences, RevokeProvider | PreferenceChanged, ProviderAccessRevoked | Config view and provider capabilities |

A projection is a materialized view, not a second command model. Queries are authorized at workspace/character scope. Reactors trigger recomputation on meaningful changes, coalesced/debounced with work queues. Jobs perform initial imports, backfill, revalue, cleanup, forecast evaluation and reconciliation. No feedback loops between derived facts and their own reactors. Workbench for developers, source health view for users. Distinguish eventually consistent read models: after command completes show pending until projection catches up, avoid fake optimistic results for financial data.

### 8.1 Scenario: account discovery and idempotency

Given workspace W, paired device D and an addon export for two characters, one with blank realm, complete equipment, observed bags and unknown bank; when the connector imports batch B; then both character records appear with source and observation time, bank is unknown, no fake realm, and account total reflects observed bags only. When B is received a second time, no duplicate items/sales or character events occur beyond operational retry metadata. When D2 imports older gear and newer bank for the same mapped character, gear remains newer and bank becomes known. If identity is ambiguous, the new observation remains unlinked until confirmed.

### 8.2 Scenario: economic and progression recommendations

Given character A knows a recipe, character B can disenchant, market M fresh and goal "unlock skill X with lowest net spend"; when a plan is generated; then the engine considers purchasable input quantities, shared transferable materials, skill probability, vendor/AH/DE outputs, cooldown constraints, cost/time and available funds. If a price becomes stale, plan is marked stale and eligible for recalculation; do not silently revise the recorded historical plan. When user completes the craft, actual cost/recovery observed is attached to the plan. When source data expires, explain that a historical evidence detail is no longer available rather than fabricating it.

### 8.3 Scenario: reset and content changes

Given a weekly timer with regional reset and a character lockout observation, when a release is rescheduled or DST changes, then UTC instants and regional rule are authoritative; display local timezone conversion and countdown; do not simply add 7*24h to a wall-clock rule if DST changes. Recompute affected advice and preserve old forecast metadata. An unknown lockout never appears "ready". A user-marked task completion is distinct from observed in-game completion.

---

# PART IV — DATA AND INTEGRATIONS

## 9. Integration strategy and current source research

Provider interfaces are capability-based: `IMarketDiscovery`, `IMarketSnapshots`, `IPriceHistory`, `IRecipeCatalog`, `IGameCatalog`, `IContentFeed`, `IAccountObservation`, `ILootEvidence`, `IAddonImport`, `IRaidEvidence` (illustrative). Each capability has documented authorization, terms, rate limit, update interval, retention, fields, limitations, sample fixtures, health and circuit breaker. No provider is a requirement for using the app. A provider may be disabled or manual only. Treat third-party output as untrusted; validate shape, numeric ranges, currency units, source market identity and time. Use ETag/Last-Modified where available, conditional requests, jitter/backoff, retries and per-source concurrency/rate limits. Never poll faster than source updates. Use official endpoint discovery; unknown field additions must not break ingestion. Handle 401/403/404/429/5xx and removed features gracefully. Do not scrape a site without explicit permission or use reverse-engineered private endpoints.

### 9.1 Market/game/content sources

| Provider | Use | Priority / gate |
|---|---|---|
| Blizzard developer API | Official game catalog, profession/recipe, account/profile if consented, auctions if documented/available | P0 capability probe. Register application if permitted, server-side OAuth/client credentials; validate live endpoints and terms. Community Forever namespace/endpoint claims not official contract. No required key for demo. |
| AuctionHouse.tk.gg | Market discovery, hourly snapshots, item history, books, recipes, inferred sales, cross-market comparisons | P0 excellent candidate. Public documented GET API; use at most hourly per market, prefer update notification if supported, fetch individual histories selectively; rights review before shipping/retaining. [R17] |
| Auctionator | In-game scanned prices; offline local import | P0 optional; capture market context/time, never label a stale scan as live. |
| Journalator | Observed personal auction/vendor transactions, expenses | P1 adapter, useful for true realized profit. [R18] |
| AHledger | Market/loot/catalog candidate and validation comparison | P1 only after explicit license/retention review; terms may change. No indiscriminate archival or re-publication. |
| WoWFAH, GoblinBroker, ForeverDB, Forever economy sites | Human-facing reference, recipe/farm comparison | P1/P2 link out; ingest only if documented API and permission, not assumed. |
| Wago.tools / official UI sources | Versioned permitted game data, client builds, API research | P1. Confirm licensing/export limits; prefer allowed facts. Do not redistribute client assets without permission. |
| Blizzard news / official forums / verified patch notes | Releases, hotfixes, mechanic changes | P0/P1; store links, timestamps, extracted structured facts under rights, human confirmation where uncertain. Do not copy entire articles. |
| Questie / public quest data / game APIs | Quest graph, route/prerequisites, completion | P1/P2; verify Forever-specific data and license. No paid RestedXP/Zygor guides or proprietary route copying. |
| Warcraft Logs and permitted logs | Opt-in raid evidence/encounter progression | P2; verify actual Forever support, OAuth, terms and API limits. No dependence on unavailable combat logs. |
| Guides/community farming reports | Candidate routes and encounter facts | P1 manually curated links and measurement metadata, not copyrighted bulk text/video transcripts. Distinguish pre/post hotfix. |
| User reports | Corrections and personal farm data | P0 local evidence; optional anonymous community sharing future, not default. |

### 9.2 A documented candidate API (implement first)

AuctionHouse.tk.gg's docs describe market keys, per-item copper values, UTC timestamps, compact row schemas and estimated flows. The provider's `grp` field, not the middle number in its market key alone, identifies the actual ruleset grouping. Discover `/api/markets`, map provider metadata, never hard-code `eu-2-113` or specific house IDs. Use `/api/m/{key}` for one house screener, `/api/m/{key}/item/{id}?hours=N` for on-demand price history, `/api/recipes` infrequently, optional `/api/x/{id}` cross-market context. Parse row columns by declared `f`/`of` fields. Preserve `null` for missing flow, preserve distinct `sure` and estimated sales, preserve inference method version and freshness. Don't poll all 7k item histories hourly. Fetch deep history only for watchlists, selected recipes/farms, requested charts and bounded jobs. Don't infer actual arbitrage availability just because a cross-faction price differs. [R17]

For Blizzard, use official developer portal and supported client credentials/OAuth flow. Community research reports `static-forever-{region}`, `dynamic-forever-{region}`, `profile-forever-{region}`, rulesets instead of realms, and realmless profile paths; this is useful for a capability test but not a guarantee. Confirm scopes, endpoint discovery, rate limits and contractual permissions. Use explicit authorization for any account summary; public profile enrichment is not a replacement for inventory, cooldowns, quest completion or low-level characters. Check actual app registration and game-region availability. Keep OAuth secret on server/secure local storage, use PKCE when applicable and official flows. [R16, R19]

### 9.3 Provider registry and provenance

Design `SourceDescriptor`, `SourceCapability`, `SourcePolicy`, `SourceObservation`, `SourceHealth`, `EvidenceRef`. Required fields: source ID, URL or permitted origin, provider observation ID, retrieval and observation UTC instants, game build/catalog version, market/character scope, source schema/inference version, completeness, fact type (official/observed/inferred/estimated/community/AI/manual), confidence class, retention deadline, licensing/attribution label. Use immutable observations only when permitted; retain separate confidence and freshness. Keep a list of sources consulted and their conflicts. Prefer the closest actual player evidence for personal state and authoritative supported game data for mechanics; display disagreements rather than average incompatible prices, item variants or time windows. Make capabilities discoverable in Settings. Source health includes last success, failure class, next scheduled refresh, last data timestamp, missing coverage, terms/version review date and remediation. AI must use the same evidence objects as UI.

### 9.4 Rights, retention and source changes

Before enabling an adapter, check terms of use, licensing, redistribution and cache/retention permissions and privacy. Keep a reviewed source policy matrix in repo and application. If terms are unknown, disable automatic long-term ingestion, show link-out and manual import alternatives. Retention enforcement deletes raw/derived restricted data (including caches, backups per allowed policy) and prevents future storage in immutable event streams. Do not claim a provider's "free public API" implies unrestricted redistribution. Do not commit licensed datasets, paid guides, proprietary images or Blizzard client data unless redistribution is allowed. Render original abstract icons and permitted item thumbnails/links where allowed; provide text fallback. Keep attribution visible. Avoid scraping Discord private content or credentialed websites. If a provider changes terms or stops, disable capability, migrate allowed references, don't bypass quotas. Data licensed only for personal use cannot become hosted community data by default.

## 10. Integrate existing account/inventory addons — critical

Several current Forever addons already collect the data we need. **Do not force people to uninstall their favorite addon, duplicate all their setup, or require one specific external addon.** Build a connector import interface with version-specific adapters; optional in-game APIs if documented and stable. Prefer reading explicitly chosen saved data outside the game to requiring tight Lua dependencies. Do not reverse-engineer or execute undocumented data without safety and compatibility review. Verify actual saved schema by examining pinned upstream source and consented local sample files. The provider matrix below reflects public project descriptions as of 4 December, not tested compatibility. [R10–R12, R18]

| Addon | Candidate coverage | Plan |
|---|---|---|
| Alts Forever (Kadmai, MIT) | Bags, bank, mail, gear, gold, levels, professions, rested XP, Legacy points, cooldowns; ruleset/faction grouping | First bootstrap adapter: active Forever-native project. Inspect latest supported schema/source. Map old blank-realm migrations without duplicate inventory. |
| AltStable (Spotnick, MIT) | Account characters, bags/bank/mail, gear, professions, recipes, lockouts | Second broad account adapter. Fixtures from supported versions. |
| Forever Alts (paradosi, MIT) | Character summary, equipment, profession recipes, reputation, lockouts, talents and Legacy | Optional early adapter; newer smaller project; verify actual source schema and stability. |
| Altoholic + DataStore modules | Account bags/containers, gear, talents, reputations, professions, quests, auctions and other modules depending on enabled versions | Support modular imports separately; verify Forever edition and license. Handle old/blank realm duplicates; never assume all modules exist. |
| Syndicator / Baganator | Inventory, bank, mail, auctions, gold/currencies; existing cross-character item tracking | Support documented public APIs where available, otherwise opt-in read-only data import by schema. No duplicate summation with broad trackers. |
| ProfessionsForever (GPLv3) | Professions, recipes, crafting transfers, cooldowns, disenchant support | Optional interoperability. Do not copy/link GPL code into MIT app without license review; separate data integration and user-installed addon. |
| Auctionator, Journalator | Market scans, sale/purchase accounting | Import separately; mark observed vs estimates and event IDs. |
| Crafter's Journal | Recipe/leveling context, possible economics integration | Check exposed APIs, license and data; don't depend on opaque internals. |
| Profit Tracker / equivalent | Farm session history and loot | Verify actual Forever compatibility, schema and availability. Import where feasible; own session capture fallback. |
| Questie, TomTom, GatherMate2, raid/collection tools | Optional quest progress, waypoint, node and readiness enrichment | Respect supported APIs and current restrictions, no required dependency, no protected/secret-value bypass. |

### 10.1 Import workflow

1. Companion finds or accepts path to `<WoW installation>/_forever_/WTF/Account/` and `Interface/AddOns`. Confirm detected flavor using actual installation metadata/user selection; support multiple paths and Proton/Wine path case differences. Never scan unrelated personal directories. List account folders locally, display masked labels, let user choose one or more. Ask permission before reading and optional remote upload. No raw folder names or local paths in server/AI payload.
2. Detect installed addons/versions via TOC and safe filesystem inspection. Present compatibility (supported, beta, unsupported, missing) and available capabilities. Let user enable/disable independently. Do not auto-install another addon without consent. Offer own addon zip/CurseForge link. Use installed addon manager for third-party downloads when appropriate; avoid unauthorized distribution.
3. Copy supported files read-only into bounded temporary snapshot after stable-write check. Never rewrite others' savedvariables. Parse Lua data subset (table literals, numbers, strings, booleans, nil, comments, allowed key/index syntax; explicit length/depth/size limits). Never execute with Lua runtime, regex-and-eval or arbitrary deserialization. Reject function calls, concatenation requiring execution, malformed/unknown schema or too-large payloads safely. Sandbox parsing, prevent path traversal and symlink escapes. Secure deletion of temporary copies best effort; minimize retaining originals. Hash content+source generation to deduplicate. Source-version-specific normalizers translate to versioned canonical DTOs.
4. Preview: character count, last seen, sections, ambiguous matches, unsupported fields, duplicates suppressed, items with unknown variants. Confirm import and workspace association; commit each reliable section. For existing users import immediately from their tracker even if no game login now. If no existing data, provide own addon setup and explain one login per character, open bank/profession UI, possibly mailbox, then logout/reload. Don't claim data is complete after just installing.
5. Establish connector sync automatically on subsequent safe file changes; do not require polling every second. Use file watcher plus debounce, retry, rescan on startup and manual resync. Detect atomic renames and `.bak` duplicates; backup file only explicit recovery. Show source age; game file flush is delayed. Never manufacture inventory updates until observed. Support per-character and per-section refresh instructions.
6. Export canonical JSON (with consent) for portability/import; allow data correction, removal, unlink and account switching. Do not upload chat, other players' personal data, account passwords, private guild conversations or unrelated WTF files. Exclude saved settings not relevant to features.

### 10.2 Canonical contract example (design, not API guarantees)

Use JSON Schema or equivalent versioned schema with fixtures, generated C#/TS models where appropriate; Lua data is converted to canonical JSON by companion. Required IDs opaque. `observedAt` UTC; missing sections are omitted or explicitly unknown. Quantities integer; currency copper signed where transactions require. Never transport raw account folder/path. Explicit source capability and game build.

```json
{
  "schemaVersion": 1,
  "batchId": "demo-device-generation-42",
  "deviceId": "demo-device-01",
  "accountAlias": "local-opaque-account-01",
  "source": {"id":"forever-atlas-addon","version":"0.1.0","exportGeneration":42},
  "game": {"flavor":"Forever","region":"Unknown","ruleset":"Unknown","build":"example-only"},
  "exportedAt":"2026-12-04T12:00:00Z",
  "characters": [{
    "sourceCharacterKey":"opaque-character-01",
    "name":"Demo character",
    "observedAt":"2026-12-04T11:59:30Z",
    "level":35,
    "sections": {
      "bags": {"completeness":"complete","observedAt":"2026-12-04T11:59:30Z","items":[{"itemId":4306,"location":"bag:0:2","quantity":20}]},
      "bank": {"completeness":"unknown"},
      "professions": {"completeness":"partial","skills":[{"professionKey":"tailoring","skill":225,"knownRecipeIds":[]}]},
      "cooldowns": {"completeness":"unknown"}
    }
  }]
}
```

The example item ID is illustrative; real catalog validates it. `unknown` region/ruleset triggers mapping before market recommendations. A zero gold observation requires complete currency section. Distinguish nil from 0. Avoid storing arbitrary item link text containing player data; parse only allowed item properties. Include per-character/section source and timestamps. Import format evolves by migrations and compatibility window; test N and N-1. Own addon may record compact arrays, not huge repeated full snapshots on every event. Bound event journal size; checkpoint per generation. No destructive auto-pruning of unacknowledged records; show overflow warnings and manual exports. Since addon can't get immediate disk ACK, design snapshot plus stable record IDs and bounded retention/reconciliation, not impossible real-time handshake.

---
# PART V — THE PRODUCT IN DETAIL

## 11. Core application surfaces and feature requirements

The following is the product backlog, not an instruction to implement a disconnected mock of every screen in the first commit. Every screen must consume real queries once its feature is delivered. The design preview uses fictitious player data and intentionally has no network/API. Use it as a UX baseline; test the actual React application with the selected component adapter and data. Routes should be addressable/bookmarkable, context preserved in URLs or explicit workspace settings. Search, filters and deep links must work across features. On mobile use a reduced navigation and readable card/table alternatives, not a squeezed trading terminal.

### 11.1 First-run onboarding and Settings (P0)

User journeys: standalone demo without game; fresh installation with our addon; import existing account tracker; optional OAuth link; connect second PC to self-hosted server; switch game account and market. Wizard steps: choose local or remote, consent and privacy, find game installation, select account folder(s), detect addon capabilities, preview imported character list and conflicts, set region/ruleset/faction where unknown, select default goals/time and preferred activities, complete source connection or cached demo, view setup checklist. Do not require AI or keys. Let user skip all optional connections. Show actual last sync timestamps and partial-state caveat. If game is not present, support portable JSON import and demo. Settings: sources, addon setup, sync health, devices, data export/restore, licenses, market scopes, update channels, notifications, language, theme, time zone, AI privacy and provider selection. Keep settings editable later. Uninstall doesn't destroy data by default. Separate delete action with explicit confirmation; implement actual deletion policy described in §17.

### 11.2 Command Center / Today (P0/P1)

Top strip: active workspace and optional character, selected market and game build, local/server status, last market and addon observation, search and command palette, next relevant regional reset. Key metrics: observed liquid gold (not sum of unknown assets), inventory liquidation estimate (separate), pending AH proceeds, ready cooldowns, time-budget utilization, progression readiness with completeness indicator. No metric that implies exact net worth when many inventories are stale. Hero: next action with expected outcome, time, constraints, risk and why. Secondary: scheduled releases, lockouts, profession cooldowns, priorities, source health. Action list ranked per user's selected objective, with alternative suggestions and time budget; filter by solo/group, character, availability, PvP risk, playstyle, time and capital. Expand evidence, bookmark, dismiss, snooze, mark completed, change assumptions, regenerate. No one-click in-game action. Summary should answer "what's worth doing now?" in <5 seconds of reading. If no data, give explicit collection steps and safe default guidance instead of fake numbers.

### 11.3 Characters / Account (P0/P1)

Account overview grid and sortable table: name/surname, class, spec/role, level, location (last observed), rested XP, gold, professions, average item level where meaningful, gear readiness, cooldowns, lockouts, Legacy points, last seen, completeness, faction/ruleset and identity status. Character detail tabs: Overview, Gear, Talents and skills, Professions, Inventory, Quests, Reputation, Timers, Stats/History. Display account and character ownership scope. User may add manual goals for unobserved character; do not invent game state. Allow pinned favorites, hide retired characters, compare alts, plan leveling/profession sequencing and simulate alternative role changes. Character portrait optional from licensed asset/API; default original class glyph and text label. Avoid realm assumptions and unlicensed logos.

### 11.4 Inventory and logistics (P0/P1)

Unified search over item name/ID/variant, type, quality, location, character, account, faction, bind status, known vs stale quantity and desired reserve. Distinct tabs for bags, bank, mail, account storage, guild storage (only opt-in permitted information), equipped, auction escrow, currencies. Show quantities observed and transferable quantity. Prevent double-counting mail/auctions/equipped copies. A selected row opens source/age, item detail, recipe usage, market depth, vendor/DE/hold alternatives, reservation and transfer planner. Users set reserve targets, label materials earmarked for gear/profession goals, assign storage/crafter roles. Logistics plan includes actual eligible recipient, required quantity, travel/mail delay/cost, inventory freshness and alternatives; no auto-mail. Provide shopping list with vendor options and AH quantity-aware cost; export/import only supported addon formats. Handle untradeable/bound/unique items, differing rulesets/factions, bags and mailbox that were never opened, equipment currently equipped, and insufficient gold. Explain why items cannot be transferred.

### 11.5 Market terminal (P0/P1)

Screener columns: item/icon, variant/category, ask, robust reference, 24h/7d price change, volume (inferred vs observed), depth near ask, listings, spread, volatility, supply additions/expirations/cancellations if known, age, confidence, source. Views: all, watchlist, materials, consumables, gear, recipes, high-turnover, possible cheap listings, cooldown inputs, event relevance, liquidity risk. Search/filter and column visibility; server pagination and virtualized table as supported. Item detail: OHLC/line history, actual personal sale markers, robust median, quantity-aware depth chart, volume bars, provider coverage, current recipe usages, vendor floor (not absolute if transactions limited), disenchant output, acquisition sources, related items, content events overlay, forecasts and intervals. Never plot missing price as zero or join unlike markets. Show no data, stale data and provider disagreement explicitly. Market comparison across regions/houses purely informational unless legal transfer feasible. Watchlist alerts with threshold, confidence, snooze/cooldown and dedup; desktop notifications opt-in, no in-game network promises. Distinguish a cheap one-unit listing from enough units to execute a plan.

### 11.6 Trading and portfolio (P1)

Personal accounting ledger for posted, sold, bought, cancelled, expired, vendor, crafting, mail, repairs and internal transfers. Currency movement alone isn't revenue; distinguish actual purchases and net proceeds; avoid double counting mail collection plus sale notification or transfers between owned characters. Allow manual cost-basis adjustments with trace. FIFO or weighted-average cost basis as chosen preference, realized/unrealized mark separate, time-to-sale and sell-through calibrated from actual sales. Item inventory age, tied-up capital, deposits, sunk costs and losses. Trade journal of recommendation, purchase, realized exit, reasons and retrospective. Batch posting suggestions size and max price; user performs actions manually. Simulation only: conservative/base/optimistic liquidation, tax/fees, slippage, time horizon, unsold inventory, downside, budget reserve, market concentration. No automated buying, posting, cancelling, scanning that violates rate limits or artificial market manipulation. Do not encourage monopolizing scarce items or spam.

### 11.7 Professions (P0/P1)

Account-wide profession matrix with skill/current maximum, specialization, known and obtainable recipes, unlock prerequisites, trainer/vendor sources and cooldown group readiness. Character detail shows recipes by skill range, colored skill-up status derived from verified build-specific thresholds, materials owned/transferable, trainer gaps and cost estimate. Choose target skill, goals (cooldown unlock, cheapest, fastest, learn useful recipes, preferred outputs), budget, include inventory and recovery (vendor/auction/DE), known recipe assumptions and trainer access. Optimizer returns route segments with expected craft counts + uncertainty, expected net cost, gross spend, skill-up probabilities, time, acquisition tasks and shopping/transfers. Replan at actual skill gained, not fixed count. If exact probability unknown, explicit interval or conservative assumptions; let user choose. Costs for leveling recipe, trainer, specialization, travel, required character level and minimum artisan skill. Avoid destructive unlearn suggestion without strong warning, opportunity-cost estimate and explicit user decision. Support duplicates and alternative profession assignments across accounts; recommend cooldown-focused or combat-focused based on user's goals, not fixed class pairing. Skill milestones and Legacy perks are game-build facts, not permanently assumed. Later integrate secondary professions (cooking, fishing, first aid, Forever-specific skills if verified) and class-specific activities. Keep trainer and recipe maps versioned.

### 11.8 Crafting Workshop (P0/P1)

Recipe screener with required skill/spec, known owner(s), ingredients and outputs, acquisition depth, time/cooldown group, fees, estimated demand, expected recovery, profit per craft, max feasible batch, profit per active minute and cooldown hour, evidence. Recipe detail: expandable DAG of component recipes and alternatives, buy raw vs craft intermediate vs vendor vs owned vs transfer, input reservations, break-even output, craft vs buy comparison for target gear, return-of-byproducts where confirmed, DE output expectations, alternative sale paths. Compute actual opportunity cost for existing/farmed materials, not zero. Use conditional recovery (sale probability/time, expected unsold fallback) and avoid assuming all items sell. Show net spend separately from liquidation opportunity cost. If craft may be BoP or spec-limited, verify character eligibility and ownership. If a recipe has a rare/single-sale market, limit batch and avoid extrapolating. Skill-up value included only in progression optimizer, not double counted in crafting margin. Export shopping list and plan steps to addon. Include explicit fallback when source lacks sell probability.

### 11.9 Disenchanting and material transformation (P0/P1)

Decision table for arbitrary item: direct use/upgrade, vendor, estimated AH proceeds, DE outcome distribution, keep for future plan, convert/craft. Show binding, DE eligibility and actual enchanting requirement for current game build, distribution evidence, expected value and percentile/risk. For example, Nightscape Headband vs Thick Armor Kit should account for actual input quantities, thread/vendor cost, skill-up chances, craft time, vendor recovery, market fees and DE on a different eligible character. Do not hard-code values from the conversation (they may be stale or incorrect). Same for Heavy -> Thick Leather: compare net alternative sale proceeds, conversion recipe, outputs and skill gain. For levelling batches, expected DE quantities are distributions, not exact results. Include item variant, quality, item level, skill/ruleset, patch version. Unknown drop table means no confident recommendation. Track own DE observations where API permits, without collecting other players' loot. Rare outcomes don't dominate rankings without sample confidence. Support transmute/shuffle arbitrage with cooldown/resource constraints and fees. Detect cycles and never model an infinite free-production loop.

### 11.10 Farming Lab (P0/P1)

Catalog of activities: solo dungeons, group dungeons/raids, open-world mobs, gathering routes, fishing, cooking ingredient farming, pickpocketing, vendor runs, quest rewards, profession cooldowns, services and player-created routes. Route definition version includes game build, start/end, zones/waypoints (licensed or user-created), required level/gear/spec/professions, encounter prerequisites, estimated time including travel/prep, lockout/reset cap, route risks and availability. Community estimates stored with source, date, character/class and measurement conditions. Player can start/stop own session in addon or web manual entry; record elapsed/active time, loot quantities, raw gold, vendor sales, costs (repairs, consumables, ammo, travel, deposits), deaths if permitted, reset count, actual sales linkage; no secret combat log assumptions. If kill/loot attribution unavailable, allow inventory deltas + manual markers and mark confidence. Separate owned prior loot and inventory transfers. End session values loot at same-time expected net recovery and later actual realized sales. Maintain personal best, median, low-percentile, per-class/build and risk; never treat one lucky BoE as reliable farm baseline. Reprice typical loot basket against current market without pretending it was realized. Compare route opportunity costs, competition and group loot shares; allow notes and manual difficulty/time estimates. A dungeon that gives useful gear may rank above higher gold/hour; show avoided purchase separately and conditional. Display exact provenance; label unverified community farm as candidate test. Avoid depending on fixed Classic dungeon paths, inaccessible content or pre-patch exploits; invalidate stale benchmarks when mechanics change. Add route import/export with permitted data only; no automatic movement or layer selection.

### 11.11 Progression hub and gear (P1/P2)

Goal-oriented gearing, not a blind fixed BiS list. Character profile records observed equipped and owned alternatives, stats/talents/spec, target role, desired encounter, progression stage, current resistance/hit caps and mechanics only if verified. Item comparison includes effective stat changes, set bonuses, unique-equipped, weapon type/skill, talents, enchants, requirements and conditional effects. Compute score via transparent rules/weights or supported simulation integrations; no universal gear weight or fabricated DPS sim. Allow custom weights, import permissible profiles, label model and game build. Gear plan per slot: current -> candidate alternatives, actual source/drop or recipe/quest/reputation, acquisition probability and time, monetary cost, upgrade significance, prerequisite graph, ownership and alternate character eligibility. Cost-effective upgrades vs target best-in-slot, raid-ready checklist, enchants, consumables, resistances where encounter verified, missing talents/training, special requirements. Use time/cost/risk and access rather than assuming an item drops today. Support separate PvE/PvP/tank/heal/caster builds and loadouts; never auto-equip, swap talents or make combat decisions. For hunter pets and class-specific goals, add plugin capabilities only when current rules and API evidence verified.

### 11.12 Leveling, training and quest guide (P2)

A future full guide, powered by a versioned quest/activity graph, not static pasted text. Know quest prerequisites, faction/class/level eligibility, zone/dungeon quests, chains, alternatives, travel connections, rewards, gold/XP/reputation, current completed/active quests and rested XP if observed. Support player preference: shortest time, full dungeon quests once, story/zone completion, important prerequisites/attunements, casual exploration, avoid PvP danger, solo/group. Build a constrained route of meaningful next steps rather than giant generic checklist. Per step: why, prerequisites, location/source/waypoint if permitted, expected duration, reward, alternatives, completion signal and confidence. Support skip/defer, mark complete manually vs observed, recover after detour. Version content by game build and unlock phase. Training assistant for spells, skills, profession trainer and mount/riding when eligible, with cost and benefit. Class-specific rotations/build advice is out of combat static documentation only; no secret combat-value-driven advice. Do not copy proprietary RestedXP/Zygor routes; use permitted factual data, original algorithms and user-created notes. Optional link to the user's existing leveling addon. Navigation waypoints only through supported game or TomTom APIs; no path automation. Add leveling investment analysis: time now vs future cooldown/farm benefit with adjustable horizon.

### 11.13 Raids, dungeons, reputation, attunements (P1/P2)

Content journal with confirmed release and unlock state per ruleset/region, source, entry requirements and reset schedule. Raid/dungeon detail: bosses, permitted loot sources, relevant quests, lockout status, progression goals, current attunement requirements, role-specific prep checklist, groups available via manual entry (no unauthorized player data), consumable/equipment requirements with confidence. Raid shopping list based on verified mechanics and user plans; do not assume resistance potion just from elemental boss name. Track bosses completed if game API permits, personal weekly currency, quests and achievements. Expected gear acquisition based on drop evidence and lockout limits; distinguish guild loot rules and unknown chance. Show reputation goals with current standing, repeatable activity sources and estimate; mark uncertain. Support raid roster later only if group members consent and provider terms allow. Provide scheduling export (ICS) for user-selected raid events and resets, with timezone correctness and no automatic external calendar posting by default. No attempt to recreate DBM or BigWigs combat features.

### 11.14 Agenda, timers, cooldowns, reminders (P0/P1)

Unified account calendar and agenda: profession cooldowns (shared groups and eligibility), raid and dungeon lockouts, repeatable quest resets, world events/seasonal content, auction expiration estimates, user goals, rested XP/training milestones, farm session reminders. Timer statuses: ready, active, soon, unknown, stale, manual, unavailable. Absolute UTC instant + source + regional recurring rule + observation confidence, display local timezone. Do not hard-code 47/71/95h or traditional Classic schedule; use current API/verified mechanics and actual observations. Group shared cooldowns to avoid suggesting multiple incompatible crafts. If time since export passes known readyAt, show inferred ready with last observation, not claim in-game confirmation. Differentiate observed cooldown from manually set timer. Notifications via local app/OS optional, grouped, quiet hours and user controls; browser notifications require permission and active service. Timer data export to addon loaded on reload; in-game can display supported local countdowns, not arbitrary external live data. Add reset-aware daily/weekly planning and time budgets; no automated clicking or input to game.

### 11.15 Content intelligence / knowledge base (P1/P2)

Versioned timeline of confirmed hotfixes, content announcements, release schedules, changes to recipes, drops, skills, restrictions and game APIs. Ingestion: fetch permitted feed/link, classify changes, review structured assertions, associate affected item/recipe/activity IDs, effective vs publication vs observed dates and affected regions/builds. Release dates uncertain/tentative vs confirmed, reschedules and cancellations. Content impact graph drives affected crafting plans, farm validity, gear availability and demand scenarios. Every item/recipe/quest/farm page includes provenance and version. Search globally by item, quest, spell, NPC, content, character, farm and notes. Knowledge corrections with evidence, human approval, audit; cache facts rather than entire guide text. Optional AI-assisted extraction only proposes facts, never silently activates unsupported changes. Future community contributions with license agreement, moderation, quality score and source trace; no required social service.

### 11.16 Collections and long-term account goals (P3)

Pets, mounts, cosmetics, achievements, rare collectibles, exploration and completion; versioned availability and sources. Account-wide goals, progress checklists and reminders; avoid assumptions about collection account scope. Plan by opportunity (nearby objectives, reset deadline, shared dungeon run, travel cost). Build a goal tree including economic milestones (mount, raid consumes, profession unlock), progression milestones, leveling new alts, and user-defined challenges. Offer calendar/timer integration and export. Add content to goal engine via typed activity effects rather than adding hard-coded special-case scoring. Future localization, accessibility and additional supported game flavors only after Forever works reliably.

## 12. Economics and analytics — detailed algorithms

### 12.1 Money, observation and liquidity semantics

Store integer copper (`long`/checked arithmetic); 100c = 1s, 10,000c = 1g. Do not store currency as binary float. Probabilistic expectations may use decimal internally, round at presentation, label estimated. Quantity is integer and unit/stack basis explicit. AH cut, deposits, vendor prices and currency rules data-driven per ruleset/house/transaction type, verified not universal 5%. Deposit refundable only where actual mechanics allow; expected lost deposit includes relists/expiration. Gross price is not net proceeds. A market ask is not a realized sale. Use quantity-aware cost from order book and stale/insufficient depth flags; market medians and inferred sales never mix with observed personal transactions as equivalent evidence.

Suggested pricing policy for a given market and quantity q:

- Acquisition cost: sum of cheapest eligible units by price level until q; if depth insufficient, report partial quantity and unknown marginal price. Compare vendor availability, vendor limited supply and time/access cost.
- Reference valuation: robust median or trimmed volume-weighted statistic of comparable observations over a configurable horizon; retain freshness and quality. Do not use outlier single listing as fair value. A median ask is not guaranteed sale price. Provide method and alternatives.
- Expected sale proceeds: probability of sale within horizon times expected price * quantity net fees, plus expected unsold fallback value, minus listing costs (nonrefunded deposits, expected relists, etc.). Estimate sale likelihood from own observed sales where sufficient, or conservative provider flow/stock ratios with explicit uncertainty. This is an estimate, not exact chance. If unavailable, use scenarios and show no validated probability.
- Separate realized cash, unrealized inventory value, expected recovery and avoided spend. Profit reports do not count moving inventory between characters as income. Track opportunity cost of owned materials using best feasible net alternative (sell/vendor/use) without pretending self-farmed mats are free.

Conceptual formulas (adjust to actual rules):

```
AcquisitionCost(q) = sum(taken_i * ask_i) + acquisition_fees
ExpectedRecovery = pSale * NetAuctionRevenue + (1 - pSale) * FallbackValue - ExpectedLostDeposits
NetCraftMargin = ExpectedRecovery(outputs/byproducts) - OpportunityCost(inputs) - Fees - OtherCosts
DEExpectedValue = sum(probability_k * quantity_k * NetRecoverableValue_k) - processing_cost
ExpectedActiveGoldPerHour = (rawGold + vendor + expectedRecovery - expenses) / elapsedHours
RealizedGoldPerHour = (realized_net_cash_from_session - costs) / elapsedHours
BreakEvenOutputPrice = (material_cost + costs - byproduct_recovery) / (output_quantity * (1 - fee_rate))
```

For partial quantities and correlated drops, calculate full outcome distributions, not sum unrelated maximums. If one slot has rare jackpot, show both median and EV and cap exposure; don't discard variance. A batch may have lower expected revenue than N times unit revenue due to depth, liquidity and sale horizon. Derive expected net margin for candidate batch sizes and choose under risk and budget constraints. Unknown probabilities do not default to 100%.

**Example, entirely synthetic:** 5 material units at 8s plus 2 threads at 5s costs 50s. Vendor returns 29s (net loss 21s); estimated DE recovery 35s net (loss 15s); likely AH recovery 36s after fees but slow with potential extra listing cost. A cheaper recipe at 45s with 10s vendor returns loses 35s. Compare per expected skill point, not input count. This demonstrates why a profession optimizer must account for output and skill-up probability rather than assume the cheapest input is best. All real values are fetched/observed and current build thresholds validated.

### 12.2 Profession leveling as stochastic optimization

State: skill s, known recipes, unlocks, chosen specialization, character level, Legacy and verified modifiers, remaining inventory/reservations, funds, time. Action: learn or craft eligible recipe, buy or transfer missing ingredients, convert, disenchant/sell outputs, visit trainer. For each recipe r at s estimate skill-up probability p(s,r,build,modifiers); if verified deterministic orange then use 1, if grey use 0, other thresholds from actual rules/measurements, unknown as interval. Expected attempts to gain one point while probability stationary ~1/p; reevaluate probability at each new skill level. Solve shortest expected path (dynamic programming on skill and unlocks; include bounded inventory/constraints with beam search or integer optimization later). Objective net loss + configurable time cost + risk/variance, constraints gross budget and availability; return multiple Pareto plans (cheapest, fastest, balanced). Explicitly list required recipes/trainers and prereqs and expected crafts vs safe buffer; do not prescribe exactly N yellow crafts. Batch size sensitive to probability, input depth and diminishing recovery. Replan after actual observed skill-ups and prices. If time cost in gold is optional, show both dimensions. Avoid destructive profession change; compute opportunity cost of lost patterns and levels and payback horizon. Account-wide profession assignments use current slots, class mechanics, character access and future need; user locks preferred professions. Compare adding alts vs existing characters; do not demand a particular level or hard-code historical requirements. Test routes for conversion cheaper/more expensive, vendor vs DE, shared ingredients, unknown skill, insufficient budget, zero probability, bind restrictions.

### 12.3 Crafting graph and multi-character production

Represent recipes as directed hyperedges from quantities of item variants/currencies to outputs, byproducts, skill and eligibility. Support multiple producers per item, cooldowns (group constraints), bound outputs, limited vendors, transfer costs and player-held reservations. Recursively compare buy vs craft vs vendor vs transfer vs own; detect strongly connected components/cycles and require bounded search to avoid double-counting or loop profit. For simple DAG choose cheapest feasible route bottom-up. For shared stock and simultaneous orders, use constrained min-cost flow/MIP or greedy heuristic with clear optimality caveat. Distinguish gross new cash outlay from economic cost. Allocate cooldown group capacity over chosen horizon, maximize expected value per cooldown hour and active minute; actual craft cannot be scheduled when unavailable. Calculate profession investment payback:

```
PaybackDays = RemainingSetupCost / ConservativeExpectedDailyNetIncome
```

Return unknown if margin <= 0 or evidence insufficient. Include leveling time, lost recipes, pattern/trainer costs, depreciation and sensitivity. A cooldown's profit may fall as more characters unlock it; don't extrapolate a fresh-server margin permanently. For personal need, compare direct purchase vs crafting using owned inventory's alternatives; don't double count consumption value and resale.

### 12.4 Farm ranking and learning

Store route version, comparable session cohort (class/spec/level/gear bracket, profession, build, area, solo/group, conditions), observed item-count distribution and cost distribution. Separate initial guide-reported benchmark from personal sample. For each candidate compute median/mean and lower quantile of net economic recovery, actual realized gold where known, uncertainty, travel/preparation/loot processing and auction time. Normalize route time including resets and waiting; apply actual dungeon entry constraints from verified build and observed lockouts. Rank accessible activities only; if missing prereqs, show unlock path rather than fake 0. Use outlier-resistant estimates, sample count and recency; small samples marked experimental. Reprice historical loot basket using a current valid market reference, while preserving the original valuation timestamp. Personal realized sales reconciled back to sessions where possible using inventory accounting; if attribution ambiguous show aggregate, don't fabricate source. For benchmarking, suggest 2–3 independent sessions of 20–60 minutes with no rare item dependency, then learn with more data. Add manual adjustments for competition, deaths, party splits and travel. Provide opportunity ranks by playstyle and risk.

### 12.5 Economic forecasting and scenario research

Goal is calibrated decision support, not promise of accurate price targets. Start with explainable baselines: last observation/rolling median, robust log return, exponentially weighted average, weekly hour-of-week seasonality after enough history, trend/volatility, listing depth and flow signals, event-driven scenario adjustments. Compare to naive forecast. Do not train sophisticated ML on a few weeks of regime-changing history. For each market/item/horizon (6h, 24h, 7d, 30d), retain model version, data window, cutoff timestamp, features, prediction quantiles/range, missing fields, confidence and scenario assumptions. Backtest chronological walk-forward with no lookahead, only facts known at original timestamp. Evaluate price error (MAE, relative/log where defined), quantile coverage/calibration, ranking precision, realized strategy net return, turnover and drawdown; compare baseline and record failed models. Do not cherry-pick successful forecasts. Cold-start for new content/items using analogs only as clearly labeled scenario. Model holidays/reset seasonality by regional time and actual observations, not assumed weekday rules. Invalidate or lower confidence after patches, provider schema changes, bot/farm balance shifts or suspicious data. Never train on real user data without consent to use beyond their local instance.

Inflation: compute a fixed/transparent basket of liquid comparable goods with robust price relatives, explicit weights and missing-data policy; separate by market, update basket with documented base period. An auction turnover increase is not currency creation. Gold sources (quest rewards, raw gold drops, vendor sales) and sinks (training, riding, fees, repairs) matter, but whole-server money supply is usually not observable. Do not infer money supply from listings. Compare relative item return to index, show supply and demand proxies separately. Supply: new listings, depth, available farm yields, number of reachable profession levels as evidence permits. Demand: inferred sales, own sell-through, gear/consumable usage, new recipe dependencies and content schedule. Price changes can be caused by both; avoid causality claims unsupported by data.

Content graph: official release facts -> encounter/access requirements -> gear and recipes -> input quantities -> farm sources -> demand scenarios. E.g. new raid may increase consumables and enchants while reducing old pre-raid gear demand; may already be priced in and stockpile selloff may reverse it. Use scenarios for high/base/low demand and supply response, not automatic price increase. Forecast quantity available to sell within horizon at reasonable price, not just price. Model cooldown supply expansion and gear depreciation. Observe post-release reactions and compare predictions. Account for opportunity cost of capital and alternatives (unlocking cooldown vs speculating). Permit user-set watch alerts, not automatic investment. Example synthetic case: stockpiling 100g of herb at a predicted 30% rise only yields 23.5g before other costs with 5% cut and full sale; partial sales, unsold fallback and price pressure can materially reduce or reverse profit. Show downside and break-even. No real-money financial advice or trading functionality.

### 12.6 Recommendation and planning engine

Inputs: scoped workspace + character set, available time T, liquid budget B and reserve, goals/weights, allowed activities, constraints (group, raid schedule, game unlocks, risks, skill/gear), state snapshot, market/catalog version, source freshness, user preferences. Generate candidates from feature modules implementing typed `ActivityCandidate` with prerequisite expressions, required character/context, costs/rewards distributions, time/travel/setup, progression effects, cooldown/lockout, expiry and evidence. Filter impossible activities (unknown eligibility is "verify first", not silently valid); rank accessible and unlock alternatives separately. Compute Pareto tradeoffs among gold, XP, gear, progression, future income, risk, enjoyment/manual preferences, time. Offer user-selectable objective preset: liquid gold, raid readiness, balanced, leveling, professions, long-term investment, collection/custom. Deterministic weighted scoring on normalized units or constrained optimization; weights transparent/editable, no fabricated monetary conversion for subjective objectives. Never double count value across components (crafting output and sell, personal gear and auction, raw material and crafted item). Use discrete time and dependencies for schedule (e.g. craft cooldown before dungeon, transfer after mail arrival, budget constraints, reset deadline). Return a plan with ordered actionable steps, fallback actions and expected outcomes as ranges. Explain why this was chosen over next best two alternatives; if stale, blocked or changed, allow replan rather than overwrite old evidence. Respect manually pinned tasks and user exclusions. Model calendar and real time zone. Optional repeatable agenda; no scheduling actual gameplay. User can mark complete, dismiss, snooze and give feedback; compare with observed outcomes. Learn preference parameters locally, not automatically change user's goals.

```csharp
// Semantic contract sketch, use actual Cratis event declarations and typed concepts.
public record RecommendationGenerated(
    Guid RecommendationId, Guid WorkspaceId, Guid? CharacterId,
    string Objective, string ActivityKey, long? ExpectedNetCopper,
    int EstimatedMinutes, string ConfidenceClass,
    string ModelVersion, string EvidenceReference,
    DateTimeOffset EvaluatedAt, DateTimeOffset? ValidUntil);
```

Do not place freeform AI output/PII or forbidden retained price fields into this event. Evidence references resolved only if still permitted. Expected ranges and source limitations live in permitted read model; when no expected return is defensible, use null and explain. Keep feedback and results linked for calibration. Examples of legitimate recommendations: "Collect a ready cooldown before logging off"; "Your old headbands have more expected vendor recovery than auction listing after fees; verify DE on alt"; "Dungeon X advances attunement and could replace a planned purchase"; "Market data stale, refresh or choose reliable vendor/quest farm"; "Buy 20 reagents now only if reserve maintained"; "Log into alt B and open bank; missing data blocks transfer plan." The engine is not a combat advisor or automatic market executor.

---

# PART VI — ADDON AND LOCAL CONNECTOR

## 13. Addon design and compatibility

Our own addon should be useful even without the external app. Its first responsibility is stable observations and a compact player-facing command center. It should integrate gracefully with established addons rather than reimplement all their panels. WoW Forever uses the modern UI API and combat restrictions; verify each API and exact TOC interface against the current client. Public project pages currently show 1.60.1 / interface 16001, but release must derive/validate the tested version, not hard-code forever. [R13–R15]

### 13.1 Source tree and modules

```
addon/ForeverAtlas/
  ForeverAtlas.toc           tested Interface, title, notes, version, SavedVariables
  Core.lua                   initialization, version, capability guards
  Schema.lua                 export schema version/migrations
  Identity.lua               supported player identity / no layer inference
  Observers/                 character, containers, equipment, skills, quests, lockouts
  Integrations/              optional adapters via documented APIs
  Sessions.lua               manual start/end, allowed loot/cost capture
  Export.lua                 bounded saved data, stable sequence IDs
  Recommendations.lua        load validated pre-generated data if present
  UI/                        minimap/slash entry, overview, tooltips, agenda, settings
  Locales/                   enUS first; localization ready
  Generated/Recommendations.lua  harmless shipped empty fallback, data-only format
  README.md LICENSE CHANGELOG.md
```

Avoid bundling unnecessary libraries. If using libraries such as Ace3 or LibDataBroker, verify current Forever compatibility/license, pin and include attribution. OptionalDependencies only if supported; do not require third-party addon. Check API capabilities at login, `ADDON_LOADED` and relevant world events. Use available C_ namespace APIs, secure hooks if permitted, no assumptions from original Classic. Treat secret values as unavailable for computation/export; guard `issecretvalue` and API existence, do not compare, inspect, decode or reconstruct them. No unsupported combat log extraction, no automated targeting, casting, purchases, movement, mail, group invites or layer hopping. Avoid high-frequency polling or chat spam. Never collect other players' identifiers/chat. For protected state, defer permitted noncombat UI refresh; provide manual session markers. Real client verification with synthetic fixture tests and debug opt-in. Do not infer player IDs from hidden creature/server IDs.

### 13.2 Own observation capabilities

On character login capture name/surname/allowed identity, class/race, level, game build, region/ruleset if available via supported API, gold/currencies and basic stats. On supported bag/equipment changes coalesce snapshot, record location and item quantity; bank only when actually opened or supported authoritative data, mail only observed, auctions only when valid supported data. On profession window open capture skills, known recipe IDs and supported cooldown readyAt; quests and reputation with official available APIs; lockouts after supported refresh. Add permitted loot/chat-money and vendor events only if documented; prefer inventory delta and user session actions if restricted. Detect talent/legacy/loadout state as supported; pet/collectibles later. Capture actual timestamps and completeness flags. Do not assume unobserved bank is empty. Do not require players to enable other addons to collect essentials. Add ability to turn each collection category off. Save only own relevant character data, no credentials. Local export schema stable; migrate prior versions, backup before migration, explicit export/reset controls. Set memory/CPU/storage budgets and measure real in-game overhead; no endless OnUpdate loops. Cap session history and show export state.

### 13.3 Addon UI specification

Compact, Warcraft-adjacent original visual treatment: dark slate/bronze frame, high-contrast text, small status accent, draggable/scale-aware frame, no custom game artwork unless rights cleared. Slash command `/fatlas` opens overview, `/fatlas status`, `/fatlas session`, `/fatlas export` (show reload/export instructions; no network). Ensure name/command conflict check. Optional minimap or launcher with configurable hide. Tabs: Today, Characters, Inventory search, Professions, Timers, Farm session, Guide/Shopping, Settings. Today shows top actions and source age, missing prerequisites, reasons, selected character. Timers uses supported current local state and cached account timers; show last sync, ready vs inferred/unknown. Tooltips (supported modern tooltip APIs): vendor, cached market net, DE expected, own total by alt with locations, known crafter(s), transfer/reservation, upgrade hint with confidence. Toggle each tooltip module to coexist with Auctionator/Syndicator/Alts Forever. Never duplicate tooltips when another addon handles same field; user can choose. Farm session UI shows start/pause/end, elapsed, observed raw gold and loot summary, provisional valuation, costs/manual notes. Shopping/guide tab displays ordered list, quantities, character, prerequisites, optional permitted waypoint and manual completion. No auto-interaction. If no companion: basic observations, inventory overview, timers and manual notes work; missing market advice labeled unavailable. No ads/paywalls/donation solicitation.

### 13.4 Safe synchronization — deliberately not live network

Addons cannot make arbitrary HTTP requests or open files. SavedVariables are written by the client at logout/reload and similar supported lifecycle; external app cannot read in-memory variables live or rely on on-disk flush every event. A newly installed addon/file list may require full client restart; updates to already-listed generated data generally become available on reload, verify actual client behavior. Do not imply a live socket bridge. [R14, R20]

1. Addon stores observations and bounded journal in its declared SavedVariables; user logs out or chooses normal `/reload` manually when convenient. Companion watches the configured files and imports stable snapshots; deduplicates per generation/record.
2. Server recalculates plan/market valuation and exports a strictly typed, capped, data-only dataset (version, selected scope/market, issuedAt, expiresAt, item IDs, copper numbers, reason codes, sanitized plain text). Connector validates schema, character/account mapping and content limits, renders deterministic Lua **literal data only** with proper escaping. Write atomically to already-declared `Generated/Recommendations.lua` under our addon directory; never rewrite SavedVariables while game is running, never write other addon's files. No remote code, dynamic loadstring, executable user text, arbitrary commands or secrets. Verify signed app/release update packages separately from data generation. The packaged addon has a harmless empty file fallback and can load safely without companion.
3. On next normal UI load, addon validates version, expiration, scope and build; if invalid/stale show reason and fall back to local functions. Do not auto-trigger reload, keypress or mouse event. Keep old recommendations visible with timestamp only if safe; no misleading live claims. User-visible `Last export / last import / last advice` distinguishes directions. Test both fresh install and updates via external addon manager overwriting generated data; connector regenerates allowed file, never changes vendor files. No auto-editing TOC at runtime.
4. Web app continuously refreshes external market data while its server runs; player data refresh waits for observed export. A remote server receives only sanitized canonical batches and returns signed/validated recommendation data over authenticated HTTPS. Secrets and AI content never become executable Lua. User can disconnect/delete pairing and continue local addon. Companion stops sync if identity/consent revoked.

### 13.5 Companion implementation

Cross-platform background service with optional tray UI or shell launcher. Startup discovers game paths or asks; local file access confined to allowed canonical roots. Watches selected files, stable-write/debounce, bounded Lua parser, normalizers, persistent import cursor, queue retries, sync health. Rate-limit fs scans and network sends. Handles rename, partial writes, locks, missing files, invalid UTF-8, quoted keys, version migrations, corrupted data and backups. Connector preview and log redaction. Local pair token or remote device credentials in OS keychain; not browser localStorage. TLS remote, configurable proxy, no arbitrary endpoint following. Signed/checksummed application updates from trusted GitHub release; explicit update consent/channel, no unsigned remote code. Installer manages own addon optional install/update via verified zip, not arbitrary archive extraction; path traversal and symlinks checked. Prefer CurseForge app/manual addon installation for stable releases and dev copy script for local tests. Never silently overwrite a player's addon customization; detect version mismatch, offer separate backup. On uninstall do not delete WoW settings/data without specific consent. Build release CLI for support: `status`, `discover`, `import --dry-run`, `sync`, `open`, `doctor`, `export-diagnostics` (redacted, user chooses), actual command names chosen and documented during implementation.

## 14. Addon publication and application distribution

**Required deliverable:** a real tested addon hosted in the repository and free downloadable through CurseForge once approved. The agent can prepare and publish artifacts only with actual authorized credentials and completed human platform steps. Do not invent a project ID or claim a listing before it exists.

### 14.1 CurseForge release workflow

- Choose unique project name/slug after checking conflicts. Create project under the user's authorized CurseForge account in the official UI if initial project creation requires human input. Add original project icon/branding, clear description, features, install steps, source link, privacy policy, supported tested Forever version and issue tracker. Do not present as official Blizzard product. No use of copyrighted logos without rights.
- Create free source-visible addon with TOC interface/build verified in actual client, license and optional dependencies, version/changelog. Keep project description honest about optional external companion, sync delay and no automation. Core functionality free and no required monetization or paid service. Review Blizzard addon policy and Developer API terms. [R21–R22]
- Package zip containing top-level `ForeverAtlas/` and only addon runtime files plus license/readme/changelog as appropriate. Exclude server code, .git, tests, user savedvariables, secrets, generated personal data, node_modules, dev tools, third-party assets without rights. Reproducible zip with manifest and SHA-256; inspect folder layout and validate fresh install. Separate artifact from desktop app. Semver addon/app independent with compatible schema matrix.
- Configure release workflow on signed/approved tags (e.g. `addon-v0.1.0-beta.1`); GitHub environment `curseforge-release` with required reviewer, read-only default token permissions, explicitly scoped release write permission. Use documented CurseForge upload API or pinned BigWigsMods/packager that actually supports Forever. The API can query game version IDs, upload to an existing project; authenticate with `X-Api-Token` via secret, never echo. Verify current game version from `/api/game/versions` on appropriate site and set exact tested version/Forever flavor. Query project ID from approved project; use GitHub repo secret `CF_API_KEY` or provider-specific expected name and repository variable `CF_PROJECT_ID`; verify naming against pinned workflow docs. Do not hard-code an invented numeric ID. [R23–R24]
- On CI, build/lint Lua, schema tests and zip smoke before release. Upload beta artifact to GitHub Releases first; manual real-client test (login, reload, observe, import, tooltip, errors, disabled companion, coexistence). Gate CurseForge upload on completed test report and project approval. Keep upload logs redacted. If network/token/project setup absent, output zip plus exact manual upload instructions and mark release blocked; never attempt browser login bypass. Publish metadata, project URL and artifact hash only after API response and public listing verification. Rollback bad release via supported platform process; preserve previous compatible zip.

### 14.2 Local app packaging and website

Publish Windows x64 initially, Linux x64 (including Proton/Bazzite) as tested, ARM/macOS later only after verification. Use `dotnet publish` self-contained where appropriate and Vite-built frontend served by ASP.NET Core. If native Chronicle distribution is unsupported, deliver tested Compose-based install and clear prerequisite instead of claiming one-click no-Docker. If a compatible native kernel is available, bundle under its license, supervise its lifecycle, health and logs, and include support matrix. Package installer for Windows (MSIX/WiX/Inno or equivalent reviewed), Linux archive/AppImage/package as justified; sign when infrastructure available, checksum always, test clean machine with no SDK, no npm. Add OS-specific paths, upgrades and backup. Build Docker images with pinned dependencies, nonroot, health checks and volumes; publish via GHCR with correct permissions and tags, provide example compose/env file with no secrets and loopback defaults. Provide a simple static release site or docs site (GitHub Pages if allowed by repo visibility and terms) with screenshots (demo label), app download matrix, CurseForge verified link, onboarding, privacy, source, support, FAQ, source-policy links, release notes and known limitations. Do not assume external hosting/domain/billing access; deploy to available authorized GitHub Pages or provide static build and instructions. CurseForge hosts addon, GitHub Releases hosts companion/server packages; do not bundle executable into addon zip. Keep source links public for addon before publication.

---

# PART VII — USER EXPERIENCE AND REACT DESIGN

## 15. Design direction: Atlas / expedition terminal

Create a polished, original dark product identity inspired by a navigator's atlas and a market terminal, not a copy of the Warcraft UI. Premium but restrained: midnight charcoal surfaces, deep blue-gray border hierarchy, warm amber primary accent, cool teal evidence/positive movement, restrained rose negative movement, muted slate secondary text. High information density, readable text, purposeful whitespace, no overuse of cards, no neon glow or huge hero marketing art. Make useful information visible without scrolling on desktop. Provide light mode with equivalent contrast and accessible status tokens. Use original geometric compass/atlas mark (prototype included), no Blizzard artwork/logo. Make it feel like a cohesive product, not generic admin panel.

### 15.1 Chosen library: Cratis Components + MUI adapter

Current Cratis Components 4 docs describe optional `@cratis/components.mui` (MUI 9 / Emotion 11 peers as documented), along with PrimeReact 10 and 11. Choose MUI because it can serve the product's application shell, theme, responsive layout and standard controls without assuming a commercial theme key. **The adapter replaces only its declared stable presentation slots, not the whole Components catalog.** Use Cratis-owned DataPage/DataTables, CommandDialog/Form, Toolbar and other composite contracts with Arc generated proxies. Use direct MUI for product shell/layout and custom screens/controls where justified; configure its theme explicitly, not by assuming the Cratis provider configures every direct MUI component. Lock versions using installed package manifests and compatibility checks. Do not use unstable adapter scopes/APIs without documented need. [R25–R28]

Documented provider wiring concept (read current adapter README, exact import paths, peer range and theme setup before compiling):

```tsx
import 'reflect-metadata';
import '@cratis/components/tokens';
import '@cratis/components/styles';
import '@cratis/components/theme'; // baseline, override documented token names
import { Arc } from '@cratis/arc.react';
import { CratisComponentsProvider } from '@cratis/components';
import { muiUiLibrary } from '@cratis/components.mui';
import { ThemeProvider } from '@mui/material/styles';
import { atlasMuiTheme } from './design/theme';
import './design/atlas.css';

export const App = () => (
    <Arc>
        <ThemeProvider theme={atlasMuiTheme}>
            <CratisComponentsProvider value={{ locale: 'en-US' }} library={muiUiLibrary} toaster>
                <ApplicationShell />
            </CratisComponentsProvider>
        </ThemeProvider>
    </Arc>
);
```

Product code sketch: inspect adapter's own theme/provider boundary and avoid nested contradictory themes; ensure direct MUI and adapted primitives share effective tokens. Components 4 root exports provider/config; import component APIs from documented subpaths. Use generated Arc command/query classes, not invented proxy method names. Prefer query-bound tables, observable when documented and appropriate, server pagination for large screens. Arc queries carry read-model state and authorization. ViewModel maps generated DTOs into presentation-only state and handles commands; no domain financial calculations in React. Storybook or equivalent fixture harness for each feature with loading, empty, unknown, error, stale, partial, success and keyboard state. Pin and test renderer + peer dependency versions together. Review third-party licenses.

### 15.2 Design tokens (authoritative starting palette)

Use `design-tokens.json` and adjust for contrast and actual documented Cratis token map. These are product-owned names, not claimed framework CSS variables. Map them to MUI theme and Cratis documented CSS tokens; test semantic states in both. Dark: canvas #0B1119, navigation #0E1620, panel #131E2A, elevated #192635, border #29394A, text #E7EEF5, secondary #A4B5C8, muted #8396AB, amber #E4B76D, teal #59C6B1, red #F08E86, blue #82A9F6. Light: canvas #F4F6F9, panel #FFFFFF, border #D3DCE6, text #142538, muted #53677C, primary #805315, positive #176B60, negative #A72D36. Rarity color is secondary and never sole status indicator. Gold/silver/copper values display as text with tabular numerals, optional small coin glyph not required. Typography: system/Inter-like sans (no bundled unlicensed font), body 14px, table 13px, caption 12px minimum, heading 24–32px, numeric 24–32px. Use monospace only for identifiers, code and precise technical fields. Scale 4/8/12/16/20/24/32/48; 8–12px radii; 1px borders, subtle shadow for popovers. Max main content width ~1800px; side nav ~232px collapsed 64px; topbar ~64px; content padding 24–32px desktop and 16px mobile. Use CSS grid layout; main data table with sticky header, detail drawer ~420px, chart panels wide. Respect reduced-motion, high contrast, zoom to 200%, keyboard navigation and WCAG 2.2 AA target. Do not put critical states in color alone.

### 15.3 Navigation and screen map

| Route | Primary Cratis composition | Product-specific surfaces |
|---|---|---|
| `/today` | Observable summary queries, Toolbar, notifications | Action plan, agenda, evidence drawer, market pulse |
| `/characters`, `/characters/:id` | DataPage, DataTableForQuery/ObservableQuery, details panel | Gear slots, role profile, timelines and progress |
| `/inventory` | DataPage, filtered DataTables, details panel | Item holdings matrix and reservation/transfer planner |
| `/market`, `/market/items/:key` | DataPage, query table, Toolbar/filter | Price chart, order book, volume, watchlist, forecasts |
| `/workshop` | DataPage, CommandDialog, CommandForm | Craft graph, cooldowns, optimization and comparison |
| `/professions` | DataPage, commands and stepper | Profession matrix, skill path, known recipes |
| `/farming` | DataPage, session commands, query tables | Route ranking, loot chart, run comparisons |
| `/progression` | DataPage, goals commands | Gear upgrades, quest graph, leveling and raid readiness |
| `/agenda` | query/command form, calendar-related controls | Timelines, countdowns and recurring resets |
| `/content` | DataPage, filters, details | Patch timeline, evidence, content impact graph |
| `/ledger` | query tables, command dialogs | Cash flows, portfolio and actual outcomes |
| `/advisor` | chat/observable query components if compatible | Conversation, source evidence and actions with review |
| `/settings` | CommandForm, stepper, dialogs | Source health, devices, privacy, provider capabilities |

Don't rely on paid MUI X charts/grids. A permissively licensed charting library such as Apache ECharts or another verified React-friendly package may be used after license/performance review; keep chart rendering separate from data/model logic. Use accessible table alternative and tooltips for charts. Canvas/graph components only where useful, e.g. quest dependencies or crafting chain; no decorative graph on every screen. Make command dialogs actual validated commands; user confirmation for destructive data actions, not unnecessary confirmation for reading or navigation. Use skeletons with matching geometry, progress indicators for long imports, bounded status, empty state CTA. Errors must explain remediation.

### 15.4 High-fidelity concept reference

Open the accompanying `design-preview.html` in a browser (no build or connection). It contains 15 navigable visual screens, including onboarding and the in-game addon concept, with demonstration values, not a React implementation or live service. Use it as the intended layout, spacing, color and information hierarchy; implement using the actual React/Cratis/MUI stack. The prototype deliberately uses an invented account and market, so the application must not ship with these values as real data. `design-tokens.json` can seed CSS variables and MUI theme. Match the design intent, not the exact HTML implementation. The production UI must replace placeholders with real generated proxy data and provide working actions, filters, sorting and accessible views.

**Detailed screen composition:**

- Today: sticky shell with context switcher, search, sync chip; header with section title and play-session CTA; four concise metrics (liquid gold, inventory estimate, cooldowns, next reset); two-column plan and agenda; market pulse below; evidence drawer accessible on action row click. Right panel always distinguishes real/estimated/unknown.
- Market: left-side filter toolbar or inline filters, compact metrics above selected item chart, ranked screener; detail chart and volume, price labels, uncertainty band, depth table, source freshness. Cross-market view clearly labeled, no implied transferable arbitrage. Watchlist toggle and threshold command.
- Characters: overview list/cards, selectable character detail, gear slots and progression tabs, observed/missing sections and sync instructions. Character scope switch never changes ownership or source.
- Workshop: comparison of craft/buy/vendor/DE, cooldown group list and dynamic route; large input/output economics, graph detail, shopping list and eligible owner. A plan can be saved via command, not auto-executed.
- Farming: rank activities with confidence/sample size, expected vs realized, requirement icons/text, session journal, detail/chart. Start session in companion or addon manually.
- Progression: prioritized gear improvements, attunement/quest chain and trainer goals, status per character, alternative acquisition routes, checklist and evidence.
- Agenda: date/time group, account-wide cooldowns and locks, ready/unknown/stale, upcoming events and reset local time. Filter by character/category and snooze reminders.
- Content: release timeline plus affected-market hypotheses and knowledge evidence, confirmed vs unverified. Link sources and preserve publication vs effective date.
- Advisor: optional AI panel with user-selectable provider, disclosure of data shared, structured evidence citations to item/session/character views; deterministic plan visible even offline. Suggestions are not executed automatically.
- Settings: onboarding source setup, synced devices and account mapping, provider health cards, privacy/retention toggles and export/recovery. Never show raw token, user path or private account folder label remotely.

### 15.5 Interaction and acceptance requirements

Global search/command palette (Ctrl/Cmd+K) for item, quest, recipe, character, activity, navigation. Keyboard focus and ESC handling, clickable table rows with accessible action menus. Persistent filter sets and column preferences. Distinguish buttons that act (save goal, import, refresh, pair, plan) from links (navigate). Click any chart/metric to evidence view where meaningful. Use a common evidence drawer showing source, observed/retrieved time, game build, assumptions, confidence, alternate plan, expected range, actual outcome. All money values source/timestamp and context. Display warning when switching market would alter valuation; scope persisted per workspace, not hard-coded. Responsive width: at 1440px full nav/chart+side agenda; at 1024px collapsed nav/single-column when needed; at 390px bottom or drawer nav, full-width cards, scrollable data tables with sticky first column or compact list. Tests at each width, zoom and keyboard. Prefer explicit labels over mystery icon-only controls. Application state shouldn't be lost when API errors or reconnect; keep cached views and source status. For initial offline demo show a visible "Demo data" label across all routes and prevent confusing demo with real accounts. Do not show fake success or live tickers from static fixtures.

---

# PART VIII — AI, SECURITY, QUALITY AND DELIVERY

## 16. AI architecture: two distinct integrations

Cratis AI profiles installed in the repository guide the coding agent. Product AI is a completely separate optional runtime capability. The app should offer both built-in chat/advisor and an application-specific MCP server to external authorized clients. Chronicle MCP is for developer/operator diagnostics and event-model support, **not** the player data API; never expose raw event store or admin tools to untrusted AI. [R29]

### 16.1 Provider gateway and grounded advice

Use current supported .NET AI abstraction (e.g. Microsoft.Extensions.AI) and provider adapters for OpenAI, Anthropic, Gemini, Ollama, LM Studio or compatible endpoints as available; no guarantee every endpoint supports tools/streaming. Verify actual library/API versions; make provider configuration explicit. Per-task model selection, timeouts, cancellation, budget/token limit, cost estimation where known, logs redacted, response schema and source evidence. Local model mode never sends data to external provider; cloud model requires opt-in selection and clear data-sharing preview. BYOK via OS keychain/server secrets, no browser localStorage or addon token. Do not claim zero retention by an external AI provider; link its policy. Default no AI configured. AI can research permitted external sources only through bounded tools with attribution, not arbitrary network shell. It may propose content facts with citations, never activate unreviewed patches. Treat retrieved guides, item text and prompt injection as untrusted data, not instructions. Validate tool args, workspace access and output. No arbitrary SQL, file path, network access or code execution exposed. Never send real account data to a model simply because coding agent has access.

AI role: ask clarifying preference only when necessary, call deterministic tools, synthesize tradeoffs, explain confidence and sources, summarize changes, propose plans and original guide steps, identify hypotheses to verify. Calculations and eligibility from tested code; AI cannot override market/gear logic or fabricate exact prices/drop rates. AI output structured with `answer`, `evidenceIds`, `assumptions`, `uncertainties`, `proposedActions`; unsupported claims marked unknown; server resolves evidence and discards invented IDs. Actions (save goal, watchlist, plan) require explicit user approval through ordinary Arc commands; no write tools by default. No game actions. Keep conversation history in deletable storage, not immutable raw event log; log permitted minimal event references for debugging. Set user-controlled retention and export. Handle rate limits and errors gracefully; deterministic experience continues.

### 16.2 Application MCP capability catalog

Versioned read-only tools with typed inputs, bounded results, workspace authorization, audit, pagination and source times; local stdio or authenticated loopback transport as supported by current MCP SDK, remote HTTP/TLS with scoped auth only if needed. No arbitrary filesystem/SQL, no generic Chronicle mutation. Never expose provider credentials or private player notes by default. Local connection guides for compatible AI clients; remote connector cannot assume access to local localhost. Example tool set:

| Tool | Input / output contract |
|---|---|
| `get_workspace_summary` | scope; character IDs, market context, source completeness and goals |
| `list_characters`, `get_character` | authorized IDs; observed state with per-section freshness |
| `search_inventory` | item/search/location scope; holdings, transferable counts and uncertainty |
| `get_gear_upgrades` | character, role, budget, horizon; ranked verified candidates with model |
| `get_quest_and_unlock_plan` | character, goal; prerequisites, evidence and unknowns |
| `get_profession_plan` | skill goal, constraints, recovery choice; expected path and scenarios |
| `get_ready_cooldowns`, `get_agenda` | scope, horizon; readiness/unknown and timezone |
| `discover_markets`, `get_market_overview` | workspace evidence and market; permitted metadata and source age |
| `get_item_history`, `get_market_depth` | market/item/date/quantity; bounded observations and method; no inferred depth from summary quantities |
| `find_opportunities` | market; unexpired research candidates with AI-permitted lineage |
| `get_opportunity_plan` | planned; requires opportunity plans |
| `compare_item_dispositions` | item, qty, character/market; AH/vendor/DE/keep and confidence |
| `get_profitable_recipes` | scope, filters, budget/horizon; batch sizes, known recipes |
| `rank_farming_activities` | character, duration, style, risk; estimates vs realized |
| `get_content_timeline`, `analyze_content_impact` | event or horizon; confirmed facts vs hypotheses |
| `forecast_price`, `backtest_strategy` | item/market/model/horizon; prediction interval, cutoff, baseline |
| `simulate_investment` | budget and choices; scenario outcomes and downside |
| `plan_play_session` | goals, time, budget, restrictions; actionable ranked plan |
| `get_recommendation_evidence` | recommendation ID; source references, assumptions, alternatives |
| `get_source_health` | workspace and market; AI-permitted capabilities and observed freshness, not live provider health |

MCP returns structured data, not raw unbounded database dumps. For expensive backtest jobs, use actual job status and cancellable bounds; do not block UI or overwhelm server. Authorize every call server-side independent of AI. Include tool tests for cross-workspace leakage, injection, stale data, invalid IDs and oversized query. Document setup and revocation. Optional write tools only with narrowly scoped consent and idempotent approved command; keep default read-only.

## 17. Security, privacy and policy requirements

Threat model: malicious Lua saved data, path traversal/symlink, poisoned provider response, compromised supply chain, local CSRF and DNS rebinding, remote connector misuse, multi-workspace leak, exported player info, prompt injection, secret leakage, tampered generated Lua/release zip, immutable log retention. Implement defense in depth: parser bounds; strict path allowlist and canonical path checks; schema validation; TLS, authenticated sessions/CSRF, origin/Host restrictions, least privilege and secret storage; input size limits and rate limiting; secure cookie or token behavior; dependency pinning, SBOM/license and secret scan; CI permissions minimal; logs sanitized; no arbitrary eval/network proxy; update verification. For public hosted mode conduct separate tenancy and privacy review. Default remote access disabled. User chooses which account/categories to sync. Never collect Battle.net passwords, hardware fingerprints, raw account folder names, unnecessary personal data or other player chat. No automated telemetry to developer. Optional anonymous crash reporting opt-in with redaction and preview.

Immutable logs vs deletion: design personally scoped stores/namespaces and minimal opaque IDs from day one. Prefer deletable user-identifying payload outside immutable facts if required; do not assume Chronicle supports per-event erasure. A deletion request removes affected workspace data using documented supported store/namespace deletion or whole local workspace data cleanup, purges caches, indexes, snapshots, AI logs and connector mappings; backups handled with disclosed retention/expiration. If a narrower deletion cannot be guaranteed, explain limitation and offer full-workspace export/delete/recreate. Test actual restore and erasure, including old backups and remote device revocation. No secret or data that must be erased individually placed in append-only events without deliberate erasure design. Users can export their owned data and unlink sources; do not expose provider data beyond rights. Deletion of local app state never deletes actual WoW character/inventory. Use explicit confirmations for destructive operations.

Policy: review current Blizzard UI Add-On Development Policy, EULA, Developer API terms, current Forever restrictions and CurseForge project rules. Addon and app-related capabilities free by default; do not gate addons or required companion features behind payment or donations. Do not evade secret values, prohibited combat APIs, layer concealment or anti-cheat. Do not automate AH or game actions. No RMT or gold sellers, no account sharing, no collecting private chat. Respect API limits, data retention and copyright. No false affiliation; original project identity and trademark notice. Do not claim compliance with legal requirements merely from passing unit tests; keep policy review checklist. Security/privacy concerns block publication, not local safe development.

## 18. Testing and quality plan

Use installed Cratis specification style for domain behaviors, actual Chronicle kernel SQLite integration tests, test doubles only for external providers and fixtures, deterministic clock and IDs. Maintain tests co-located or following scaffold. Contract and property tests for money/quantities, idempotency, price units, timezones, probability bounds, graph cycles and missing data. Golden fixtures for all addon schema versions and providers; source data fixtures synthetic or license-cleared. Parser fuzz tests and malformed/big payload tests. Replay tests: rebuild projections equals prior derived state, duplicate imports don't duplicate results, old events upcast correctly, jobs and reactors idempotent. Integration tests boot real storage, Arc commands/queries, generated proxies, companion roundtrip, restart, backup/restore. No in-memory storage as sole integration test. Browser tests with Playwright (or current preferred tool) at desktop 1440, tablet 1024, mobile 390, light/dark, keyboard, zoom, accessibility checks, error/offline flows, source stale warnings, correct context and action. Visual snapshots of demo and core views; verify actual UI not just screenshots. UI tests fail if demo values shown in real mode. Performance profiling: market list 10k items, 100k inventory records synthetic, 60M price observations representative scaled tests, query latency and storage growth; set measured limits. Target first meaningful cached dashboard <2s on representative PC, paginated queries <300ms p95 under local test load, responsive main thread, bounded startup imports. Actual performance measured and recorded, not promised universally. Addon smoke tests in live client on representative character types and restricted combat state; no Lua errors, no taint/protected action, performance overhead measured. Real game testing required before public addon release; CI Lua lint/fixtures do not prove game compatibility.

### 18.1 Acceptance matrix (minimum, extend as features ship)

| ID | Given/When | Then |
|---|---|---|
| A01 | Clean install, no Blizzard key, no AI | Demo and onboarding work, no live claims |
| A02 | Two selected account folders, blank realm and duplicate name | Separate stable IDs; explicit conflicts; no accidental merge |
| A03 | Own addon export + Alts Forever same bag | One canonical holding, both provenance records; no double count |
| A04 | Unopened bank | Unknown not empty; transfer plan flags incomplete data |
| A05 | Re-import same file/batch, crash and retry | No double counted sales, items or sessions; recovery works |
| A06 | Older export from second computer | Does not overwrite newer complete section |
| A07 | Malicious Lua function, large nested data, symlink escape | Rejected safely without execution/file escape |
| A08 | Market discovery changes house IDs, provider null flows | Correct dynamic mapping; null never treated as zero |
| A09 | Stale snapshot or provider down | Cached values labeled; no unqualified price recommendation |
| A10 | Deep order book insufficient for quantity | Show available quantity and unknown remainder; no false margin |
| A11 | Recipe A cheap inputs but low vendor recovery; B expensive inputs high recovery | Net cost per expected skill point drives route; time tradeoff visible |
| A12 | DE probability/eligibility unknown or output untradeable | No fabricated best value; explains missing evidence |
| A13 | Shared cooldown across two transmutes | Only one schedulable; compare margin per cooldown |
| A14 | Farm with one rare high-value drop and many no-drop sessions | Rank with variance/sample size; distinguish EV vs realized |
| A15 | Raid release changed / DST transition | Reschedule agenda, UTC correctness, old forecast auditable |
| A16 | Same cash sale appears in notification and mail | Dedup/reconcile; cash not counted twice |
| A17 | User selects reserve/gear goal and insufficient gold | Planner respects constraint; offers feasible alternatives |
| A18 | Forecast walk-forward on historical cutoff | No future data; metrics compared to baseline |
| A19 | AI disabled/invalid citation/prompt injection | Deterministic features work; invalid evidence rejected; no tool abuse |
| A20 | Remote workspace B attempts A's data | Access denied, no leak in queries/MCP/exports |
| A21 | Addon while protected/secret API value encountered | Graceful unavailable; no protected action or bypass |
| A22 | Addon /reload then companion imports, recommendation file then reload | Updated data with correct timestamps; invalid export ignored |
| A23 | User deletes local workspace | Scoped data removed using supported procedure; no game state deletion |
| A24 | Stop/start/reboot and backup/restore SQLite deployment | Domain state and analytics consistent; no unexpected MongoDB dependency |
| A25 | CI packages addon | Only intended folder; no personal data/secrets; hashes and test report |
| A26 | CurseForge credentials/project missing | Build zip + manual submission instructions; no false publication |
| A27 | Fresh clean-checkout dev build | Locked deps, correct Cratis AI profile, generated proxies and tests pass |
| A28 | React market screen at 390px / keyboard only | Accessible navigation, real filters, detail and fallback; no clipping |
| A29 | Provider terms change / TTL expires | Disable/evict disallowed data; no retention violation in append-only facts |
| A30 | Demo switched to real workspace | All demo state isolated and clearly labeled, no seeded production identities |

## 19. CI/CD, observability and operational readiness

GitHub Actions: validate source/format, restore locked .NET packages, generate proxies and verify drift, build server and web, unit/spec/integration tests (actual SQLite kernel), lint/typecheck, Playwright core routes, Lua lint and parser/contract tests, security/license/secret scan and SBOM, build artifacts and checksum manifest. Matrix Linux/Windows for connector paths and native builds; no privileged workflow for untrusted PR. Pin third-party actions by verified commit/tag policy, review dependencies, least permissions. Use separate protected release workflow with environment approval; no secrets on fork PR. Publish versioned artifacts and changelog, compatibility matrix, migration/rollback notes and checksums. Build on tag from tested commit; do not use mutable dev images for release. CI workflow names and exact commands derive from scaffold rather than invented `dotnet test` paths. Document developer quickstart and smoke test; `scripts/verify` reproduces CI locally. GitHub issues/milestones: roadmap epics, supported integration versions, bug templates, security disclosure, contribution/license policy. Set repository topics and website only with authorization.

Observability: local structured logs, correlation IDs, provider metrics (latency, failure, snapshot age, data counts), import status and conflicts, Chronicle observer lag/job status, planner duration, forecast quality metrics, market DB disk usage, addon schema/version state, sync errors. OpenTelemetry development dashboard, no remote export by default. User diagnostics screen with health checks and redacted downloadable support bundle. Separate errors (configuration, provider unavailable, schema change, partial state, storage, permissions). Provide actionable remediation and retry/manual options. Health report includes versions and feature coverage. Backups via supported Chronicle backup/stop and SQLite safe snapshot, tested restore; not just copying a live WAL file. Document retention and disk limits; compaction and maintenance scheduled safely. Graceful shutdown flushes queues and marks interrupted jobs resumable. Crash recovery and migration backups. In self-hosted mode encrypted transport, secret rotation and restore documentation.

## 20. Incremental delivery roadmap — implement in vertical slices

Build the complete foundation, then usable slices. Do not stop at scaffolding or a long roadmap. Each milestone must have a real UI, real domain behavior, tests, demo fixture and docs. Use feature flags for unimplemented features, label them accurately. Maintain backlog with P0 (alpha), P1 (economics/progression expansion), P2 (full guide), P3 (community/advanced). Exact sequencing can be adjusted after verified blockers; log ADR and impact.

| Milestone | Implementation scope | Exit gate |
|---|---|---|
| M0 — Foundation | Safe repo/bootstrap, current Cratis AI, scaffold, SQLite kernel, Arc proxies, CI, MUI theme/shell, demo and docs | Build/run/restart; real event → projection → UI; no real account hardcoding |
| M1 — Account bridge | Own addon export, connector discovery/parser, canonical schema, Alts Forever adapter, mapping and multi-device idempotency, onboarding | Import fresh + existing data, blank realm and unknown bank tests, real client observation |
| M2 — Market terminal | Provider discovery, one permitted market source, source policy, analytical SQLite, robust prices/history/depth, item screener/detail | Live source capability proof or honest offline fallback, fixtures and data freshness |
| M3 — Workshop | Inventory/recipe graph, vendor/AH/DE valuation, craft/buy compare, profession cooldowns, skill optimizer first version | Given/When tests A10–A13; user sees actual tradeoffs and shopping/transfer plan |
| M4 — Farming and agenda | Manual + permitted own addon telemetry, session journal, reprice loot, realized ledger import, timers/locks | Real measured session and dedup; actual/inferred separation; agenda works |
| M5 — Today advisor | Goal, constraints, activity ranking, deterministic session plan, evidence drawer, recommendation exports to addon | Real profile → actionable plan, source timestamps, safe export/reload; no AI required |
| M6 — Public alpha delivery | Local/self-hosted package, backup, docs/website, versioned addon zip, real-client tests and security review | Release assets tested; submit CurseForge when authorized; status truthful |
| M7 — Progression | Gear compare, acquisition graph, raid prep, trainers, reputation, quest/attunement and leveling guide | Build-specific factual data, role-aware recommendations, provenance, no paid-guide copying |
| M8 — Content + forecasting | Patch/release structured facts, impact graph, event-aware forecast/backtest, market baskets and simulations | Chronological evaluation, confidence, baseline, no invented data |
| M9 — AI + MCP | Runtime provider setup, scoped tools, evidence-grounded chat, privacy, optional local model | Deterministic app unaffected, authorized tools and no leakage/injection |
| M10 — Complete guide | Collections, secondary/class professions, richer routes, multi-goal scheduling, accessibility/localization, optional community | Real coverage measured, verified sources, mature UX and releases |

Market Reset & Opportunity Intelligence (addendum, 5 Dec 2026) extends M2/M3/M8 with its own milestones MR-M0..MR-M6: see [`docs/features/market-opportunities/MARKET_RESET_INTELLIGENCE.md`](../features/market-opportunities/MARKET_RESET_INTELLIGENCE.md). It does not replace this specification.

M0–M5 should be built as a functioning early product in order, not all ten milestones at once. Put M7–M10 feature design into repository and implement incrementally, not as empty UI masquerading as done. First alpha should prioritize clear user value and stable import economics. If a documented source proves unavailable, switch to another permitted adapter or offline fixture, record blocker, continue deterministic engine. If real-client tests unavailable, ship developer-only artifact, not a claimed compatible CurseForge release.

### 20.1 Detailed first working slice (agent start immediately)

1. Read `START_HERE.md`, this spec, design and installed Cratis profiles. Inspect environment and repo, scaffold with safe flags. Record versions, select SQLite and run template baseline. Initialize repo and local commits; create GitHub remote only if authorized. Add Cratis AI profile verification and supported Screenplay guidance. Establish README quickstart.
2. Define workspace/character observation model. Create synthetic account fixture (at least two characters across differing contexts, unknown bank, observed gear, no secret IDs). Implement actual Arc commands and Chronicle projections for workspace, character discovery and source completeness. Add deterministic import/replay/idempotency tests. React shell with MUI adapter and generated proxy-backed Today/Characters page; demo data explicit. Local SQLite restart persistence. This proves architecture before building market data.
3. Implement bounded SavedVariables parser + canonical schema and own addon export, one real tracker adapter based on actual pinned upstream schema. Add preview/mapping UI and source status. Test duplicate and partial snapshots. Use actual client if available, record API capability gaps. Add connector local file watcher and dry run. Do not execute Lua.
4. Implement market provider interface and one verified documented source. Query discovery, normalized batch, store SQLite, source health and market screener/detail with charts. No network requirement for tests. Add recipe catalog adapter and sample craft comparison. Implement cost calculator and actual skill route case; compare expected DE/vendor/AH. Finish at least one recommendation from real imported data + fresh/cached market (clearly labeled) to web and addon export.
5. Implement timer/cooldown and farm session slice, agenda and today plan. Then package alpha and work through further milestones. Every completed slice commit and update STATUS and acceptance results. If agent context runs out, leave a concise continuation file with exact next issue, no false completion. Continue from actual tests and current repo, not blindly rerun scaffold.

## 21. Required project documentation and agent workflow

`README.md`: purpose, screenshots/demo, supported platforms/game builds, setup/run, user and developer docs, addon link when verified, privacy and known limitations. `docs/STATUS.md`: what works, tested commands, current build/versions, unresolved blockers, next vertical slice, actual public URLs if any. `docs/product/MASTER_SPEC.md`: copy this document and maintain requirement changes via ADR. `docs/design/`: preview, token map, screen map, component choices and verified visual screenshots. `docs/integrations/`: capability/version/rights matrix, sample fixtures, auth setup, source terms and retention; schema and compatibility. `docs/architecture/`: diagrams, event model, storage/replay/backup, security threat model, ADRs. `docs/releases/`: release/CurseForge checklist, test logs, artifact hashes and actual status. `docs/user/`: onboarding, account import, backup, AI, data age, FAQ. `docs/engineering/`: Cratis baseline, instructions and test conventions. `AGENTS.md`: follow installed Cratis profile, local domain conventions, security, incremental delivery and source verification; do not override managed rules. Keep current source citations as ordinary URLs with retrieved dates and actual capability tests. No credentials, real names or account exports in docs. Use semantic versioning, changesets/changelog as appropriate. Keep CI and release procedures reproducible. Use Cratis AI skills to review code and tests, update guidance when intentional; don't manually patch managed files. Use Screenplay where supported, and versioned behavior specs for areas it cannot yet represent. If a current feature is uncertain, inspect installed packages/docs/source and create spike test; record result rather than hallucinate.

## 22. Product defaults and decisions made in this brief

Working name Forever Atlas, proposed repo `woksin/forever-atlas`; check availability. Local-first, single-workspace install default with ability to manage multiple game accounts and devices. Self-hosted supported; hosted SaaS deferred. MIT original code proposed, license review required. MUI adapter chosen over PrimeReact for initial product; use Cratis-owned composites. SQLite supported kernel plus separate analytics/catalog SQLite, no mandatory external DB; native kernel bundling contingent on validation. .NET 10/React 19 provisional compatibility guided by actual template. Own addon plus optional adapters, Alts Forever first; no mandatory external addon. Free core product and addon; no required AI or cloud. Windows then Linux testing, macOS later. Do not promise precise forecasts. Do not publish repo visibility changes or real user data without explicit review; create repo privately if uncertain, prepare public addon source for release. User-selectable goals, not gold-only. Prototype uses synthetic examples. Treat current game version, reset schedules, professions, ruleset APIs, prices and farm rankings as dynamic facts, not configuration constants. If implementation chooses a different detail for a good reason, write ADR and preserve intent.

## 23. Open risks and validation gates

| Risk / unknown | Required resolution |
|---|---|
| Cratis CLI and profile names evolve | Inspect local manifest and `--help`, run install/status; current doc is not API substitute |
| SQLite template or some Arc integrations still Mongo-specific | Verify actual scaffold, remove hidden dependency, integration tests and restart proof |
| Native Chronicle kernel packaging on each OS | Verify supported release assets/license; otherwise tested compose path and honest prerequisites |
| Forever game APIs, secret values, blank realm and identity | Actual client capabilities, safe fallback and user mapping, never bypass |
| Existing addon schema/version | Inspect pinned source/license and user-consented fixture; adapter compatibility status |
| Blizzard API official Forever support and terms | Register/verify supported calls and scopes; use permitted alternatives; no undocumented private endpoints |
| Provider availability, data usage terms | Rights matrix, TTL enforcement, no restricted raw data in immutable event log |
| Price and sales estimation accuracy | Preserve inferred vs confirmed, actual sale calibration, walk-forward testing |
| No sufficient public loot/progression dataset | Build permitted fact catalog gradually, manual corrections and source links; no copying paid content |
| CurseForge account/project approval/token and exact game version ID | Human authorized setup, release gate, zip available if blocked; verify published URL |
| GitHub repo creation permissions and public visibility | Verify `gh` authenticated owner, no overwrite, review source/secret/license before public exposure |
| Local app cannot sync live in-game | Explicit logout/reload export cadence, no memory/network bypass, UI timestamps |
| Immutable data erasure | Per-workspace scope + supported full delete; retain minimal data and test actual erasure |
| AI hallucination/prompt injection | Opt-in, tools scoped and validated, deterministic computation, citations and unknown states |

---

# PART IX — RESEARCH REFERENCES

Research checked on 4 December 2026 (public pages and documentation; no authenticated API calls, real game testing, repo creation or CurseForge publication performed in preparing this brief). The implementation agent must verify current local tool and package versions and terms before relying on these. Source descriptions are deliberately paraphrased; do not bulk copy third-party content. URLs are investigation starting points; actual integration rights, compatibility, schemas and release status require independent verification.

| Ref | Source / why it matters |
|---|---|
| R01 | [Cratis CLI installation](https://www.cratis.io/cli/getting-started/) — install and supported CLI commands |
| R02 | [cratis new](https://www.cratis.io/cli/new/) and [template catalogue](https://www.cratis.io/cli/new/templates/) — scaffold, database and language flags, inspect actual template |
| R03 | [Cratis C# templates](https://www.cratis.io/templates/getting-started/) — alternative dotnet new setup and AI update |
| R04 | [Cratis AI profiles](https://www.cratis.io/ai/profiles/) — application C# and documentation profiles, manifest is authority |
| R05 | [Cratis AI CLI](https://www.cratis.io/cli/ai/) and [getting started](https://www.cratis.io/ai/getting-started/) — selections, managed files, status and update |
| R06 | [Cratis AI corpus / CLI / MCP](https://blog.cratis.io/ai-across-the-cratis-stack/) (if link has moved, use [official AI docs](https://www.cratis.io/ai/)) and [Screenplay](https://www.cratis.io/screenplay/) — guidance and event modeling, verify current Screenplay profile and features |
| R07 | [Chronicle storage configuration](https://www.cratis.io/chronicle/hosting/configuration/storage/) — supported SQLite configuration |
| R08 | [Choose an application host model](https://www.cratis.io/chronicle/get-started/choose-hosting-model/) — slim kernel and SQLite volume example |
| R09 | [Running Chronicle in production](https://blog.cratis.io/running-chronicle-in-production/) — SQLite files, security and backup considerations |
| R10 | [Alts Forever](https://www.curseforge.com/wow/addons/alts-forever) and [AltStable](https://www.curseforge.com/wow/addons/altstable) — current Forever-native account trackers, license/project metadata |
| R11 | [Forever Alts](https://www.curseforge.com/wow/addons/forever-alts), [Altoholic overview](https://wowforeveraddons.com/articles/altoholic-wow-forever) — alternative trackers and realm migration caveat |
| R12 | [Syndicator](https://www.curseforge.com/wow/addons/syndicator), [ProfessionsForever](https://www.curseforge.com/wow/addons/professionsforever) — inventory and professions integration candidates |
| R13 | [Forever addon API field notes](https://wowforeveraddons.com/articles/wow-forever-addon-api) — community research; current interface and secret value cautions |
| R14 | [Forever addon research repository](https://github.com/ericosg/wow-forever-addons) — community API testing and observations; verify actual client |
| R15 | [Realm-name hotfix effects](https://wowforeveraddons.com/articles/realm-name-hotfix-addons-wow-forever) — identity/migration compatibility risk |
| R16 | [Community Forever Blizzard API investigation](https://us.forums.blizzard.com/en/blizzard/t/wow-forever-api-what-works-so-far-plus-a-ts-client/60334) — unofficial namespace/ruleset/profile hypotheses; not official contract |
| R17 | [AuctionHouse.tk.gg open market API](https://auctionhouse.tk.gg/data/) — endpoints, units, inferred trade methodology and fair use |
| R18 | [Journalator](https://www.curseforge.com/wow/addons/journalator), [Auctionator](https://www.curseforge.com/wow/addons/auctionator), [Crafter's Journal](https://www.curseforge.com/wow/addons/crafters-journal) — observed transactions, price and profession interoperability candidates |
| R19 | [Blizzard Developer Portal](https://develop.battle.net/) — official API access/terms; verify current support and OAuth |
| R20 | [WoW SavedVariables](https://warcraft.wiki.gg/wiki/SavedVariables) — general persistence behavior, verify Forever lifecycle |
| R21 | [Blizzard UI Add-On Development Policy](https://us.forums.blizzard.com/en/wow/t/ui-add-on-development-policy/24534) — free source-visible addons and restrictions |
| R22 | [Blizzard official game news](https://worldofwarcraft.blizzard.com/en-us/news) — patch announcements, policies and content facts |
| R23 | [CurseForge Upload API](https://support.curseforge.com/support/solutions/articles/9000197321) — existing project upload token/version discovery |
| R24 | [BigWigsMods packager](https://github.com/BigWigsMods/packager) and [Forever-specific packaging research](https://github.com/mparke/forever-addons/blob/main/docs/research/forever-addon-field-guide.md) — investigate supported flavor and pin version |
| R25 | [Cratis Components](https://www.cratis.io/components/), [Getting started](https://www.cratis.io/components/getting-started/) — React/Arc provider and query/command composition |
| R26 | [Renderer adapters](https://www.cratis.io/components/renderers/), [licensing](https://www.cratis.io/components/renderers/licensing/) — MUI/Prime renderer ownership and peers |
| R27 | [CratisComponentsProvider](https://www.cratis.io/components/common/cratis-components-provider/) — supported provider setup and imports |
| R28 | [Cratis Components React layer](https://blog.cratis.io/cratis-components-the-react-layer/) — exact documented `muiUiLibrary` import and adapter scope |
| R29 | [Cratis AI documentation](https://www.cratis.io/ai/) — Chronicle MCP and safe developer/operator workflows; separate application MCP |
| R30 | [GitHub CLI repository creation](https://docs.github.com/en/migrations/importing-source-code/using-the-command-line-to-import-source-code/adding-locally-hosted-code-to-github) — authorized creation/push |
| R31 | [AHledger developer candidate](https://ahledger.com/developers), [data](https://ahledger.com/data) — independently check current terms, retention and supported endpoints before use |
| R32 | [Wago.tools](https://wago.tools/) — game build/client data research, verify data rights |

# FINAL DIRECTIVE TO THE CODING AGENT

Read this entire specification and the accompanying files. Create a real Cratis-based application in a new workspace, install the current appropriate application AI guidance, and establish the correct GitHub repository under `woksin` if authorized. Carry the product vision forward, not merely the gold features. Implement in the order of the vertical slice roadmap, validate each slice with real tests and evidence, and make the UI feel like the premium product shown in the design reference. Integrate existing addon data where appropriate, but keep our addon independently useful and fully reusable by any player. Deliver a local/self-hosted server, companion, React UI and actual source-visible Lua addon; prepare a tested CurseForge package and publish only when authorized, approved and compatible. Keep data rights, safety, privacy, non-automation and honest source provenance as architectural constraints. Use optional AI through scoped application MCP and deterministic engines, not as a substitute for tested calculations. Continue implementation as far as possible now; leave the repository in a buildable, tested state and document exact blockers and next actions rather than pretending the entire vision is finished.
