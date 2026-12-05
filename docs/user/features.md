# Feature tour

Everything here exists as code on `integration` and is described in [docs/STATUS.md](../STATUS.md). Most of it has **not been built or run** as a combined release; expect rough edges. Pages open from the left navigation (groups: Play, Economy, Intelligence). The command palette (Ctrl/Cmd+K) searches pages, characters, and, from two typed characters, items, recipes, gold goals, quests, reputation factions, content facts and watchlist items in the selected workspace.

## Today (`/today`)

A ranked plan of what to do with your time. It combines Workshop, Professions, Agenda, Farming, Inventory, Ledger and Market data with the observed workspace summary. You set goals, available time and a cash reserve, mark activities eligible or not, and regenerate explicitly. Each recommendation shows its evidence, and you can bookmark, dismiss, snooze or mark one done. Past plans and recorded evidence have permalinks. Ranking is deterministic arithmetic, not a prediction. Today can also be exported as cached advice for the addon.

## Characters (`/characters`, `/characters/:id`)

A roster with completeness per section, and a character hub that gathers recommendations, holdings, professions and cooldowns, quests, lockouts, instance entries, mail expiry, cash flows, an equipment audit (durability, empty slots, missing enchants where an enchant ID of zero was observed), observed gear-upgrade deltas, gear sets from ItemRack or Outfitter, and an AutoBiographer journey timeline. Sections say "No data imported" or "Stale" (older than 7 days).

## Inventory (`/inventory`)

Holdings per character and location (bags, bank, equipped, mail) with known, stale and unknown states and account totals marked as lower bounds when something is unknown. You can set a reserve per item, restock targets, and mail routing rules (which character should receive which items). Binding is shown only when the addon reported it; absent means unknown. A per-workspace policy decides whether non-bag stock such as a fresh mailbox counts as available.

## Market (`/market`)

- Screener with watchlist, materials, consumables, gear and recipes views, freshness and confidence chips, and a Sources tab with provider health.
- Item pages (`/market/items/:id`) with price history, provider coverage, watch toggle and alert thresholds. Minimum asks are asks, not sales.
- Portfolio with manual trades, weighted-average cost and trading profit and loss from counted auction sales.
- My auctions: your listings compared with fresh asks, with relist suggestions.
- Sell or keep: advice per stack that respects saved plans, raid prep, reserves and a keep-list. Estimates show their evidence, and unknown proceeds stay separate.
- **Deals**: below-vendor, below-typical and craft-spread opportunities, with watch and exclude actions. Flip candidates are not offered because no source retains per-listing depth. The deposit is not subtracted from the gap.
- Price index (`/market/index`): fixed baskets of up to 20 weighted items using daily median asks.
- What-if exit calculator on the item page. It does not model depth or sale likelihood.
- Alert history (`/alerts`) of Agenda, Market and undercut browser alerts, with acknowledge and snooze.

Price sources: local addon price snapshots and your own imports. The built-in offline provider has 57 **invented** items and is labelled fixture. A third-party provider adapter exists but is disabled by default and has never been called. No verified live market source exists yet.

## Workshop and Professions (`/workshop`, `/professions`)

Professions shows observed skills and recipes (secondary and class professions included, unverified) and cooldown timers. Workshop compares crafting against buying, computes shopping lists, and finds the cheapest skill-up path. Production plans are advice; you can save a plan snapshot. Shopping lists export as text, CSV or an Auctionator import string whose format is assumed, not verified for Forever. Recipes come from observed data first; the catalog is fixture-based and labelled.

## Farming (`/farming`)

A manual session journal (start, pause, resume, end, loot, costs, sales, notes) with realized and provisional value kept apart and gold per active hour. Route ranking blends a catalog benchmark with your measured sessions and shows confidence. Also: a personal loot log (`/farming/loot-log`), drop attempt tracking (`/farming/drop-attempts`; the "chance by now" shows only when you enter your own drop-rate estimate), and a TomTom waypoint export from imported GatherMate2 nodes.

## Agenda (`/agenda`, `/agenda/week`)

Deadlines and timers: profession cooldowns, lockouts, instance entries (with an hourly-cap estimate that is **unverified**), world buffs as observed (never counted down or predicted), gold goal deadlines, and raid plans. Opt-in browser notifications cover Agenda, Market and undercut categories while a tab is open. Reset times are never guessed.

## Progression (`/progression`, `/raid-prep`)

