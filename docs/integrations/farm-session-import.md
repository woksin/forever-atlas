# Import addon farm sessions

The Farming journal can import completed manual sessions from `ForeverAtlas.lua` or saved session history from `LootAppraiserReloaded.lua`. For the Atlas addon, the contract is the schema written by [`Schema.lua`](../../addon/ForeverAtlas/Schema.lua) and [`Sessions.lua`](../../addon/ForeverAtlas/Sessions.lua), not a `farmSessions` export section. [ADR 0035](../decisions/0035-c-pinned-farm-session-imports.md) pins the third-party schemas and explains why Gathering and Kiwi Farm are not importable.

## Preview and confirm Forever Atlas sessions

1. End the session in the addon and let the game write its SavedVariables (log out, reload the UI, or exit). Use the account-level `ForeverAtlas.lua`, not per-character SavedVariables or `AltsForever.lua`.
2. Import account observations using the existing account flow in a real workspace. The session's exact account and character identity must already be indexed in that workspace; a matching display name alone is not enough.
3. Select that workspace, open **Farming → Import addon farm sessions**, and choose `ForeverAtlas.lua`. Preview lists supported completed sessions, shows why any rows were skipped, and flags sessions already in the journal or whose characters aren't in the workspace. Choosing the file does not write any events.
4. Select **Import session** on an eligible row and confirm that session. The server checks the file and workspace again. The live journal shows the accepted session without a page reload. To import another session, confirm its row separately. If you switched workspaces or imported missing account observations, select the file again in the target workspace.

## Preview and confirm LootAppraiser Reloaded sessions

1. In LootAppraiser Reloaded, start a new session to finish the current one and save it to history. Then let the game write the account-level `LootAppraiserReloaded.lua` file. Avoid importing an interim manual save: the pinned addon writes both saves in the same format, with no completion marker. Atlas cannot distinguish them.
2. In a real workspace, open **Farming → Import addon farm sessions** and choose that file. The preview labels the addon, reported player, timings and any supported estimate. A reported player name is not linked to an Atlas character.
3. Confirm one session at a time. The live journal labels the imported source. Open the session's details for the addon-reported estimate and its rate per active hour, when available; neither is recorded as cash or Atlas loot valuation. If the addon saves the same session again, Atlas keeps the first imported observation.

## API handoff

The panel uses the Arc-generated proxies for `PreviewAddonFarmSessions` (`POST /api/farming/sessions/previewing-addon`) and `ImportAddonFarmSession` (`POST /api/farming/sessions/importing-addon`). Preview sends `workspaceId` and `content` (the UTF-8 Lua file as a JSON string), returning `sessions` and `warnings`. A row gives its `sessionId`, `report`, `characterInWorkspace`, and `alreadyImported`. Import resubmits `workspaceId` and `content` plus the selected `sessionId`. Preview is advisory, not authorization to write. The existing `SessionsInWorkspace` observable is the source of journal updates.

The identity is derived from the workspace, addon source and stable row identifiers. Atlas uses exact `accountToken`, `deviceId` and session `id` for its own addon; LootAppraiser Reloaded uses exact `player`, `id` and `startTime`. File order, file path and changes to a saved row's estimate do not affect identity. Reimport is a no-op; Chronicle's protected session read guards against concurrent double appends. If a concurrent write is refused, preview again before retrying. Reimport does not apply edits or undo facts that have since been recorded in Farming.

## Supported SavedVariables data

The same bounded literal parser as account import reads the file (up to 16 MiB of UTF-8, maximum depth 32); it never executes Lua. The importer reads these fields from `ForeverAtlasDB`:

| Field | Supported data |
| --- | --- |
| `schema` | Integer `1`. No new schema or migration for older v1 files. |
| `accountToken`, `deviceId` | Nonblank strings, at most 128 characters. |
| `characters` | Table keyed by exact, nonblank character key, with 1–200 character tables. Only the matched character's `name` (a nonblank string up to 128 characters) is used for display. |
| `sessions` | Optional table of at most 30 completed session tables, indexed by positive integers. Missing or empty history yields an empty preview and never removes journal records. |
| `activeSession` | Ignored with a warning if present, whether running or paused. |

Each completed session uses:

| Field | Supported data and mapping |
| --- | --- |
| `id`, `characterKey` | Required nonblank strings up to 128 characters. `characterKey` must be a key in this file's `characters`. |
| `startedAt`, `endedAt`, `elapsedSeconds` | Integer Unix seconds for start and end, and integer active seconds. Start must be after the Unix epoch. The window must be positive and at most 24 hours; active seconds must be positive and no greater than the window. `runningSince` must be absent or `nil`. The journal records the reported times and derives inactive time from the difference; no pause intervals are reconstructed. |
| `rawCopper` | Optional signed integer net purse movement (within ±9,007,199,254,740,991 copper). Missing is unknown, and zero is an observed zero delta. It is shown separately in the preview and retained in a journal note, **not** recorded as raw gold, sale proceeds or profit. Purchases and other unrelated transfers can affect it. |
| `manualCostCopper` | Optional nonnegative integer copper. A positive amount becomes one `Other` cost; absent or zero writes no cost. The importer applies Farming's existing per-entry bound (10,000,000,000 copper). |
| `loot` | Optional table of up to 64 rows indexed by positive integers, each with a positive `itemId` (32-bit integer) and `quantity` (1–1,000,000). Rows can include optional `sourceKind` for client-confirmed receipts; unrecognized kinds become `unknown`. Rows are unique by item and reported source kind. Rows without a kind are legacy bag gains, not verified drops. The journal uses `Item <id>` labels when an observed name is unavailable. |
| `lootCapture` | Optional `{ partial, unverified }` flags for the guarded client capture. |
| `coinMovements` | Optional v1 purse movement by cause. Only the `loot` bucket may carry a `lootSources` breakdown; it never enters the cash ledger. |
| `lootObserved`, `moneyGap`, `lootGap`, `lootTruncated` | Optional booleans used to explain missing, incomplete or capped observations in preview and journal notes. |
| `note` | Optional string of at most 180 characters, retained with the observation notes. |

Invalid session rows are skipped with warnings. Repeated valid identities in a file are skipped rather than choosing a winner. A malformed history table (for example, string keys or non-table entries) is rejected. Fields from the old proposal, including routes, gross raw gold, cost lists and valuation, are not inferred from this file. The account importer continues to read account observations as before and does not import sessions.

## Limits

- The Farming panel imports one session per confirmation. There is no bulk confirmation, automatic import or connector workflow. For `ForeverAtlas.lua`, characters not indexed in the workspace must first be imported through the existing account flow.
- `AddonTelemetry` sessions have no route, no synthetic items or prices, no automatic sales, and no valuation at end. Synthetic repricing is disabled for them. The journal's recorded net reflects only actual entries, such as the reported manual cost and any later manually recorded sales; it does not include observed purse movement or estimate overall profit.
- Session details estimate the contribution of confirmed receipts and attributed loot coin to yield per hour of total active time. Item estimates use current observed asks (minimum–median when both exist) or dated vendor floors. Unpriced receipts are shown separately; the estimate is not realized cash. Optional evidence is preserved with the existing facts in workspace backups (ADR 0226).
- Real sessions cannot be imported into demo or deleted workspaces. If a workspace already has samples, the journal shows them in a separate table from imported sessions. Samples never fill missing data.
- Retention for `ForeverAtlas.lua` is determined by the addon's 30-session history. Old v1 files that predate session recording cannot reconstruct earlier activity. LootAppraiser Reloaded imports only v2 history (`LALootDB.global.sessions`), bounded to 500 rows; it does not infer sessions from older exports.
