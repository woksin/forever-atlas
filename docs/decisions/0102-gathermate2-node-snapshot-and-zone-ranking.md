# ADR 0102: GatherMate2 node snapshots rank zones by recorded coverage

**Status:** Accepted for B-319. Schema verified in source; not built or exercised in game.

## Context

Farm route gold estimates use a synthetic catalog and measured sessions. [GatherMate2 1.52.7](https://github.com/Nevcairiel/GatherMate2/releases/tag/1.52.7) can supply different evidence: where nodes were recorded. It does not supply spawn rates, area, yields, travel time or realm provenance.

## Decision

- Pin `Nevcairiel/GatherMate2` at tag `1.52.7`, commit [`b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831`](https://github.com/Nevcairiel/GatherMate2/tree/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831). `LICENSE.txt` says GPL-2.0-or-later; `GatherMate2.toc` says `X-License: ARR`. Do not vendor addon code, artwork, names, or any node data pack. Parse only a file the user is entitled to import.
- Read the base `GatherMate2.lua` SavedVariables only. `GatherMate2HerbDB`, `GatherMate2MineDB`, `GatherMate2FishDB`, `GatherMate2GasDB`, `GatherMate2TreasureDB`, `GatherMate2ArchaeologyDB` and `GatherMate2LoggingDB` store `[uiMapID][packed coordinate] = nodeTypeId`. Read neither `GatherMate2DB` settings nor the separate storage or data pack files. The map key is the HereBeDragons UI map ID, not an AreaTable or instance ID. With normalized coordinates, `q(v) = floor(min(v, 0.9999) × 10,000 + 0.5)` and `packed = q(x) × 1,000,000 + q(y) × 100`. The value is the numeric ID within the category's node table in `Constants.lua`, not an item or object ID. Show IDs instead of supplying unverifiable names; see the [schema and source references](../integrations/gathermate2.md).
- Treat the imported file as a single workspace snapshot, not as a delta. `(category, uiMapID, packed coordinate)` is the stable node key within a workspace. Accept an identical semantic snapshot as a no-op, regardless of Lua order or formatting. A changed valid file replaces the active snapshot; malformed files, empty datasets and duplicates do not change it. Keep only normalized node facts in Chronicle, not the raw file or its settings. Bound the input with the SavedVariables parser and limit each snapshot to 25,000 nodes.
- Project counts per map and per `(category, nodeTypeId)` in a live workspace read model. Rank maps by count (highest first, ties by ascending map ID) for the union of recorded gathering professions; show which characters supplied those matches. Allow showing all nodes; without a supported profession match, rank all nodes and mark that fallback. Never infer character, realm or ruleset from the file.

## Consequences

Recorded count per map is a coverage proxy, not physical density or a gold-per-hour estimate. The ranking stays separate from the session-based gold ranking and cannot generate in-game routes. Replacing a snapshot or deleting a workspace removes the data from the active view; previously appended normalized facts remain in local event history. Separate storage and direct data-pack imports are unsupported; legality and provenance of imported nodes are not inferred.
