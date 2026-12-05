# Forever Atlas Connector (M1)

The optional `ForeverAtlas.Connector` console app targets .NET 11. Start the app in local mode and select a workspace in `/welcome`; it shows the workspace ID. The companion never links to game memory, calls game APIs, logs into a game account, forces a reload, or uploads files off the local machine. Log out or reload manually to flush SavedVariables. The game may continue to show an earlier generated recommendation file until the next reload.

## Local pairing and use

1. Use `discover` to list WoW install and WTF account folders on this computer. Discovery checks common Windows Program Files and macOS Applications defaults, or explicit roots (including Wine/Proton). It does not enable any sources. Raw folder names are shown only in the local terminal; do not paste `discover` output into a support ticket. Discovery reads the two supported addon manifests, reports the declared versions and marks only the pinned Alts Forever source shape verified; this is not live-client verification. Confirm the game client before configuring sources.
2. Create a private `connector.json` in the per-user LocalApplicationData `ForeverAtlas` directory, or pass `--config <absolute-config>` before a command. Keep it in a directory only your OS user can modify. Example (invented IDs and directory names):

   ```json
   {
     "appUrl": "http://127.0.0.1:5000/",
     "workspaceId": "11111111-1111-4111-8111-111111111111",
     "wowRoots": ["/Applications/World of Warcraft"],
     "sources": [
       { "root": 0, "path": "_forever_/WTF/Account/SAMPLE/SavedVariables/ForeverAtlas.lua" },
       { "root": 0, "path": "_forever_/WTF/Account/SAMPLE/SavedVariables/AltsForever.lua", "accountToken": "22222222-2222-4222-8222-222222222222" }
     ]
   }
   ```

   `appUrl` must be the actual loopback listener (`127.0.0.1` or `[::1]`), not a hostname. Use explicit, absolute roots and relative account paths. Only the two listed addon filenames may be read for import; backups are not automatically watched. `discover` also lists `Syndicator.lua` and `BagSync.lua` and the installed versions of those addons so the files are easy to find, but the connector never reads or sends them: the [Syndicator import](syndicator.md) and the [BagSync import](bagsync.md) need the character choices made in the app, so they are not sync sources and `sources` rejects them. File content is capped at 16 MiB. Treat explicitly configured directories as trusted against concurrent manipulation by another local process. The connector rejects links/reparse points and does not honor proxies, redirects or remote URLs. Prefer a single authoritative addon per character; same names in different sources are not automatically joined.
3. Run `import --dry-run 1` (substitute a 1-based source number, or omit it if exactly one source is configured) to invoke the app's existing preview without recording an import or cursor. Output is a summary; use the app to review individual characters. Then run `sync` to opt in to automatic updates from exactly the configured sources. Sync pauses an unrecognized same-name conflict until a user reviews and confirms the correct source in the app. Ctrl+C stops sync. Restart after configuration edits; startup always rescans.
4. `status` reports local source availability and the last successful sync seen in the cursor. `doctor` checks configured pairing shape and readable source paths; it does not prove the service is online. `export-diagnostics` prints aggregate JSON only, with no paths, names, IDs, URLs, timestamps, raw content or exceptions. No telemetry is sent. Settings shows the last recorded import and last recorded connector import; duplicate snapshots already imported manually update the local cursor, not the app's import history.

Sync uses a per-source file watcher, debounce, two bounded reads with a hash stability check, retry backoff, and a one-minute reconciliation scan. A cursor beside the configuration stores scoped hashes and timestamps, not raw content; it advances only after an accepted import or a confirmed duplicate. The existing app batch key protects retries if the process stops before saving its cursor. Back up or remove connector configuration and cursors separately from the server data. Stop sync before unlinking a source or deleting a workspace.

## Generated recommendations