Gear: stat weight sets, upgrade goals and an observed-upgrade advisor, and Pawn tag exchange. Quests and attunements, reputation goals, a leveling route with a time-played and pace panel, training needs. Raids: plans, prep checklists, readiness and `.ics` calendar snapshots. The built-in catalog is a synthetic fixture; none of it describes the real game.

## Content (`/content`)

Announcements, release dates and facts with propose, verify and reject states and an audit trail, an impact view, and forecasts with q10/q50/q90 bands and walk-forward backtests on retained Market asks. Forecasts show their source and withhold a result when history is short. `/content/review` holds your own knowledge corrections with evidence and accept or reject.

## Collections and Guide (`/guide`)

Collection goals (mounts, pets, appearances, achievements, exploration) with manual acquisition and a shared-run planner within a time budget. Observed mount journal entries from the addon are shown but not mapped to goals. The demo collectible catalog is demo only.

## Goals and Ledger (`/ledger`)

The ledger composes realized cash flows (imported sales, manual entries, optional Journalator legacy import) with per-character gold history. **Gold goals** take a target, optional deadline and pace window; progress uses the gold last observed, a missing character makes the sum a lower bound, and the projected date is arithmetic, not a forecast. Recap (`/recap`) is a read-only weekly summary with Markdown export.

## Advisor and MCP (`/advisor`)

Optional and off by default. Details and consent rules are in [Privacy](privacy.md).

- **Advisor chat:** configure one provider per workspace, pick data categories, review an exact preview of what will be sent, confirm, and get an AI interpretation shown separately from deterministic evidence. Prompts and answers are not stored.
- **MCP endpoint:** a read-only local endpoint for a trusted MCP client, enabled only by environment variables you set (workspace ID, token, expiry). Setup: [MCP guide](../integrations/mcp.md).
- **Assistant proposals:** separately opt in so a client may propose one Agenda reminder or manual collection goal. Nothing applies until you approve the exact preview; proposals expire after 24 hours.

## Settings (`/settings`)

| Area | Purpose |
| --- | --- |
| Demo workspace, imports | Load demo data; import SavedVariables and third-party addon files with a preview first; source history; unknown character mappings |
| Setup, Coverage (`/settings/coverage`) | A checklist and a characters-by-sections coverage matrix |
| Display, Accessibility (`/settings/accessibility`) | Theme, English or Norsk bokmal (partial: module text is not fully translated), reduced motion, contrast, text scale 100-200%, time format |
| Browser notifications | Per browser and workspace, opt-in |
| Players met | Off by default; separate workspace opt-in with 30-day history and deletion controls. Details in [Privacy](privacy.md#players-met) |
| Diagnostics (`/settings/diagnostics`) | Health checks and a redacted support bundle you can read before saving; nothing is uploaded |
| Backups | Instructions for the Connector WTF backup (see below). No in-app listing |
| Workspace | Download a portable snapshot; import a snapshot into a new workspace after a preview, or merge it into the open workspace with a choice per section (nothing is removed) (restores characters as exported, item catalog, drop targets, gear sets, restock profiles, mail routing rules, deal and notification preferences, saved production plans with the prices of their saved date, currency history; not goals, ledger, loot log or sessions); confirmed workspace removal |

### Backups

Two separate things:

- **Addon settings backup (Connector):** `ForeverAtlas.Connector backup | verify <id> | restore <id> --confirm --game-closed`. It copies allowlisted SavedVariables (and optionally `config-cache.wtf` and `AddOns.txt`) from one configured install and account into SHA-256 verified snapshots with retention (default 5). Close the game first. Restore makes a safety copy before replacing anything. Limits: 1,024 files, 32 MiB per file, 128 MiB total. Backups are unencrypted and may include character names. Cross-platform confinement and recovery from a partial restore are unexercised. See the [Connector guide](../integrations/connector.md#back-up-and-restore-addon-settings).
- **App data backup:** stop the stack and run `node scripts/local.mjs backup <archive>`; restore into a fresh project. See [backup and restore](../operations/backup-restore.md). The in-app portable snapshot is **not** a full backup (see [limitations](limitations.md)).

### Data and storage cleanup

- **Addon:** in game, **Settings → Data** shows approximate record counts per section, prunes observations older than 7, 30 or 90 days, or clears one section. See the [addon guide](addon.md).
- **App:** removing a workspace deletes workspace-scoped read models through a tombstone event. It does not erase Chronicle's event history; to remove everything, delete the stack's data volume (see [Privacy](privacy.md)).
