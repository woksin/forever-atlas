# Install the developer preview

| Artifact | What it contains | Status |
| --- | --- | --- |
| `ForeverAtlas-self-host-linux-x64-<app-version>.tar.gz` | App and Chronicle Linux amd64 images, Compose file and scripts | Single-machine path; not yet verified on a clean machine. |
| `ForeverAtlas-<addon-version>.zip` | Optional standalone addon, independent version | Developer evaluation only until validated on the actual Forever client. |
| Windows x64 | Self-contained backend publish profile in source | Not a standalone installer: it requires a compatible Chronicle kernel and SQLite sink. For Windows, evaluate the Linux bundle using Docker Desktop in Linux container mode and WSL2; not yet verified. |
| macOS / ARM | No native distribution | Not supported by this bundle. |

## App

1. From the official repository's [Releases](https://github.com/woksin/forever-atlas/releases), download the reviewed alpha bundle and `SHA256SUMS` when available. There is no published download promised by this guide.
2. In the download directory, compare `sha256sum ForeverAtlas-self-host-linux-x64-<app-version>.tar.gz` against its exact entry in `SHA256SUMS` before extraction. On Windows use `Get-FileHash -Algorithm SHA256` on the same file and compare the full hash. Hashes check integrity against the release; get them from the trusted release, not a mirror. There is no automatic updater or separate package signature.
3. Extract the bundle to a private directory (WSL2: use the Linux filesystem). Follow [single-machine setup](self-host.md). The release does not require the .NET SDK, npm, MongoDB or a Blizzard credential.
4. Open `http://localhost:8080` (or your configured loopback port). Start with **Settings → Load demo workspace**. Demo data is synthetic. For a separate real workspace, use the manual SavedVariables preview and review the selected account and data before confirming the import.

## Optional addon

Do not install it as a supported addon until release notes identify a tested client. For authorized developer evaluation only, verify the zip's entry in `SHA256SUMS`, close the game, and extract its top-level `ForeverAtlas` directory into the correct Forever installation's `Interface/AddOns`. Do not touch `WTF` data or replace another addon's directory. See the packaged addon README for in-game usage and how to produce a manual export. File writes are delayed until the client saves its SavedVariables (such as normal logout or reload); this is not live web sync. The companion does not have to run for the addon to work.
