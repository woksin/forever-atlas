# ADR 0334: Own boss attempt statistics from per-character SavedVariables

**Status:** Implemented, unverified (B-534).

## Decision

Keep boss-mod stats separate from raid attendance, lockouts and combat logs. They are saved aggregates, not a chronological attempt log, dated kills, a raid roster or evidence about another player. Show the two sources independently near Agenda's lockout matrix and the character's raid attendance. File age describes the local modification time, not time of play. Missing totals or times are *Not observed*; a stored count of zero is displayed as zero. No fields are inferred from pulls, other characters or other addons.

The owner's desktop Connector must explicitly map one of two exact files under `WTF/Account/<account>/<realm>/<character>/SavedVariables/` to an existing own character in a paired, non-demo workspace. Discovery lists candidate paths without opening them; sync reads no account-wide file for this adapter, does not scan character tables and rejects links, backups and alternate paths. Only configure files for characters you own. The import accepts an active character from that workspace, never creates or relinks a character by name, and records no path, account name, source text or player names. The Connector uses the existing loopback session and origin policy.

## Candidate layout, unverified until consented samples

| File and literal assignment | Keys within the root table | Metrics in the leaf table |
| --- | --- | --- |
| `DBM-StatsDB.lua`, `DBM_StatsDB` | Numeric boss ID → stats | Prefix `normal`, `heroic`, `normal10`, `heroic10`, `normal25`, `heroic25`, `mythic` or `lfr`, followed by `Kills`, `Wipes`, `BestTime` or `LastTime` |
| `BigWigs.lua`, `BigWigsStatsDB` | Numeric instance ID → numeric boss ID → numeric difficulty ID → stats | `kills`, `wipes`, `best`, `last` |

IDs are positive 32-bit integers (literal or canonical decimal string). Counts are nonnegative integers up to one million, and times are finite positive seconds up to 48 hours. A missing or invalid metric is unknown. The adapter ignores unrecognized fields and assignments, and never executes Lua, searches nested tables for alternate layouts or dereferences values. An empty root is a recognized observation without statistics. A different assignment, unreadable payload, populated root with no usable rows, or oversized snapshot does not replace the last observation. The candidate contract must be checked against consented own-character files before describing any addon version as supported; in particular some clients may only save account-wide stats, which this adapter intentionally refuses.

## Cost and storage

The Connector caps the configuration at 16 distinct sources, each with a 256 KiB stable read. The Lua parser caps depth at eight, string tokens at 512 bytes and entries at 8,192. At most 128 bosses, eight difficulties per boss and 256 boss/difficulty rows fit in a snapshot. The app caps the normalized request at 96 KiB before JSON binding and enforces the row limits again. The projection keeps one snapshot per addon per character. The local cursor skips unchanged snapshots; the command ignores older and identical observations. The event log records accepted observations under the owning workspace for replay and erasure, while the original SavedVariables remain the source for reimport. Portable workspace export does not include these re-readable observations. This adds nothing to the in-game addon or its `StorageBudget.lua`.

See [Connector setup](../integrations/connector.md#own-boss-mod-statistics). Build, proxy generation, browser, workspace erasure replay and client layouts have not been verified.
