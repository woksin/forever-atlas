# 0270. Own-character transfers and accounting CSV downloads

Status: B-467 implemented, unverified. B-466 blocked on privacy-safe counterparty evidence.

## Context

Ledger sums recorded cash, not movements of money or stock between characters in a workspace. B-412 observes purse changes while a window is open, not completed own-character trades, the parties involved, or which mail message moved cash. Sent-mail capture ([ADR 0132](0132-addon-outgoing-mail.md)) writes the typed recipient to SavedVariables after a successful send, before the app can resolve the workspace roster. It does not identify the sender of a collected message. The linked identity routes live in the app and are not available to those observers. Matching by purse delta, window, or timestamp alone would discard real income or expenses. Saving raw trade and inbox names to bridge the gap would violate [ADR 0256](0256-players-met-opt-in.md).

## Decision

- Keep B-466 open. First verify client evidence of completed transfers (B-007) and decide how to give the addon an explicit, workspace-scoped own-character roster with linked identities. Match a unique character within scope before saving; never write a non-roster name or use the players-met store. The existing sent-mail payload needs a privacy-compatible replacement before it can be reused. Open windows, ambiguous matches and old data without counterparty evidence cannot establish a transfer. Prefer deriving the label from retained evidence; the existing Ledger reconciliation mark remains available for manual correction.
- On Ledger, export all statement cash-flow lines for the active workspace and optional character filter, not just the newest lines shown on screen. Keep non-counted lines with status and an inclusion flag. The reported amount is signed; settled rows have equal cash-range endpoints, while a pending notice carries a reported amount but no settled range. GDKP dates use calendar days rather than a fabricated observation time.
- On Farming, export one row per ended journal session. Keep recorded cash separate from estimated unsold loot. Equal net range endpoints describe the recorded entries, not full session cash coverage; if there are no cash entries the cash fields are blank. Show session end age, first and last cash evidence times (including sales after session end), oldest cash evidence age, and the price table's age and basis when available. No range is invented around the unsold estimate. Do not include ambiguous purse deltas as cash.
- Use a read-only attachment with fixed, locale-independent column names, stable identifiers, UTC dates/times, signed integer copper and four-decimal gold with a `.` separator. Ages are measured at export; unknown and future ages are blank. Use UTF-8, RFC 4180 escaping and CRLF, and prefix formula-like text with an apostrophe before quoting. Typed negative numbers remain numeric. The allowlist omits all names, descriptions, notes and free-text labels. The download actions are available in both English and Norwegian Bokmål.

## Consequences

There are no new events, backup fields, fixtures or Chronicle proxies. The reports use the existing Ledger reconciliation and journal data and are not workspace backups. They buffer a snapshot for the download; peak memory on large workspaces and live browser behavior have not been measured.
