# Known limitations

Taken from [docs/STATUS.md](../STATUS.md), the [addon guide](../../addon/ForeverAtlas/README.md) and the ADRs. This is a developer preview, not a release.

## Verification

- **The combined `integration` branch has not been built, tested or run.** Tracks were written without builds. The first full build will probably need compile fixes, and generated TypeScript proxies do not exist until a build generates them. A release build, executable specs, frontend build, Aspire startup with Docker and an import-persistence run are all outstanding.
- **No fresh-install, backup or restore drill has been run.** The Docker bundle has not been verified on a clean machine.
- **Trust-boundary specs for the advisor and MCP are pending.**
- **Recent features have no build, spec or runtime verification.** This includes players met ([ADR 0256](../decisions/0256-players-met-opt-in.md)), loopback hardening and the support ZIP ([ADR 0258](../decisions/0258-loopback-hardening-and-support-bundle.md)), training and leveling investment, the catalog coverage report and the raid and scheduling features. Their documentation here describes the source, not observed behavior.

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

- **Partial restore only.** The portable workspace download is not a full backup: it excludes user-entered state (alerts, plans, goals, ledger, farm sessions, preferences, advisor state) and observations such as recipes, mail, auctions, lockouts, talents and quests, which need original files re-imported. Uploads are limited to 64 pages and 16 MiB. Use the offline volume backup for everything.
- Deleting a workspace does not erase Chronicle's event history and does not clean workspaces deleted earlier. Deletion replay is not runtime-verified.
- Connector WTF backups are unencrypted, capped (1,024 files, 128 MiB total), and recovery from an interrupted restore, link rejection and cross-platform confinement are unexercised. `--game-closed` is your acknowledgement, not a process check.

## Platforms

- Linux x64 Docker bundle only, unverified on a clean machine. Windows requires Docker Desktop in Linux container mode with WSL2 (unverified). **macOS and ARM are unsupported** for the bundle. Windows CI is deferred. Connector discovery defaults cover Windows and macOS paths, but none of this is tested.
- Loopback only. Anyone with local access to the port can use the app; there is no user login. Do not expose it through a proxy, tunnel or LAN. Remote Connector mode is a design only and is not enabled.
- Single machine: no network-share SQLite, replicas or shared volumes. No automatic updater.

## Interface

- English is the default; Norsk bokmal covers layout and navigation only. Module text is not translated.
- No screen-reader, keyboard or 200% zoom audit has been run (accessibility settings exist, the audit does not).
- Some read screens show raw numbers such as audit action codes; reviewer names in Content are a fixed local label.

## Advisor

- No streaming, no transcript persistence or export, no client management UI, a single MCP grant per backend start, no character-subset grants. Advisor consent and activity are not persisted for review.
