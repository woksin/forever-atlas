# Forever Atlas Connector (M1)

The optional `ForeverAtlas.Connector` console app targets .NET 11. Start the app in local mode and select a workspace in `/welcome`; it shows the workspace ID. The companion never links to game memory, calls game APIs, logs into a game account, forces a reload, or uploads files off the local machine. Log out or reload manually to flush SavedVariables. The game reads generated caches on login or `/reload`, not while the Connector is replacing them.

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

   `appUrl` must be the actual loopback listener (`127.0.0.1` or `[::1]`), not a hostname. Use explicit, absolute roots and relative account paths. Only the two listed addon filenames are accepted in `sources`; use `auctionatorSources` for Auctionator. Backups are not automatically watched. `discover` also lists `Syndicator.lua` and `BagSync.lua` and the installed versions of those addons so the files are easy to find, but the connector never reads or sends them: the [Syndicator import](syndicator.md) and the [BagSync import](bagsync.md) need the character choices made in the app, so they are not sync sources and `sources` rejects them. File content is capped at 16 MiB. Treat explicitly configured directories as trusted against concurrent manipulation by another local process. The connector rejects links/reparse points and does not honor proxies, redirects or remote URLs. Prefer a single authoritative addon per character; same names in different sources are not automatically joined.
3. Run `import --dry-run 1` (substitute a 1-based source number, or omit it if exactly one source is configured) to invoke the app's existing preview without recording an import or cursor. Output is a summary; use the app to review individual characters. Then run `sync` to opt in to automatic updates from exactly the configured sources. Sync pauses an unrecognized same-name conflict until a user reviews and confirms the correct source in the app. Ctrl+C stops sync. Restart after configuration edits; character sources are rescanned on startup.
4. `status` reports local source availability and the last successful sync seen in the cursor. If nothing imports, run `doctor` for the checks below. `export-diagnostics` prints aggregate JSON only, with no paths, names, IDs, URLs, timestamps, raw content or exceptions. No telemetry is sent. Settings shows the last recorded import and last recorded connector import; duplicate snapshots already imported manually update the local cursor, not the app's import history.

Character sync uses a per-source file watcher, debounce, two bounded reads with a hash stability check, retry backoff, and a one-minute reconciliation scan. A cursor beside the configuration stores scoped hashes and timestamps, not raw content; it advances only after an accepted import or a confirmed duplicate. The existing app batch key protects retries if the process stops before saving its cursor. Back up or remove connector configuration and cursors separately from the server data. Stop sync before unlinking a source or deleting a workspace.

## Pair for workspace erasure cleanup

On direct loopback, open **Settings → Workspace data → Connector erasure cleanup** for the workspace. Create a key, put it in the private `connector.json` as `erasureCleanupCredential`, and restart `sync`. Keep that file readable and writable only by your OS user; do not share it or include it in support bundles. The key is only for erasure cleanup; ordinary imports do not use it. Creating another key replaces the old one for that workspace. Revoke the key here if it is lost or exposed. If the workspace was already deleted and its cleanup is pending, use the equivalent controls in its erasure dialog. When retrying a receipt, update just the key in the private config; keep the receipt and existing workspace binding.

