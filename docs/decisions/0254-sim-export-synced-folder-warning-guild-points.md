# 0254 — Simulator export, synced-folder warning and guild points

Status: Implemented, unverified (B-442, B-399, B-421). Product decisions: [ADR 0250](0250-product-owner-decisions-batch.md).

## Simulator export

**Progression → Gear** copies either a gear-only WoWSims individual JSON payload (`player.equipment.items`) or one item ID per line. Both use the currently selected character. The panel shows the age of the equipment observation and lists unreadable slots separately from slots observed empty. The optional overlay uses a single planned item per target slot; it leaves conflicting slots out rather than guessing. An enchant ID is included only when captured for the equipped item in that slot. The current equipment observation does not capture gems, so no gem IDs are emitted. The WoWSims format excludes ammo, shirt and tabard; the plain list can include them.

Atlas copies locally. It neither simulates nor sends the data to a simulator. Forever-specific item support depends on the simulator. No events or backup schema changes are needed for this view.

## Work on two computers

The app checks the configured Chronicle and workspace read-model SQLite paths at startup. If either path looks like a Dropbox, OneDrive, iCloud Drive, Google Drive or default Syncthing folder, a dismissible warning links to **Settings → Workspace data**. The check returns only a boolean, not a path, and does not block opening or using the app. Dismissal lasts until the app is reloaded. Folder-name detection is heuristic: custom locations, symlinks and paths hidden behind container mounts may not be recognized.

Export the workspace to JSON before switching computers. Transfer that file, restore it if there is no copy, or preview and merge it into the existing workspace. Export again when switching back. Do not synchronize the live database or its journal. There is no sync service.

## Guild points

Enter DKP, EPGP or priority points on an active character's detail page. `guild-points-recorded` stores the owner, guild, point type, value and the server-assigned time of entry on the workspace stream. These are private, player-entered balances, never additive with gold or other balances. Goals and Raid prep display the latest entry per character, guild and point type while less than 14 days old. Both summaries and history use the server clock. Expired entries appear only in history, marked expired; future-dated entries are also kept out of summaries and marked with a separate label in history. Atlas does not read guild addons or verify balances.

The optional `guildPoints` workspace export field carries history and original timestamps (up to 5,000 entries). Restore remaps character identities. Merge adds distinct history rows without overwriting existing entries and skips rows that cannot be placed. Workspace deletion removes the live book like soft reserves ([ADR 0230](0230-d-soft-reserves-and-trade-chat.md)); existing backups and the underlying event stream are not erased by that projection change. No new MCP tools or catalog changes are needed.

## Verification outstanding

Check generated Arc proxies, clipboard and WoWSims JSON import against the simulator, path detection on supported platforms, and guild-points expiry, portability and deletion with a synthetic workspace.
