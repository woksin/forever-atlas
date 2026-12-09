# Getting started

You need three pieces. Only the app is required; the addon feeds it real data, and the Connector automates moving files between them.

| Piece | What it does | Required |
| --- | --- | --- |
| App (web UI + local store) | Shows and plans from your data | Yes |
| Addon `ForeverAtlas` | Records observations into SavedVariables | For real data |
| Connector (`ForeverAtlas.Connector`) | Command-line helper: syncs SavedVariables into the app, writes cached advice back to the addon, backs up WTF settings | Optional |

Status: none of this has been run end to end on a clean machine. Where a step is unverified it says so.

## 1. Install the app

Platforms (from [install](../operations/install.md)):

- Linux x64: the Docker bundle `ForeverAtlas-self-host-linux-x64-<version>.tar.gz` is the single-machine path. Not yet verified on a clean machine.
- Windows x64 and macOS arm64: [self-contained app binaries can be published from source](../operations/self-host.md#build-from-source). These are not installers and need a separate Chronicle setup. Native startup is unverified. Evaluating the Linux bundle with Docker Desktop (Linux containers, WSL2) on Windows is also unverified.
- No public alpha download is listed yet. Check the [GitHub releases](https://github.com/woksin/forever-atlas/releases) for a bundle and its `SHA256SUMS`.

Steps:

1. Download the bundle and `SHA256SUMS` from the official release. Compare `sha256sum <bundle>` with the matching entry before extracting. There is no automatic updater or package signature.
2. Extract into a private directory and follow [single-machine setup](../operations/self-host.md). It needs Docker Engine 28+ with Compose v2, Node.js 24 and OpenSSL 3, and has you create a `.env` and local certificates.
3. Start the stack with `node scripts/local.mjs start`. Open `http://127.0.0.1:8080`, or the port you set in `FA_PORT`. Keep it on loopback; do not forward ports or put it behind a proxy. See [self-hosting](self-hosting.md) for persistence and optional paired LAN access.

Running from source instead (developers): install the .NET 11 SDK, Docker and Node.js 24, then `corepack enable`, `(cd ForeverAtlas && yarn install --immutable)` and `dotnet run --project ForeverAtlas.Composition`. See the [root README](../../README.md).

## 2. Look around with demo data

In **Settings**, choose **Load demo workspace**. It creates a separate workspace with clearly labelled sample characters. Use it to explore before importing anything real. Demo data is excluded from browser notifications and from the real workspace.

## 3. Install the addon

1. Download `ForeverAtlas-<version>.zip` (and check its checksum). There is no CurseForge listing.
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

Connector commands also write cached advice files into the addon (`write-recommendations`, `write-agenda`, `write-shopping`, `write-raidprep`, `write-sell`, `write-route`, `write-targets`, `write-mail`). Always reload manually afterwards. The write-and-reload flow is unverified in a live client.

## Next

- [Feature tour](features.md)
- [Addon guide](addon.md)
- [Privacy](privacy.md)
