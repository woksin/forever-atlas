# 0145 — Refresh generated addon caches during Connector sync

## Status

Accepted. Not built or run on this track (see [STATUS](../STATUS.md)).

## Context

`sync` watches SavedVariables; getting app exports into the addon's nine generated caches required separate `write-*` commands. The exports already describe the player's chosen scope and have different schemas and lifetimes. A refresh must not silently change those choices or act in game.

## Decision

- `cacheRefreshInputs` opts in per cache by selecting an explicit relative JSON file under its existing input root. `cacheRefreshMinutes` defaults to ten minutes with a one-minute minimum. Sync refreshes on startup, after accepted imports and on the interval between imports. It does not watch download folders or generate, fetch or extend exports.
- Each pass first confirms the configured workspace is non-demo using the paired loopback app's workspace listing. If the workspace is missing, demo or cannot be confirmed, the pass does not write. The existing writers remain the authority for file confinement, TOC declaration, scope, schema, size and freshness. An expected failure is logged using just the fixed cache name and a short reason; the previous file is left in place and other caches and imports continue.
- The shared writer hashes the validated, rendered UTF-8 bytes against the existing destination before atomic replacement. Both automatic and standalone writes record only actual replacements. Per-cache cursor files beside the import cursor hold a scope hash and timestamp, independent of import progress. `status` and `doctor` report these timestamps, not export freshness or proof the addon loaded them. The standalone commands remain offline.

## Consequences

Players still export current data when it changes or expires. The addon still reads TOC-listed caches on login or `/reload`; there is no in-game polling, automatic reload or action. Cache refresh requires the app to answer the workspace check, but a failed check does not stop SavedVariables sync. Existing cache file times are not backfilled into the cursor. See [Connector setup](../integrations/connector.md#refresh-generated-caches-during-sync).
