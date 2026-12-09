# Addon Goals cache v1

The **Goals** tab in Forever Atlas shows a read-only snapshot of open [account goals](../decisions/0143-goal-tree.md) for the current character, including workspace-wide goals. Nothing in this cache changes the goal tree or performs a game action. Progress is as observed by the app, not live.

## Export contract

Send a JSON `POST /api/addon/goals/export` to the local app with `workspaceId`, `characterId` (both GUIDs), and `characterKey` (the exact key under `ForeverAtlasDB.characters` in local SavedVariables, not a character name). Save the response as `goals.json`. The character must be on the non-demo workspace's roster and have a matching Forever Atlas SavedVariables import with a known build. Demo workspaces and demo data are refused. Keep the request, response and generated cache private.

```json
{
  "schema": 1,
  "generatedAt": 1776550800,
  "expiresAt": 1776637200,
  "scope": {
    "workspaceId": "12345678-1234-1234-1234-123456789abc",
    "accountAlias": "example-local-token",
    "characterKey": "example-local-key",
    "market": "goals",
    "build": "example-build"
  },
  "characterId": "79bb2bc0-1927-404d-b74c-5a9147dbb994",
  "goals": [{
    "name": "Reach level 40",
    "measure": "Level",
    "state": "Open",
    "observed": 36,
    "required": 40,
    "shortfall": 4,
    "isLowerBound": false,
    "hasMissingObservations": false,
    "deadline": 1776902400,
    "owners": [{ "characterId": "79bb2bc0-1927-404d-b74c-5a9147dbb994", "name": "Example alt" }],
    "hints": ["Work on leveling Example alt."]
  }]
}
```

- `scope` follows [the generated-data boundary](addon-generated-data-v1.md). `accountAlias` is the original local account token; `market: "goals"` identifies the cache, not a game market. `characterId` is the companion's selected roster identity, bound to the local account/key/build by the export. The addon matches those live values; it has no independent app workspace or roster GUID.
- `goals` is a flat list of up to 200 rows, including open parents and sub-goals. Archived goals are absent from the tree. Schema 1 recognizes `Unknown`, `Open`, `Reached`, and `MarkedDone` without conflating observed completion and a player's mark. The open-only exporter emits `Unknown` and `Open`, not `Reached` or `MarkedDone`.
- `measure` is `Manual`, `Gold`, `Level`, `Reputation`, `ProfessionSkill`, `ItemsHeld`, or `Collection`. Optional `subject` identifies what is measured when known. The optional integers `observed`, `required`, and `shortfall` are in the measure's own units: copper, level, standing rank (1–8), skill points, items, or 0/1 for the collection target's acquisition mark. Manual goals have no numbers. An absent number is unknown or not applicable, never zero. Numbers are bounded to 0–9,007,199,254,740,991 for exact Lua integers.
- State and progress reuse `GoalTreeInWorkspace` and its observed-shortfall calculation; no addon counts or forecasts are used. `isLowerBound` flags partial observations, and `hasMissingObservations` flags missing data in scope. Multi-owner character measures use the lowest observed value, and a shortfall of zero does not prove all owners are observed. `deadline` is an optional UTC Unix second rendered in the client's local time. `generatedAt` is the evaluation time; `expiresAt` is 24 hours later.
- `owners` has up to 20 distinct character GUIDs with optional display names. Empty means workspace-wide, not an unresolved owner. An owner missing from the workspace directory keeps its GUID without a name. The export and panel select only rows with no owners or the selected character among the owners.
- Up to five `hints` per row come from the query's next steps, in order, as plain text. No step is generated for a goal that has open children or is waiting on dependencies. There are no executable fields, links or action IDs. All three arrays (`goals`, `owners`, `hints`) are required and may be empty.
- Goal names, subjects and owner names are bounded to 80 UTF-16 code units; hints to 160; account tokens and character keys to 120; builds to 40. Display text is sanitized and may be shortened; WoW markup, control and formatting characters are not allowed. Oversized documents are refused rather than silently dropping goals. Source JSON is limited to 256 KiB; see the [storage budget](addon-storage-budget.md).

### Schema 2: tooltip item references (B-369)

When exact item references are available, the app emits schema 2 instead of schema 1 with the same scope and 24-hour expiration. A goal may carry an `itemId` only when its measure is `ItemsHeld`. The optional `itemNeeds` array has up to 500 rows, each with a positive `itemId` and a `kind` of `keep` or `production`. Production rows may include a bounded plain-text `name`. These are hints, not required quantities or proof of current demand. The Connector and addon accept both versions. Older clients require an update to read schema 2.

The addon shows item references only for a valid cache and supported tooltip hook. It does not search for quest names or resolve objective text to IDs; quest needs come from recent own-character observations with explicit item IDs. Hook and cache limits on Forever remain unverified.

## Connector and addon handoff

1. Set `goalsInputRoot` to the approved absolute directory containing the JSON and `goalsScope` to the exact exported `scope`. Configure the matching `workspaceId`, approved `wowRoots` and installed `addonDirectory` as in the [Connector guide](connector.md). The installed TOC must already list `Generated/Goals.lua`.
2. Run `Connector write-goals --from goals.json`. The offline writer checks schema, scope, age and bounds, then atomically replaces only `Generated/Goals.lua` with a single `ForeverAtlasGoals = { ... }` assignment using escaped literals. Release packages include only the empty schema-1 stub. The command does not contact the app or write SavedVariables.
3. Reload the game manually and open **Goals**. The Hub shows cache status, age and expiry. Invalid, unmatched, future and expired snapshots do not display. Export and write again after changes or a character switch. The handoff has not been verified on a live Forever client.
