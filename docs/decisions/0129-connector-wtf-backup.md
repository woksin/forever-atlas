# ADR 0129: Keep WTF backups and restores local to the Connector

**Status:** Accepted; build and runtime behaviour not yet verified.

## Context

Players can lose the SavedVariables and addon settings that WoW has written to disk. Workspace backup and import history do not preserve these files. The web app has no local-files access or channel to read the Connector's terminal output. Restore touches game files and must not infer a target from a workspace, discovery, or a backup manifest.

## Decision

- Backup is read-only with respect to WoW. Require one explicit install under `wowRoots`, one existing `WTF/Account/<account>` directory and an existing private backup directory disjoint from all configured WoW roots. Scan only the account and two-level realm/character SavedVariables layouts. `--include-settings` includes `config-cache.wtf` and `AddOns.txt` at those same levels, not at the global WTF level.
- Use `LocalFiles.Confined` and check for symlinks and reparse points, including ancestor components. Reject unsupported path layouts, traversal, Windows short-name aliases on configured or live target paths, and duplicate relative paths using conservative case and Unicode comparisons. The scanner visits at most 12,000 entries. Snapshots are bounded to 1,024 files, 32 MiB per file and 128 MiB total; manifest reads are capped at 4 MiB.
- Write snapshots under a temporary name and publish the timestamped ID directory only after the numbered payloads and schema-1 manifest are complete. Each manifest entry holds an account-relative path, size and SHA-256. The manifest binds the backup to a digest of the configured root, resolved install and account name using their configured spelling. This prevents accidental remapping, not a malicious rewrite of the manifest. Keep both payloads and metadata private; nothing is uploaded or parsed as Lua by the Connector.
- `verify` checks schema, limits, exact payload layout, sizes and hashes. `restore` needs an explicit ID, `--confirm` and `--game-closed`; there is no existing cross-platform game process helper. Verify the whole input before any WTF write. `--only` filters by the `.lua` filename stem at both supported levels; it never restores the optional settings files.
- Before restoring, write and verify a separate safety backup of the existing versions of the selected targets. Recheck each target against that safety backup just before replacing it. Prepare each restored file beside its target and rename it into place. Never delete game files as part of restore, including when recovering from a safety backup.
- Retention considers only backups with valid IDs and manifests for the same scope and kind. It checks the exact expected layout before removing only those files and the empty directory; it does not delete recursively. Always retain the new backup and the safety backup used as an input, even if that temporarily exceeds `keep`. Interrupted restores don't prune safety backups.
- Settings is a static help panel. No workspace data, commands, read models, addon Lua changes or file listing enter the app.

## Consequences and limitations

The game can overwrite the restored settings if left open. The player must close it, stop sync and any other writer, and avoid changing the directories until the command finishes. The private-directory policy and repeated managed path checks follow existing Connector assumptions; they are not race-proof against another process swapping path components or against filesystem aliases such as bind mounts, and are not a filesystem sandbox. Use ordinary local files in the configured directories; managed attribute checks do not identify every kind of Unix special file. The vault lock serializes cooperating backup, verify and restore commands using the same directory only. Backups are not signed, encrypted or intended for restoration to a different root or account.

Restore is atomic per file, not across the WTF tree; an I/O failure or interruption can leave a partial restore and a safety backup. The safety backup cannot remove files created during the attempted restore or recover an absent prior version. File flushes and completed-directory publication do not guarantee crash durability of the directory metadata. The backup scope is a path, not an OS installation or WoW account identifier.

Before release, verify the round trip, limits, link/reparse and manifest rejection, retention, and interrupted-restore recovery using disposable directories on the supported filesystems. See the [Connector setup and recovery instructions](../integrations/connector.md#back-up-and-restore-addon-settings).
