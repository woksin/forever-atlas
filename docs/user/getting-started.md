# Getting started

The shortest path: run the app from source, try the demo workspace, then add the addon. You don't need the game for the first two steps.

| Piece | What it does | Required |
| --- | --- | --- |
| App (web UI + local store) | Shows and plans from your data | Yes |
| Addon `ForeverAtlas` | Records observations into SavedVariables | For real data |
| Connector (`ForeverAtlas.Connector`) | Command-line helper: syncs SavedVariables into the app, writes cached advice back to the addon, backs up WTF settings | Optional |

> Developer preview. CI builds the app and runs its specs, but there is no end-to-end run on a clean machine, and nothing has been verified in a live Forever client.

## 1. Run the app

You need the .NET 11 SDK, Docker (running) and Node.js 24 with Corepack. From the repository root:

```bash
corepack enable
(cd ForeverAtlas && yarn install --immutable && yarn build)
dotnet run --project ForeverAtlas.Composition
```

Open `http://localhost:5000`. Build the frontend first: `dotnet run` does not build it. The terminal also prints a link to the Aspire dashboard with logs and traces.

Your data is in two places: Chronicle's databases are in a Docker volume named after this checkout, and `chronicle-data/` holds the app's own files. Back up both, and avoid `docker volume prune -a`, which can delete the volume. If startup finds an older database, it stops and tells you how to move it; see [earlier data in the source run](../operations/troubleshooting.md#earlier-data-in-the-source-run).

The app host uses the Chronicle development container, so run it on a machine you trust.

Working on the frontend? `yarn dev` in `ForeverAtlas/` serves it with hot reload on port 9000.

To self-host with the Docker bundle instead (Linux x64), see [single-machine setup](../operations/self-host.md) and [self-hosting](self-hosting.md). Check the [GitHub releases](https://github.com/woksin/forever-atlas/releases) for a bundle and compare its checksum before extracting.

## 2. Look around with demo data

Open **Settings** and select **Load demo workspace**. It creates a separate workspace with clearly labelled sample characters. Demo data is kept apart from your real workspace and from browser notifications. Some features, such as the group pages and the readiness card, need a real workspace.

## 3. Install the addon

1. Get `ForeverAtlas-<version>.zip` from a release or from the `ForeverAtlas-addon` artifact of a CI run, and check its checksum. There is no CurseForge listing.
2. Close the game. Extract the `ForeverAtlas/` folder into the Forever client's `Interface/AddOns` so that `Interface/AddOns/ForeverAtlas/ForeverAtlas.toc` exists.
3. Start the client, enable Forever Atlas, and log in on each character you want to observe. Check `/fatlas status`.

**Unverified:** the TOC interface number (`16001`) and the game APIs the addon calls have not been confirmed in a live Forever client. Treat the addon as developer evaluation until release notes name a tested client. See the [addon guide](addon.md).

Open the windows the game needs to expose data: personal bank, mailbox, profession windows, raid information, your own auction listings. Each section the addon cannot read stays unknown or partial.

## 4. Export from the game

1. In game, run `/fatlas export`. It prepares the export and shows instructions; it does not reload.
2. Log out or `/reload` so the client writes the file. The addon does not write the file itself and does not upload it.
3. The file is `WTF/Account/<account>/SavedVariables/ForeverAtlas.lua`.

## 5. First import (manual)

1. In the app, open `/welcome` (the setup wizard) or Settings and choose the SavedVariables file.
2. Review the preview: characters, sections and what will change. Nothing is stored until you confirm.
3. Confirm. Open **Characters** and **Today**.
4. Check **Settings → Setup** (a checklist that says what is done, to do or not applicable) and **Settings → Coverage** (`/settings/coverage`, which characters have which sections, with age).

Re-importing the same generation does nothing. Other addons' files (Alts Forever, Syndicator, BagSync, DataStore, Auctionator, AutoBiographer, GatherMate2 and others) have their own preview-and-confirm import in Settings; each is described in `docs/integrations/`.

## 6. Connector pairing and automatic sync (optional)

The Connector never links to game memory, never logs into your account, never forces a reload and never uploads files off the machine.

1. Select your workspace in `/welcome`. It shows the workspace ID.
2. Run `ForeverAtlas.Connector discover` to list WoW installs and WTF account folders. Do not paste its output into a support request: it shows raw folder names.
3. Create a private `connector.json` in the per-user local application data `ForeverAtlas` folder (or pass `--config <absolute-path>`). It needs `appUrl` (a literal loopback address such as `http://127.0.0.1:5000/`), `workspaceId`, `wowRoots` and `sources` (relative paths to `ForeverAtlas.lua` or `AltsForever.lua`). The full example is in the [Connector guide](../integrations/connector.md).
4. `import --dry-run 1` previews the first source without recording anything. `sync` then watches exactly the configured sources. A same-name conflict pauses until you review it in the app. Ctrl+C stops sync.
5. `status` shows source availability and the last sync; `doctor` checks the configuration shape. Neither proves the app is online.

For Auctionator scans, add a [named market mapping](../integrations/connector.md#watch-auctionator-scans-b-311), dry-run it with `auctionator --dry-run <name>`, then start `sync` before the game writes its SavedVariables. These are asks only from an unverified format. **Settings → Data coverage** shows the last Connector import in the paired workspace.

Connector commands also write cached advice files into the addon (`write-recommendations`, `write-agenda`, `write-shopping`, `write-raidprep`, `write-sell`, `write-route`, `write-targets`, `write-mail`, `write-level-splits` and others listed in the Connector guide). Always reload manually afterwards. The write-and-reload flow is unverified in a live client.

## Next

- [Feature tour](features.md)
- [Addon guide](addon.md)
- [Sharing loot fairly](group-loot.md)
- [Privacy](privacy.md)
