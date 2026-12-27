# Privacy

This page summarises the [privacy notice](../operations/privacy.md) and the trust boundaries in [ADR 0080](../decisions/0080-h-advisor-trust-boundaries.md). Forever Atlas is a single-machine developer preview. You are the operator: nobody else holds your data.

## What is stored, and where

| Data | Where | Contains |
| --- | --- | --- |
| Addon observations | `WTF/.../SavedVariables/ForeverAtlas.lua` (written by the game client) | Character and realm names, local identifiers, inventories, professions, timers, farm sessions, and notes you typed |
| Generated caches | `Interface/AddOns/ForeverAtlas/Generated/*.lua` (written by the Connector) | Advice for one character; can include reminder and goal labels |
| Chronicle data | Event store and SQLite read models in the bundle's data volume, or a per-checkout Docker volume when running with Aspire | Imported data, derived views, plans, goals, ledger entries, preferences |
| Players met (off by default) | `players-met/<workspaceId>.db` in the app's local data directory, separate per workspace; the addon keeps its own copy in the `ForeverAtlasPlayersMet` SavedVariables global | Names, realms, class and level when known, zone and first and last seen. Kept 30 days. See [ADR 0256](../decisions/0256-players-met-opt-in.md) |
| Group members | `group-members/<workspaceId>.db` in the app's local data directory, separate per workspace | The labels you type for people you play with. Never in events, exports, backups or MCP; removed after 90 days unused, when you forget a member or delete the workspace |
| Supply drives | Chronicle data and backups | The drive name, date, item IDs, amounts and member IDs. Member labels are not stored with them, so do not type people's names in the drive name |
| Loot council profiles | A separate database file per workspace in the app's local data directory | What a member chose to share with you; removed when you forget it or more than 30 days past its validity date. See [group loot](group-loot.md) |
| Connector config and cursor | Your per-user application data folder | Paths, workspace ID, hashes and timestamps (not raw content) |
| Connector WTF backups | The private directory you configure | Unencrypted copies of addon files, with relative paths that may include character names |
| Advisor provider key | The backend OS user's local application data, encrypted with ASP.NET Data Protection | Ciphertext only; the key is never sent back to the browser. On macOS and Linux, only file permissions protect the key ring. Startup and workspace deletion check for unreferenced keys older than ten minutes |
| Browser-local settings | Your browser | Theme, language, notification and some per-workspace preferences |

A friend’s imported level splits stay in this browser, separate for each workspace. They are never sent to the server or included in workspace exports or backups. Remove them from the splits table or clear site data; deleting the workspace also clears its imported splits in the browser you used to delete it.

When running with Aspire, `chronicle-data/` holds the app's own files, such as the market database and private stores. If it also contains an old Chronicle database, see [how to move it into the Docker volume](../operations/troubleshooting.md#earlier-data-in-the-source-run).

The app does not ask for your Battle.net password and does not read game memory. The addon does not use an external network, read private chat, or store mail text or sender names.

## What never leaves your machine

- SavedVariables files, imports and the data volume stay local. The Connector accepts only loopback app URLs, ignores proxies and redirects, and does not upload files.
- No automatic telemetry or crash reporting goes to the developers. The Compose bundle sets no OTLP destination. If you configure an exporter yourself, you control where traces go and what they may contain.
- The static website has no scripts or analytics; its host may log requests.
- Diagnostics (`/settings/diagnostics`) show a redacted support bundle that you read before saving. Saving records only the size and ruleset version. Redaction is pattern-based, so read the preview before sharing.

Data leaves your machine only when you choose it: an AI provider request (below), an MCP client you connect, a third-party price provider you enable, or files you share yourself.

## Players met

Players met is off by default in the app and, separately, in the addon; the app does not change the addon switch. When enabled, the addon observes only player units in your own party or raid. The app accepts the private section only from a local SavedVariables import and only while the workspace consents. Chronicle records only enable, disable, forget and expire facts with timestamps and counts, never names. The history is excluded from the portable export, the HTML snapshot, the support bundle, the offline archive, advisor and MCP. Rows older than 30 days are deleted. Disabling, forgetting all or forgetting one player securely deletes the rows; deleting the workspace removes the whole file. These are app-level measures. Turn off addon capture separately, and remove copies already in the game's SavedVariables or in backups. Implemented but unverified in a live client.

