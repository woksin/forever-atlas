# ADR 0188: Show local storage without offering retention

Status: Accepted (read-only part of B-382); amended by [ADR 0361](0361-chronicle-data-in-a-named-volume.md)

## Context

The local install holds Chronicle event databases and a SQLite read-model database. B-010's analytical store and retention path are not implemented here. The connector keeps its WTF backup vault on the game machine; existing status does not make the vault's aggregate count or size available to the app.

## Decision

- Show an installation-wide snapshot in Settings → Storage, not a breakdown by the selected workspace. Read file lengths for the configured local Chronicle cluster, event store and default namespace databases, plus the configured SQLite read-model database. Report only file names and lengths, not directories or connection strings. File lengths exclude sidecars such as WAL files.
- Use a read-only SQLite connection to group the default Chronicle `event-log` by event type and recorded source name, falling back to a non-default source type when present. Do not load event payloads, expose source IDs or infer import providers. The query uses the pinned local Chronicle SQLite layout; missing files or unavailable counts are not zeroes. If the grouped result exceeds the response bound, show it as unavailable rather than incomplete.
- Do not open or mount the connector vault to fill the missing status information. Report backup usage as unavailable.
- Do not offer per-source retention, a dry-run or a prune operation in this slice. Those depend on B-010 and must reuse that path when implemented. The view has no write path and cannot remove any data, including player-entered goals or ledger rows.
- Explain that workspace deletion removes read models and records a tombstone; it does not erase the workspace's immutable Chronicle history in this deployment.

## Consequences

Counts reflect stored events, including demo and tombstoned workspace history, not live rows or eligible prune targets. Recheck the SQLite layout when upgrading Chronicle. A deployment without access to the local files cannot report their usage from this page. The source run is such a deployment: Chronicle's databases are inside its container, so the page lists only the application's own `market.db`, shows event counts as unavailable and ignores any earlier Chronicle files left in the data folder.
