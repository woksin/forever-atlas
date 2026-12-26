# Known limitations

Taken from [docs/STATUS.md](../STATUS.md), the [addon guide](../../addon/ForeverAtlas/README.md) and the ADRs. This is a developer preview, not a release.

## Verification

- **CI checks each change on Linux:** a release build, the executable specs, the frontend build and lint, frontend behavior specs, and Lua syntax checks, addon packaging and a few addon script tests.
- **CI does not start the app or a game client.** There is no end-to-end run against Chronicle in CI, and a passing build is not proof that a flow works for you.
- **No fresh-install, backup or restore drill is part of CI.** The Docker bundle has not been verified on a clean machine.
- Many feature notes and ADRs still say "not runtime-verified". Treat those flows as untried.

## Game client and addon

- **Unverified in a live Forever client.** The candidate TOC interface `16001` and the game APIs the addon uses (bags, bank, mail, auction, professions, merchant frames, talents, quests, reputation, played time) have not been confirmed. Sections can be partial or missing.
- The Connector write-and-reload flow for cached advice, and the Sell, Post, mail and TomTom helpers, are unverified in game.
- Live bank counts in Raid prep depend on a client API that is unverified.
- Not on CurseForge; publication needs approval and confirmed game-version metadata.

## Data

- **Snapshots are not live.** Unobserved data is unknown, not empty. Professions are partial. Missing realm data is not inferred.
- The built-in progression, recipe, collectible and market catalogs are **synthetic fixtures**. Fixture prices are invented. Observed data replaces them where available.
- **No verified live market source.** The third-party provider adapter is disabled, assumes response shapes, and has never been called. There is no refresh scheduler or rate limiting. Forecasts use stored asks, not sales; Market keeps up to 1,500 points per item.
- **Market data is summary-level.** Opportunity evidence comes from dated asks you import, without exact purchase cost or market-wide depth. Unverified providers supply none.
- Flip candidates in the deal finder are **blocked**: no local source keeps per-listing depth.
- **AllTheThings item-source data is blocked** by redistribution rights ([ADR 0110](../decisions/0110-att-item-source-licence.md)); no dataset ships.
- Instance-per-hour cap default (10) is unverified. Reset, cooldown and lockout times are shown as observed, never guessed. World buffs are never predicted.
- Shopping lists exported as an Auctionator import string assume a format not verified for Forever.
- Search does not cover collection or reputation goals by name, gear, raid plans, alerts or ledger entries.

## Backup and restore

- **Partial restore only.** The portable workspace download restores many things you entered, such as goals, gold goals, farm sessions, watchlists, preferences, loot rules, group splits and supply drives, but not everything. Alert history, raid plans, stat weights, manual ledger entries and portfolio trades are examples of what has no restore section, and observations such as recipes, mail, auctions and lockouts need the original files imported again. Group member labels are never exported. Check the import preview before you rely on it. Uploads are limited to 64 pages and 16 MiB. Use the offline volume backup for a full copy.
- Deleting a workspace does not erase Chronicle's event history and does not clean workspaces deleted earlier. Deletion replay is not runtime-verified.
- Connector WTF backups are unencrypted, capped (1,024 files, 128 MiB total), and recovery from an interrupted restore, link rejection and cross-platform confinement are unexercised. `--game-closed` is your acknowledgement, not a process check.

## Platforms

- Linux x64 Docker bundle only, unverified on a clean machine. Windows requires Docker Desktop in Linux container mode with WSL2 (unverified). **macOS and ARM are unsupported** for the bundle. Windows CI is deferred. Connector discovery defaults cover Windows and macOS paths, but none of this is tested.
- Loopback only. Anyone with local access to the port can use the app; there is no user login. Do not expose it through a proxy, tunnel or LAN. Remote Connector mode is a design only and is not enabled.
- Single machine: no network-share SQLite, replicas or shared volumes. No automatic updater.

## Interface

- English is the default. Most screens also have Norsk bokmål, but some text is still English, for example on the group splits page.
- No screen-reader, keyboard or 200% zoom audit has been run (accessibility settings exist, the audit does not).
- Some read screens show raw numbers such as audit action codes; reviewer names in Content are a fixed local label.

## Advisor

- No streaming, no transcript persistence or export, no client management UI, a single MCP grant per backend start, no character-subset grants. Advisor consent and activity are not persisted for review.
