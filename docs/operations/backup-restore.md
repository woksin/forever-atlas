# Back up and restore

These commands are for the local Compose bundle. Run them on a trusted host, from the relevant bundle directory. Allow downtime and schedule exclusive maintenance: nobody should run `up`, change configuration, or access the destination volume during the operation. Keep enough host temporary space for a private copy of the compressed backup and enough destination space for a full copy of the data. Store both the archive and its manifest in encrypted storage, outside the app directory, with a documented retention period and restricted access.

## Back up both databases at once

1. For a restore rehearsal, note a known observed roster entry, import timestamp and one derived read-model value in a test workspace. Do not record real player identifiers in a shared runbook.
2. Run `node scripts/local.mjs backup /private/backups/atlas-before-upgrade.tar.gz`. It stops the app first and Chronicle second, then archives only the allowlisted SQLite files from `/data/state` (see limits below), with neither writer running. Players Met history and the sibling `/data/paired-devices` device registry are not in the backup. This preserves the Chronicle databases, SQLite read-model sink, and any associated journal/WAL files as one offline copy. Do not copy a live database or just a base `.db` file. The script refuses to replace an existing archive and writes a separate `.json` manifest with the version and SHA-256.
3. Keep a separate encrypted copy of the original `.env`, `certs/` (including the Chronicle encryption certificate and any previous encryption certificates), and the same-version release bundle. The script does not copy keys, passwords, game files, or external databases. The encryption certificate and password are needed to recover some Chronicle data. If shutdown timed out or the script failed, investigate before trusting a backup; the script leaves services stopped. Restart with `docker compose up -d --wait` when ready.

The archive does not selectively filter provider records stored in the databases. Do not import restricted provider data into this deployment if its terms forbid backup or retention.

## Copies and workspace erasure

Logical deletion and any future [selective erasure](../adr/0280-workspace-erasure.md) affect the live installation, not existing backups. List the archives, their manifests, mirrors and snapshots, and expire superseded copies under your retention policy. Review downloaded exports, diagnostic bundles, retained logs and Connector WTF backups separately. Do not delete WoW SavedVariables as part of workspace cleanup. If an old archive is required for recovery, restore it into an isolated project and do not return it to service with deleted data or revoked access restored.

To remove residual history from the live installation, first export and verify the workspaces you want to keep. Stop the app, Chronicle and Connector. Verify that the state path is not shared with another installation. Start with an empty local store and import only the retained workspace exports, not an old event-store archive. Once you verify the replacement, remove the old live state and rotate the old copies. This resets **all** workspaces and does not remove copies on other devices. The canonical workspace export is a snapshot of supported data, not a recoverable copy of all history or settings.

## Restore into an isolated project

1. Restore only an archive you created or obtained from an authenticated, trusted backup store. The checksum detects accidental damage; it does not authenticate a modified archive and manifest. Use the exact release that created the backup; never run a newer binary over an unverified restore.
2. Extract a fresh copy of that bundle. Restore its original credentials and certificate material privately. Set a different free `FA_PORT` in that copy's `.env` and choose a **new** Compose project name, for example `export COMPOSE_PROJECT_NAME=atlas-rehearsal`. Verify the context and project are the ones intended. Do not use a project name whose volume already contains data.
3. In the new bundle, run `node scripts/local.mjs restore /private/backups/atlas-before-upgrade.tar.gz`. It checks the manifest, verifies SHA-256 and validates all members of a private copy before creating destination staging, refuses running writers or existing state, then extracts that same copy and moves the completed state into place. If it fails, do not start the project; investigate or retry with a new empty project. It never intentionally overwrites an existing state directory with data.
4. Run `node scripts/local.mjs start` in the new project. Check `/alive`, `/health`, Compose status and Chronicle logs. Open the new loopback port and compare the workspace, known roster entry, import timestamp and derived read model to your notes. Check that erased data or revoked access has not returned before using the copy. Verify a synthetic import end-to-end, then stop and start again and compare values. Healthy probes alone are not a verified restore.
5. After rehearsal, stop the isolated project. Record release, backup hash, verification date and outcome without recording personal data. Keep recovery copies until rollback is no longer needed, then dispose of them according to your retention policy. Do not delete the original volume as part of a rehearsal.

### Archive limits

- Up to 12 flat, regular tar members: `chronicle.db`, `chronicle+ForeverAtlas.db`, and `market.db`, with optional `-journal`, `-wal`, and `-shm` files for each. Both Chronicle databases must be present and nonempty.
- No directories, unexpected or duplicate names, absolute paths, `..` segments, symlinks, hardlinks, special files, sparse files, or tar extensions that can override member fields. An older archive containing other files is refused; do not bypass validation to restore it.
- Up to 4 GiB per member and 8 GiB of combined uncompressed member data. The compressed archive is capped at 8 GiB plus 16 MiB, and the manifest at 4 KiB.

Workspace import is a separate, bounded JSON workflow, not an archive restore. A future Settings action can link here and show backup/restore status and last verified date. It must not copy live SQLite files or trigger restore through the application whose process and data it replaces.