## Local web boundary and support bundle

The app accepts only localhost Host values, checks the Origin of browser requests, requires a per-session CSRF header and cookie for changes, and sets security headers ([ADR 0258](../decisions/0258-loopback-hardening-and-support-bundle.md)). There is no user login: anyone with local access to the port can use the app. Settings → Diagnostics shows the exact entry list of a support ZIP before you save it. It is built in memory, never uploaded, and excludes workspace records, players met and market data. Not verified on a clean machine.

## AI provider consent

The advisor is off until you configure one provider for a workspace. Before any request:

1. For an external provider, explicitly allow sending to its host in Settings → AI advisor. Revoke there to stop future sends and invalidate pending previews; revoking cannot recall data already sent. Changing the provider kind or host requires new consent.
2. Every data category starts off. Each question picks the categories you allow. Names and activity titles are off by default; character rows use aliases such as `C1` instead.
3. The app shows a one-use preview of the exact question and source data, bound for two minutes. Changing settings invalidates it. The preview names the provider host.
4. Only after you confirm is a request sent. Caps: one request at a time, 30-second deadline, 44 KB input, 600 output tokens, 60 requests per 24 hours per process window. Put a spend limit at the provider; the caps are not a billing guarantee.
5. Credentials and raw imports are never included. The tab keeps up to eight turns in memory unless you explicitly save a conversation locally.

Providers: Ollama or a local OpenAI-compatible server (such as LM Studio or llama.cpp) over HTTP loopback, without a key; run Ollama with `OLLAMA_NO_CLOUD=1` because the app cannot see what a local daemon does. External providers are Anthropic's fixed HTTPS API and OpenAI-compatible public HTTPS endpoints on port 443. The provider's own retention policy applies to anything you send. The model gets no tools, commands or file access, its output is labelled as AI, and exact numbers appear only in separate deterministic evidence. Specs cover parts of these safeguards; no real provider has been verified end to end.

## MCP

The MCP endpoint is off by default, read-only, bound to one workspace by environment variables, and requires a bearer token and an expiry. It accepts only direct loopback connections. A client you connect can send returned data elsewhere, so connect only clients you trust. Revoke by stopping the backend and clearing the variables. See the [MCP guide](../integrations/mcp.md).

## Export and deletion

- **Export:** Settings offers a portable workspace download (roster and a bounded item catalog). It also holds much of what you entered, such as goals, farm sessions, watchlists, preferences, loot rules, group splits and supply drives. It is not a full backup, and group member labels are never in it. For everything, stop the stack and use `node scripts/local.mjs backup` ([backup and restore](../operations/backup-restore.md)). Credentials and host configuration are never in the portable file.
- **Import:** Settings can read a portable workspace file back into a **new** workspace. The file is sent to your own Forever Atlas backend only, is not written to the audit trail, and nothing is recorded until you confirm the preview. Only the sections the importer supports are restored; alert history, raid plans, manual ledger entries and original observations are examples of what is not. See [limitations](limitations.md#backup-and-restore).
- **Delete a workspace:** Settings, confirmed. This removes workspace-scoped read models through a tombstone event, including goals, plans, ledger, watchlist, alerts, advisor state and more. It does **not** erase Chronicle's event history, and it does not backfill cleanup for workspaces deleted before this was added. Shared data (market prices, provider health, published content) is not workspace data.
- **Delete everything:** stop the app and Chronicle, identify the intended project's dedicated data volume, delete it, and also remove old backups, archives and diagnostics. For an Aspire source run, the app's `chronicle-data/` folder is separate and must also be removed if you intend to delete its data. Per-record erasure is not promised.
- **Addon:** use Settings → Data to prune or clear sections and Reset to clear everything the addon holds. This does not affect app copies, backups or game-server data.
- **Restores can bring deleted data back.** Verify a restore before use.