Cleanup refusals leave the app's cleanup step pending; after updating the key, restart `sync` to retry. After accepting a receipt, the app revokes the key and the Connector clears it from its config. The app's erasure status is authoritative if the Connector lost the reply. See [ADR 0280](../adr/0280-workspace-erasure.md#connector-cleanup-authentication-b-491) for the supported boundary and residual copies.

## Diagnose missing or old imports (B-356, B-357)

Run the Connector with `doctor` (or `--config <absolute-config> doctor`). It checks local pairing configuration, not whether the app is reachable. For each configured character or Auctionator source, it shows the last successful Connector activity from the local cursor, reports missing WTF, account or SavedVariables folders/files, and checks for unreadable, locked, empty or oversized files. The read-access check cannot detect every kind of advisory lock. It also looks for a realm folder directly under the account using a bounded scan; the absence of one is advisory because the watched files are account-level. Follow the suggested next step, such as using `discover`, checking permissions, logging out or previewing a readable file. The command returns `1` for a pairing, cursor or file problem or if no sources are configured; realm and freshness hints do not fail the check.

If a SavedVariables file is older than the account's `config-cache.wtf`, `doctor` calls that out as a clue of more recent play, not a measured play time. It can also flag a file that predates a matching running Windows WoW process. No marker means play time may be unknown; copied files, renamed clients and modified timestamps can make either signal misleading.

Keep `sync` running and log out or use `/reload` to save changes. `sync` can show a hint after a watched file has remained unchanged for at least a minute. A cheap local process-name check on Windows can suggest that WoW is open. Where that signal is unavailable, the hint compares the file time with its last successful Connector activity and does not claim WoW is running. The watcher handles the next write as usual: an import still needs stable, supported, changed data. Settings and Data coverage give the same next step without showing live game or file status.

`doctor` only reads game-file metadata (including trying to open the file for read access), does not modify game files, and makes no network calls. Its console output uses source numbers or the configured Auctionator mapping name, not full paths or raw exceptions. `export-diagnostics` remains aggregate-only and does not include these hints.

## Run in the background (B-514)

Use the published **ForeverAtlas.Connector** executable with its default, private `connector.json`. Configure sources and check them with `doctor` before enabling login startup.

| Command | Effect |
| --- | --- |
| `watch` | Runs the same file watcher and cache refresh as `sync`, with Pause support. When started manually, it runs in that terminal until Ctrl+C. |
| `login enable` | Registers `watch` for the next user login; does not start it now. Windows uses a per-user Startup script (requires Windows Script Host); macOS uses a LaunchAgent; Linux uses the desktop session's XDG Autostart directory. No terminal is opened by the registered login item. |
| `pause` / `resume` | Suspend or permit automatic imports and cache refreshes for this configuration. An operation already underway may finish. Pause survives restarts. Resume does not start a stopped watcher. Explicit `sync` is not affected. |
| `login disable` | Removes this Connector's registration for future logins. Use `pause` to suspend an already-running watcher immediately and sign out to end that session. |
| `doctor` / `status` | Show Pause and login-registration state and the last successful activity per file. Doctor also shows the result of its local checks and flags files that may still need you to log out of WoW or use `/reload`. Neither command asserts that the watcher is running. |

Registration is opt-in and only for the default configuration. Keep the whole published Connector folder in a permanent location that other users cannot modify; disable and re-enable login startup if you move it. The executable, private configuration and registration paths must be local and protected against writes by other users. Linked, shared-writable and unverifiable paths are rejected. Registration contains only the executable path and `watch`, not pairing keys, workspace IDs or configuration contents. A disabled OS login item or an unavailable XDG desktop session can still prevent startup.

The app must be running locally for sync. Background `watch` waits and retries when the local app is temporarily unavailable and does not sync until it can check for workspace erasure. Pause does not block erasure cleanup. Restart the watcher after changing its configuration. No Connector command starts, stops, reloads or interacts with the game.

**Settings → Sources** shows a quiet, inline notice for the latest recorded non-demo Connector import. The notice does not use sounds, browser or OS notifications, or a toast at any time, including during quiet hours. It is not a liveness indicator; a duplicate already recorded in the app need not produce a new notice. Use local `doctor` for per-file details and `pause`/`resume` for control. There is no native tray or menu-bar icon.

## Watch Auctionator scans (B-311)

Auctionator is a separate opt-in source for market asks only. In the app's **Market → Sources** preview, check the exact realm and faction key. Add a section like this to the private `connector.json`:

```json
{
  "auctionatorSources": [
    {
      "name": "my-scan",
      "root": 0,
      "install": "_forever_",
      "account": "SAMPLE",
      "realmFactionKey": "Example Alliance",
      "region": "EU",
      "ruleset": "Forever",
      "house": "Alliance"
    }
  ]
}
```

`root` is a zero-based index into `wowRoots`. Omit `install` if that root already contains `WTF`. `account` is one folder name under `WTF/Account`; the Connector reads only its `SavedVariables/Auctionator.lua`, not a backup or per-character file. Each mapping needs a unique `name` (1–40 letters, digits, hyphens or underscores) and all market fields. The key must match a readable key in the file exactly. Nothing is inferred from the key or folder names. With only Auctionator configured, `sources` can be empty. Pair with an existing non-demo workspace.

- `auctionator --dry-run my-scan` reads the current file and asks the local app what would be imported. It reports the mapped scope and item, skipped and rejected counts without recording prices, coverage or a cursor. The app must be online.
- `auctionator --shopping-lists my-scan` reads the same configured file and prints a **private** Auctionator list export. Paste it in **Market → Wanted → Import shopping lists** to preview and confirm items. This does not send content to the app or run as part of sync. Do not share the output. You can also choose `Auctionator.lua` directly in that panel. See [ADR 0342](../decisions/0342-auctionator-shopping-list-import.md).
- Start `sync` before logging out or reloading in game. An existing Auctionator file is not sent on startup. After a change, the Connector waits for at least 650 ms of quiet, bounds the read at 16 MiB, checks that the snapshot is stable and skips content matching the last accepted hash for that path, pairing and mapping. Use manual import for a scan already on disk if you do not plan another game write. The Connector never forces the game to save and does not know which process wrote the file.
- `status` shows whether each named source file is available and when its cursor last advanced. **Settings → Data coverage** shows the last paired Connector import that stored usable asks; this is not the age of the prices.

Automatic and manual imports use the same [unverified Auctionator layout](auctionator-scan.md). The Connector cannot read unknown variants or import sales. Local cursor deduplication does not protect a retry if the app accepted the import but the Connector stopped before saving the cursor.

## Own boss-mod statistics

Boss-mod stats are opt-in. Import the character into a non-demo Atlas workspace first. `discover` lists only the candidate `DBM-StatsDB.lua` and `BigWigs.lua` files under character SavedVariables directories for this adapter. Confirm the file belongs to your character, then add a mapping to the private Connector configuration using the character ID from the Atlas character detail URL:

```json
{
  "bossStatsSources": [
    { "root": 0, "path": "_forever_/WTF/Account/SAMPLE/ExampleRealm/ExampleCharacter/SavedVariables/DBM-StatsDB.lua", "characterId": "22222222-2222-4222-8222-222222222222" }
  ]
}
```

`root` is a zero-based `wowRoots` index. Use one unique file per character and source addon; no account-wide files, backups or links. Restart `sync` after changing the configuration. Sync can read an existing stable file at startup or observe later writes; it cannot make the game save. `status` and `doctor` report the source ordinal and sync state without sharing the mapping. Open **Agenda** by the lockout matrix or the character page by **Own raid attendance** to see the addon, file age and any observed statistics. A refused layout does not overwrite a previous snapshot. Only the normalized statistics are sent to the paired local app; no file content or source paths are sent.

The [candidate layouts and limits](../decisions/0334-own-boss-attempt-statistics.md) are unverified until consented own-character samples are available. If the addon does not save per-character stats in the pinned layout, Atlas cannot import them.

## Own Details! performance history

This source is opt-in. Import your character into a non-demo Atlas workspace first. Use `discover` to locate the exact per-character `Details.lua`, confirm the file belongs to your character, and map it to the character ID from the Atlas character detail URL in your private Connector configuration:

```json
{
  "detailsSources": [
    { "root": 0, "path": "_forever_/WTF/Account/SAMPLE/ExampleRealm/ExampleCharacter/SavedVariables/Details.lua", "characterId": "22222222-2222-4222-8222-222222222222" }
  ]
}
```

`root` is a zero-based `wowRoots` index. Use one unique file per character. This source does not read account-wide `Details.lua`, `Details_DataStorage.lua`, backups or links. Restart `sync` after editing the configuration. `sync` reads stable files only; Details! needs to save its segment history on logout or reload. `status` and `doctor` show a source ordinal, not the mapped character or path. `doctor` flags files above 8 MiB. An oversized or unreadable layout does not replace retained observations.

Open the character page near **Own boss attempts** for the per-encounter trend, sample size and age of the latest contributing file. Other players' rows are discarded locally before import. Available gear, talent and own consumable observations provide context, not an estimate of the effect of changing equipment or spec. The [candidate layout and limits](../decisions/0341-own-details-performance-history.md) are unverified until consented samples are available.

## Compare add-ons across characters

Use the same approved `addonsInstall` as the compatibility scan. Map each file in that install to its character ID from Atlas, using paths relative to the install:

```json
{
  "addonLoadoutSources": [
    { "path": "WTF/Account/EXAMPLE/Realm/Character/AddOns.txt", "characterId": "00000000-0000-4000-8000-000000000001" }
  ]
}
```

After the game saves its settings, run `Connector addons --send-loadout` and open Settings → Data coverage. Each submission replaces the last scan for that workspace, so include all the characters you want to compare (up to 16). The scan sends the mapped IDs, add-on names, states, TOC versions, file times and skipped-line counts, not paths or source text. It does not change any game files. A missing, unreadable or over-limit character list is shown as unavailable. The Forever add-on list format is unverified.

## Compare key bindings and client settings

Under the approved `addonsInstall`, put one entry in `characterSettingSources` per Atlas character (up to 16). Each entry pairs `characterId` with a relative `path` such as `WTF/Account/EXAMPLE/Realm/Character`. After logging out of the game, run `Connector settings --send-drift` and open Settings → Data coverage. The scan replaces the workspace's last reading. Assign the Main role to one or more characters, then select the alt and main to compare. **Copy as text** gives you a private list for making changes by hand in game.

Only `bindings-cache.wtf` and `config-cache.wtf` from those character directories are read. Account-level files, symbolic links, reparse points and multiply linked files are not read. Each file is limited to 32 KiB and 1,024 lines; a missing, unreadable or over-limit file is unavailable, not empty. Binding lines must be `bind` followed by a supported key (including modifiers, up to 32 characters) and an action identifier (ASCII uppercase letters, digits and underscores, up to 64 characters). The complete Classic cvar allow-list is `cameraDistanceMaxZoomFactor`, `cameraYawMoveSpeed`, `cameraPitchMoveSpeed`, `uiScale`, `useUiScale`, `chatStyle`, `showTimestamps`, `nameplateShowFriends`, `nameplateShowEnemies`, and `nameplateMotion`. Values must also match the cvar's bounded numeric, toggle, chat style or timestamp format. Unrecognised or malformed lines contribute only to a skipped count. The report sends no paths, account folder names or raw lines, and the Connector never writes to the game. Forever file names and contents unverified.

## Back up your macro library

Use the approved `addonsInstall` and map each source explicitly in the private `connector.json`. Under `macroAccountSources`, use a unique, randomly generated `sourceId` for each account and keep it stable between scans. Under `macroCharacterSources`, use the character ID from Atlas in the configured workspace:

```json
{
  "macroAccountSources": [
    { "path": "WTF/Account/EXAMPLE", "sourceId": "4cfef7a2-8ba3-4065-9962-b0400f6cbcb0" }
  ],
  "macroCharacterSources": [
    { "path": "WTF/Account/EXAMPLE/Realm/Character", "characterId": "00000000-0000-4000-8000-000000000001" }
  ]
}
```

Log out so the game can save, then run `Connector macros --send-library` and open **Settings → Data coverage → Macro library**. The Connector only reads `macros-cache.txt` in those directories, not other account files or SavedVariables. It refuses links and accepts no more than 16 sources per workspace. Each cache is limited to 64 KiB, 1,024 lines and 128 macros, with at most 8,192 characters of parsed text in total. It accepts UTF-8 `MACRO <id> "<name>" <icon>` blocks with an `END` line, strips control characters from fields and keeps the body as text. **Forever's macro cache format is unverified.** A missing, unsupported or over-limit cache is **unreadable**, not an empty library.

Only the mapped source IDs, status, parsed macros and available file metadata (last modified time and SHA-256) are sent. Private workspace exports and backups keep the last ten readings per source, recording a new reading only when the hash changes or becomes available or unavailable. The underlying workspace event log keeps the observations until workspace data is erased. New-workspace import restores them; merging does not. The library compares the two latest versions only when both are readable. Select a macro to read or copy it as plain text. Macro text can contain anything you typed in the game, so keep the workspace and its backups private. Atlas never runs or edits macros or writes them back to the client.

## Index screenshots for Recap

Use the approved `addonsInstall` client folder. `Connector screenshots --send` lists its direct `Screenshots` directory and replaces the previous listing for the configured workspace. It sends up to 2,000 of the newest `.jpg`, `.jpeg`, `.tga`, and `.png` names (at most 255 characters), their last-modified times, and the count of entries skipped. It does not follow symlinks or reparse points, open images, copy files, or send full paths. If the directory is missing or unsafe, the scan fails without replacing the listing. Forever folder and naming unverified.

On the local app's Recap page, the index displays these times in the selected time zone. It suggests the nearest play session, instance run, timestamped boss encounter observation, or journal entry. The window defaults to 30 minutes and is adjustable on that browser. Untimed DBM/BigWigs aggregate statistics aren't used for matching. The listing is not in workspace exports or backups; run the scan again to restore it.

## Send advice to the game for one character

With the app running, one command fetches fresh advice and writes it to the addon:

```text
Connector play Aster
```

The character page in the app shows the command for that character under **Send to game**, with a copy button. It uses the program's full file name, `ForeverAtlas.Connector`.

It writes goals, restock and drop targets, tooltip prices, farm pace and level splits. No JSON exports, input roots or scopes are needed. You need a paired non-demo workspace, `addonDirectory`, and your `ForeverAtlas.lua` among the configured `sources`. Import that file once first, so the app knows the character.

- The Connector prints one line per file: written, unchanged, or not written with the reason. One failure does not stop the others. An old file stays in place when its replacement fails.
- Upper and lower case do not matter in the name. If several characters share a name, nothing is written and they are listed with a code, such as `Aster#3f9a1c`. Use that name in the command or in `playCharacter`; the code always means the same character. Put quotes around it in shells that treat `#` as a comment.
- **Each file holds one character.** Playing another character replaces the advice of the previous one. Run the command again when you switch.
- Log in or type `/reload` afterwards. The addon does not poll the files, and the advice expires as usual.
- The exit code is 0 when all five files are written or unchanged, otherwise 1.

To keep the files fresh while `sync` or `watch` runs, add the character to `connector.json` and restart it:

```json
{
  "cacheRefreshMinutes": 10,
  "playCharacter": "Aster"
}
```

This is off by default. It runs at startup and every `cacheRefreshMinutes`, not after each import. The five caches may then not also be in `cacheRefreshInputs`, because two sources would overwrite each other. Erasing the paired workspace clears the setting.

If two characters are confirmed as the same one in the app, the app only accepts the one it saw last. Import the latest addon data if it refuses. The other caches still use the exports below. This command has not been tried with a live Forever client.

## Refresh generated caches during sync

Cache refresh is off by default. Export JSON from the app as usual, then save each export to a trusted local directory. Set `addonDirectory` and each cache's usual input root and scope (where required). Add the relative export path under that cache's input root to `cacheRefreshInputs` in `connector.json`:

```json
{
  "cacheRefreshMinutes": 10,
  "cacheRefreshInputs": {
    "recommendations": "recommendations.json",
    "route": "forever-atlas-route.json"
  }
}
```

The cache names are `agenda`, `also-on`, `goals`, `level-splits`, `mail`, `raidprep`, `recommendations`, `route`, `sell`, `sell-hints`, `shopping`, `targets`, and `tooltip-prices`. Omit a name or set it to `null` to skip that cache. `cacheRefreshMinutes` defaults to 10 and must be a whole number of at least 1. Restart `sync` after changing the configuration. At startup, after each accepted import, and on the interval when idle, `sync` confirms the paired workspace is non-demo and passes the selected files to the same writers used by `write-*`. Each writer still requires its configured scope, size limits and a current export. An unavailable app or workspace skips cache refresh. A missing, expired or refused export leaves the previous cache in place and does not stop the other writers or imports.

`cacheRefreshInputs` copies current exports; it does not request new exports, change their expiry, or automate anything in game. Export again to update stale or changed plans. If the rendered bytes match the installed cache, no file is replaced. `status` and `doctor` show the last recorded replacement for every cache (including standalone writes) for this configuration and addon directory. An unchanged or failed refresh does not advance that time. The standalone commands still work offline. Use `/reload` or log in to pick up changes; the addon does not poll the files.

## Generated recommendations

`write-recommendations --from <relative-json>` writes a cache once without running sync. Set `recommendationsInputRoot` to an absolute input directory and `addonDirectory` to the installed `ForeverAtlas` directory. The addon TOC must already declare `Generated/Recommendations.lua`. Set `recommendationsScope` in config to the exact intended `scope` object. Input is schema 1 JSON: `schema`, integer Unix `generatedAt` and `expiresAt` (future, within seven days of generation), `scope` (`workspaceId`, `accountAlias`, `characterKey`, `market`, `build`), and `items` (up to 200 entries, each with `itemId`, `title`, optional `note`, `copper` and `reasonCode`). The renderer emits one fixed table assignment with quoted Lua byte literals and atomic replacement, never functions, bytecode or commands. It writes no other addon files. This is an offline writer, not a recommendation generator or delivery acknowledgement. After writing, reload manually and open **Today** (`/fatlas`) on the intended account and character. The addon shows [cached item recommendations](addon-generated-data-v1.md#connector-item-recommendations) only when the local account token, current character key, live build and time match. It does not treat these rows as guide steps or tooltip prices. The write–reload–display flow has not been verified in a live Forever client.

## In-game level splits

On the private local app session, POST `workspaceId`, `characterId` (an imported roster character), and their exact SavedVariables `characterKey` to `/api/addon/level-splits/export` to download `level-splits.json`. The scope identifies the target login and build; keep the file private. The split rows contain only the level and best seconds from the workspace’s retained Splits evidence.

Set `levelSplitsInputRoot` to the trusted absolute export directory and `levelSplitsScope` to the exact exported `scope` (`market` is `level-splits`). Configure `wowRoots` and `addonDirectory` as for recommendations. Run `write-level-splits --from level-splits.json` or add `"level-splits": "level-splits.json"` to `cacheRefreshInputs`. Log in or `/reload` to pick up the cache; a new TOC entry may require a client restart. The cache expires after one day. The local level-up line still works without a matching cache when played time has been observed during this session. Turn it off in the addon's settings.

## Cached agenda

`write-agenda --from <relative-json>` writes a separate `Generated/Agenda.lua` using the same guarded offline writer. The [Agenda v1/v2 contract and setup](addon-agenda-v1.md) describe the data, `agendaInputRoot` and `agendaScope`, and the manual handoff to the addon.

## Cached sell hints

In the app's **Sell Advisor**, use **Addon sell hints** to download `sell-hints.json` for a character imported from Forever Atlas SavedVariables. Keep the export private. Configure `wowRoots` and the installed `addonDirectory` as for item recommendations. Set `sellHintsInputRoot` to the trusted absolute directory containing the export and `sellHintsScope` to the exact export scope. The scope must exactly match the export's `scope`: `workspaceId` (also the configured workspace), `accountAlias`, `characterKey`, `market` (`sell-hints`), and `build`.

Use `write-sell-hints --from sell-hints.json` or [opt in to sync refresh](#refresh-generated-caches-during-sync) with `"sell-hints": "sell-hints.json"` in `cacheRefreshInputs`. Sync copies the selected export; it does not create a new one or extend its lifetime. Login or `/reload` manually to see the hints in the **Sell** tab and item tooltips. See the [cache format and unknown rules](addon-generated-data-v1.md#sell-hints-cache).

## Cached alt holdings

In **Inventory → Observation state**, use **Also on tooltip cache** to download `also-on.json`. Select the character whose tooltips should show observations from their other characters, and supply that character's local addon key. Keep the file private: it contains account and character identifiers, character names and holdings.

Configure `wowRoots` and `addonDirectory` as for item recommendations. Set `alsoOnInputRoot` to the trusted absolute folder containing the export. Set `alsoOnScope` to the exact exported `scope`: `workspaceId` (also the configured workspace), `accountAlias`, `characterKey`, `market` (`also-on`) and `build`.

Use `write-also-on --from also-on.json` or [opt in to sync refresh](#refresh-generated-caches-during-sync) with `"also-on": "also-on.json"` in `cacheRefreshInputs`. Sync copies the file; it does not request new observations or extend the cache's life. Log in on the selected character or manually `/reload` to see the tooltip. An updated TOC can require a full client restart. See the [cache format and visibility rules](addon-generated-data-v1.md#alt-holdings-cache).

## Cached market price tooltips

In **Inventory → Observation state**, select **Market price tooltip cache**. Choose a character imported from the addon with a known market and enter their local character key. If the character’s region, ruleset or faction is unknown, map it in the import screen first; the export does not guess a market. Keep `tooltip-prices.json` private: the scope identifies your addon login, and the item list reflects tracked and held items.

Configure `wowRoots` and `addonDirectory` as for recommendations. Set `tooltipPricesInputRoot` to the trusted absolute export directory and copy the exact exported `scope` to `tooltipPricesScope`. The `market` field is the character's canonical market key, not the cache name. Run `write-tooltip-prices --from tooltip-prices.json` or opt in to refresh with `"tooltip-prices": "tooltip-prices.json"` in `cacheRefreshInputs`. Log in on the selected character or manually `/reload`. A new TOC entry may require a full client restart. The **Cached market price with age and source** toggle is in the addon tooltip settings. As with the other market tooltip module, the line defers when Auctionator is loaded. See [ADR 0302](../decisions/0302-addon-tooltip-prices.md).

## Cached waypoint route

`write-route --from <relative-json>` writes `Generated/Route.lua` once with the guarded offline writer. Set `routeInputRoot` to an absolute input directory and match `workspaceId` to the app export. See the [Route contract](addon-route-v1.md) for limits, setup and the manual TomTom handoff.

## Cached restock and drop targets

Use **Send to addon** on Restock or Drop attempts, then `write-targets --from targets.json`. Set `targetsInputRoot` to the approved absolute input directory and `targetsScope` to the exact exported scope. The guarded writer checks the workspace, account, character, build and 24-hour lifetime and replaces only `Generated/Targets.lua`. Reload manually to see the cache status and item tooltip lines. See the [Targets contract](addon-targets-v1.md) for limits and what the counts mean.

Use `write-goals --from goals.json` with the [Goals export](addon-goals-v1.md). Set `goalsInputRoot` to the approved absolute input directory and `goalsScope` to the exact exported scope. The guarded writer replaces only `Generated/Goals.lua`. Reload manually and open **Goals** to read the current character's cached goals and workspace-wide goals.

## Cached mail plan

`write-mail --from <relative-json>` writes only `Generated/Mail.lua` with the guarded offline writer. Set `mailInputRoot` to an approved absolute input directory and `mailScope` to the exact scoped export for the configured workspace. The [mail plan contract](addon-mail-v1.md) describes setup, limits, and the manual mailbox handoff. The writer accepts schema 1 and schema 2; schema 2 adds keep, reserve, plan-need and outgoing-mail details. Keep the file private: it contains character names and may contain plan names and reserve earmarks.

## Addon compatibility report (B-312, B-432)

`addons` prints, and `addons --send` posts to the app, a bounded report of the addons installed under the user-approved install folder. Configure `addonsInstall` as `{ "root": 0, "path": "_forever_" }` (a relative folder below one of `wowRoots`; an empty path is the root itself). The scan uses the same confinement as other file access: no symlinks or reparse points, no traversal, at most 300 addon folders, 32 KiB per `.toc`, 2 MiB of `.toc` in total and 4000 SavedVariables file probes. Per addon it reads only `Title`, `Version`, `Author`, `Interface` (including `Interface-Camelot`), `Dependencies`/`RequiredDeps`, `OptionalDeps`, `SavedVariables` and `SavedVariablesPerCharacter` from the `.toc`, and stats (size and last write, never content) the matching files under `WTF/Account/*/SavedVariables` and `WTF/Account/*/*/*/SavedVariables`. Account folders are reported as `Account 1`, `Account 2` in sorted order; realm and character folder names, absolute paths and text that looks like a path are never reported. Schema 2 also carries the newest local file modification from a bounded metadata-only walk. The app accepts v1 and v2, sanitizes the report again, and shows declared dependencies and the dated client-probe comparison separately from `Addons:TargetInterface` (default 16001) in `appsettings.json`. Schema 1 has no dependency or addon modification evidence. See [ADR 0220](../decisions/0220-addon-dependency-review-and-backup-card.md). Which `.toc` file the game client prefers for Forever builds is unverified, so `_Camelot`, `-Camelot`, `_Forever` and plain names are tried in order.

### Forever Atlas install check (B-451)

With `addonsInstall` set, `doctor` shows localized fix-it steps without sending anything. `addons --send` includes the issue codes in the paired workspace’s inventory report; find them in onboarding, Data coverage and a newly exported support bundle. Re-run the scan after applying a fix. The check looks for the fixed `ForeverAtlas` folder and TOC in the selected install, named game-flavor folders immediately below an approved root, and misplaced copies under up to 16 account folders in each checked install. A normal SavedVariables file in each of several accounts is not a duplicate addon installation. Only a correctly placed TOC without `ForeverAtlas.lua` in the checked account-level SavedVariables gets the first-logout hint. An incomplete scan is not proof of absence, and a file on disk is not proof that the addon loaded. The check never opens SavedVariables or moves, copies or deletes game files.

## Back up and restore addon settings

For the before-update card, run the Connector with `backup-card` using the configuration for the selected workspace. Paste the private schema 1 JSON into **Settings → Storage** and use **Print** or **Copy as text**. The command checks only configured sources and reads only metadata; it does not create a backup. Keep this output private: unlike an addon compatibility report or support bundle, it includes absolute paths and can reveal account folder names. The card stays in the tab unless you copy or print it. It shows the last workspace export received by this browser, not whether it was saved or whether WTF has already been backed up.

WTF backups are local, independent of sync and app pairing. Use `discover` to identify the install and the exact `WTF/Account` folder name. Create a **private** backup directory outside all configured WoW roots. Use ordinary local directories that only your OS user can change; avoid shared, synced, redirected or aliased directories (including mount or substituted-drive aliases). Add these settings to `connector.json`, replacing the example paths and account folder:

```json
{
  "wowRoots": ["/Applications/World of Warcraft"],
  "wtfBackup": {
    "directory": "/Users/your-user/Private/WoW-Backups",
    "install": { "root": 0, "path": "_forever_" },
    "account": "SAMPLE",
    "keep": 5
  }
}
```

`root` is the zero-based `wowRoots` index; use an empty `path` when the root itself contains `WTF`. The account directory must already exist. A restore is bound to the same configured WoW root, install path and account spelling, not to a workspace ID. Do not edit manifests or remap backups to another install or account. The Connector prints IDs locally and Settings → Backups shows instructions, not a backup listing.

```sh
ForeverAtlas.Connector backup
ForeverAtlas.Connector backup --include-settings
ForeverAtlas.Connector verify <backup-id>
ForeverAtlas.Connector restore <backup-id> --confirm --game-closed
ForeverAtlas.Connector restore <backup-id> --confirm --game-closed --only <AddonName>
```

Replace the angle-bracketed values with the actual ID and, for `--only`, the SavedVariables filename without `.lua`; quote an argument if it contains spaces. Put `--config <absolute-config>` before the subcommand if not using the default config.

- **Backup:** Exit WoW first for a consistent snapshot and to flush settings. The command reads account-level and realm/character-level `SavedVariables/*.lua`. Opt in to `config-cache.wtf` and `AddOns.txt` at the same two levels. It does not write to WTF or include other accounts, game-wide settings, `.lua.bak` or addon installations. Each UTC timestamped ID folder has a size/SHA-256 manifest and numbered payload files in manifest order. The limit is 1,024 files, 32 MiB per file, 128 MiB total and 12,000 scanned directory entries. A backup exceeding a limit fails rather than skipping files.
- **Verify:** Checks every listed payload's size and SHA-256, and rejects unexpected or missing entries. This detects corruption; it does not authenticate the backup. Backups contain unencrypted addon data and relative paths that may include character names. Do not share the directory or restore untrusted or edited files.
- **Restore:** Close the game completely, including Wine/Proton instances, and stop sync or other tools that might change WTF. `--game-closed` is your acknowledgement, not a process check. The Connector checks the entire backup even with `--only`. It then creates and verifies a safety backup of the current versions of files it will replace, prints the safety ID, and replaces files one at a time. It may recreate missing directories and files. It never removes unrelated game files. If interrupted, leave the game closed, fix the cause and use the safety ID with `restore` to recover previous versions. Files that did not exist before the restore have no previous version; a safety restore will not remove them.
- **Retention:** `keep` defaults to 5 (range 1–30), separately for regular and safety backups of the same root/install/account. The fresh backup and a safety backup just restored are both kept, even at `keep: 1`. Retention runs only after successful backup or restore. A failed restore keeps its safety backup. Retention warns and stops on unexpected or inaccessible backup entries; folders with non-backup names are not pruned. An interrupted `.pending-*` folder is not restorable. If you manage backups manually, stop the Connector first.

See [ADR 0129](../decisions/0129-connector-wtf-backup.md) for the safety boundary and remaining limits.

## Remote design (not enabled)

A future self-hosted mode should authenticate the user and register a device with an expiring, one-use invite bound to a workspace. It should mint short-lived scoped upload rights (separate from download), store refresh credentials in the OS credential store, enforce TLS and expected host/origin, reject cross-workspace requests, support rotation/revocation, and rate-limit uploads. Local paths stay local; send only consented source data and allow users to unlink safely. Retries keep stable batch IDs. Do not expose Chronicle or its administration surfaces. Remote mode requires a separate tenancy, security and erasure review before enabling it.