`write-recommendations --from <relative-json>` is separate from sync. Set `recommendationsInputRoot` to an absolute input directory and `addonDirectory` to the installed `ForeverAtlas` directory. The addon TOC must already declare `Generated/Recommendations.lua`. Set `recommendationsScope` in config to the exact intended `scope` object. Input is schema 1 JSON: `schema`, integer Unix `generatedAt` and `expiresAt` (future, within seven days of generation), `scope` (`workspaceId`, `accountAlias`, `characterKey`, `market`, `build`), and `items` (up to 200 entries, each with `itemId`, `title`, optional `note`, `copper` and `reasonCode`). The renderer emits one fixed table assignment with quoted Lua byte literals and atomic replacement, never functions, bytecode or commands. It writes no other addon files. This is an offline writer, not a recommendation generator or delivery acknowledgement. After writing, reload manually and open **Today** (`/fatlas`) on the intended account and character. The addon shows [cached item recommendations](addon-generated-data-v1.md#connector-item-recommendations) only when the local account token, current character key, live build and time match. It does not treat these rows as guide steps or tooltip prices. The write–reload–display flow has not been verified in a live Forever client.

## Cached agenda

`write-agenda --from <relative-json>` writes a separate `Generated/Agenda.lua` using the same guarded offline writer. The [Agenda contract and setup](addon-agenda-v1.md) describe the data, `agendaInputRoot` and `agendaScope`, and the manual handoff to the addon.

## Cached waypoint route

`write-route --from <relative-json>` writes `Generated/Route.lua` with the guarded offline writer, separate from sync. Set `routeInputRoot` to an absolute input directory and match `workspaceId` to the app export. See the [Route contract](addon-route-v1.md) for limits, setup and the manual TomTom handoff.

## Cached restock and drop targets

Use **Send to addon** on Restock or Drop attempts, then `write-targets --from targets.json`. Set `targetsInputRoot` to the approved absolute input directory and `targetsScope` to the exact exported scope. The guarded writer checks the workspace, account, character, build and 24-hour lifetime and replaces only `Generated/Targets.lua`. Reload manually to see the cache status and item tooltip lines. See the [Targets contract](addon-targets-v1.md) for limits and what the counts mean.

## Cached mail plan

`write-mail --from <relative-json>` writes only `Generated/Mail.lua` with the guarded offline writer, separate from sync. Set `mailInputRoot` to an approved absolute input directory and `mailScope` to the exact scoped export for the configured workspace. The [mail plan contract](addon-mail-v1.md) describes setup, limits, and the manual mailbox handoff. Keep the file private: it contains character names.

## Addon compatibility report (B-312)

`addons` prints, and `addons --send` posts to the app, a bounded report of the addons installed under the user-approved install folder. Configure `addonsInstall` as `{ "root": 0, "path": "_forever_" }` (a relative folder below one of `wowRoots`; an empty path is the root itself). The scan uses the same confinement as other file access: no symlinks or reparse points, no traversal, at most 300 addon folders, 32 KiB per `.toc`, 2 MiB of `.toc` in total and 4000 SavedVariables file probes. Per addon it reads only `Title`, `Version`, `Author`, `Interface`, `SavedVariables` and `SavedVariablesPerCharacter` from the `.toc`, and stats (size and last write, never content) the matching files under `WTF/Account/*/SavedVariables` and `WTF/Account/*/*/*/SavedVariables`. Account folders are reported as `Account 1`, `Account 2` in sorted order; realm and character folder names, absolute paths and text that looks like a path are never reported. The app sanitizes the report again and judges it against `Addons:TargetInterface` (default 16001) in `appsettings.json`. Which `.toc` file the game client prefers for Forever builds is unverified, so `_Camelot`, `-Camelot`, `_Forever` and plain names are tried in order.

## Remote design (not enabled)

A future self-hosted mode should authenticate the user and register a device with an expiring, one-use invite bound to a workspace. It should mint short-lived scoped upload rights (separate from download), store refresh credentials in the OS credential store, enforce TLS and expected host/origin, reject cross-workspace requests, support rotation/revocation, and rate-limit uploads. Local paths stay local; send only consented source data and allow users to unlink safely. Retries keep stable batch IDs. Do not expose Chronicle or its administration surfaces. Remote mode requires a separate tenancy, security and erasure review before enabling it.
