# Farm session import (proposed addon extension)

**Status:** Proposed. Nothing here is implemented in the addon or in the SavedVariables parser. Farm sessions are entered by hand today. This document fixes the shape so the addon and the importer can be built against it later without changing stored events.

## What exists today

- The Farming journal records sessions through commands: start, pause, resume, end, record loot, raw gold, costs, sales and notes.
- `LogFarmSession` records one finished session in a single call. It turns the report into the same events a live session produces, stamped with the reported times (`LoggedSessionTranslation.Translate`).
- Every `FarmSessionStarted` event carries `Source` (`Manual` or `AddonTelemetry`) and an optional `SourceSessionKey`.
- The session identity is derived from workspace, source and source session key (`FarmSessionId.For`), so reporting the same session twice records it once.

An addon import only has to map its section to `LoggedFarmSession` and call the translation with `FarmSessionSource.AddonTelemetry` and the addon's session key.

## Proposed SavedVariables section

A new optional top-level table `farmSessions` in `ForeverAtlasDB`, beside `characters`. Absent means "not reported", never "no sessions".

```lua
ForeverAtlasDB = {
    schema = 1,
    -- existing fields ...
    farmSessions = {
        completeness = "complete",        -- "complete" | "partial" | "unknown"
        observedAt = 1764849600,          -- UTC epoch seconds of the last write
        sessions = {
            {
                sessionKey = "c1f0a7e2-0001",        -- unique per session on this device; never reused
                characterKey = "synthetic-player-token-1", -- key into `characters`
                routeId = "sample-hollow-mine-loop", -- optional catalog route id
                startedAt = 1764842400,              -- UTC epoch seconds
                endedAt = 1764846000,                -- absent while the session is still open
                inactiveSeconds = 300,               -- paused or AFK time inside the window
                rawCopper = 152300,                  -- coin looted, in copper
                loot = {
                    { itemId = 900003, name = "Sample Rough Ore", quantity = 42 },
                },
                costs = {
                    { category = "repairs", copper = 18500 },
                },
                note = "Two other players on the route.",
            },
        },
    },
}
```

### Field rules

| Field | Rule |
| --- | --- |
| `sessionKey` | Required. Stable for the session and unique per device. It is the deduplication key together with the workspace and the source. |
| `characterKey` | Required. Must match a key in `characters`; a session for an unknown character is skipped with a warning. |
| `startedAt`, `endedAt` | UTC epoch seconds. Only sessions with `endedAt` are imported; an open session is ignored until a later export closes it. `endedAt` must be after `startedAt` and at most 24 hours later. |
| `inactiveSeconds` | Optional, default 0, less than the session length. |
| `rawCopper` | Optional. Copper as an integer. Absent means unknown and records no raw gold; 0 means none was looted. |
| `loot[].itemId`, `quantity` | Required per line, both above zero. `name` is display text only. |
| `costs[].category` | One of `repairs`, `consumables`, `ammo`, `travel`, `deposits`, `other`. Unknown values map to `other`. |
| `completeness` | `partial` means some sessions may be missing. It does not change how listed sessions are imported. |

### What the addon must not report

- No prices or values. Loot is valued by the application against a named price source and is always labelled an estimate.
- No sales. Realized sale proceeds are recorded by the player, or later from an observed sale source; a looted item is not a sale.
- No real character names or account identifiers beyond the existing opaque keys.
- No data read through blocked or protected game APIs. If loot or money events are unavailable, the addon writes `completeness = "unknown"` and no sessions.

## Mapping to events

| Section field | Event |
| --- | --- |
| session | `FarmSessionStarted` at `startedAt`, with `Source = AddonTelemetry` and `SourceSessionKey = sessionKey` |
| `inactiveSeconds` > 0 | `FarmSessionInactiveTimeReported` |
| `loot[]` | `FarmLootRecorded` per line |
| `rawCopper` > 0 | `FarmRawGoldRecorded` |
| `costs[]` | `FarmCostRecorded` per line |
| `note` | `FarmSessionNoteAdded` |
| `endedAt` | `FarmSessionEnded` at `endedAt`, with the loot valuation decided at import time |

## Open questions before implementing

1. Which loot and money events the Forever client exposes to addons, and whether they fire reliably in instances. Until verified in a live client, this section stays a proposal.
2. Whether repair costs can be observed or must stay manual.
3. Whether a session edited by hand after import should block a later re-import of the same `sessionKey` from changing it. The current identity rule already makes a re-import a no-op.
4. Whether the import should record the valuation at `endedAt` prices once price history exists. Today the only price table is a synthetic fixture.
