# GatherMate2 SavedVariables import

On **Farming → Import GatherMate2 nodes**, select a non-demo workspace and choose `<WoW account>/SavedVariables/GatherMate2.lua` after logging out of the game. Use only data you have permission to import. A valid file replaces that workspace's previous GatherMate2 snapshot. Importing the same node data again does not double it, even if the Lua table order or settings changed. There is no connector sync.

## Source and licence

Pinned to [GatherMate2 1.52.7](https://github.com/Nevcairiel/GatherMate2/releases/tag/1.52.7), commit [`b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831`](https://github.com/Nevcairiel/GatherMate2/tree/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831). The [TOC][toc] declares interface `16001` among its targets and `X-License: ARR`; upstream [`LICENSE.txt`][license] grants GPL-2.0-or-later for the program. Atlas redistributes neither the addon nor any code, artwork or node data pack from it. Source verification does not establish a live Forever compatibility result or license data copied into a player's SavedVariables from elsewhere.

## Supported schema

The [TOC][toc] names these account-wide fields. [Registration and base storage][registration] associate each field with a category; [`AddNode`][adding] writes `database[uiMapID][packedCoordinate] = nodeTypeId`.

| Field | GatherMate2 category |
| --- | --- |
| `GatherMate2HerbDB` | `Herb Gathering` |
| `GatherMate2MineDB` | `Mining` |
| `GatherMate2FishDB` | `Fishing` |
| `GatherMate2GasDB` | `Extract Gas` |
| `GatherMate2TreasureDB` | `Treasure` |
| `GatherMate2ArchaeologyDB` | `Archaeology` |
| `GatherMate2LoggingDB` | `Logging` |

- **Map key:** the numeric UI map ID (`uiMapID`) returned as `zone` via [the collector][collector] and [HereBeDragons][hbd], not an AreaTable ID, continent ID derived from coordinates, or instance ID. The addon gets localized map names from its map library. Atlas does not have a verified Forever map-name table and displays `Map <id>`.
- **Coordinate key:** for normalized `x` and `y`, the [pinned encoder][coords] uses `q(v) = floor(min(v, 0.9999) × 10,000 + 0.5)` and stores `p = q(x) × 1,000,000 + q(y) × 100`. Decode with `x = floor(p / 1,000,000) / 10,000` and `y = floor((p % 1,000,000) / 100) / 10,000`. Atlas checks the packed integer and uses it as part of the key; it does not need to decode it to count nodes.
- **Value:** the numeric node ID from the category's [source table][types], as resolved by [`GetIDForNode`][adding]. It is not a game item, NPC or object ID. Atlas shows numeric node IDs with their category, including IDs not identified in the pin.
- **Excluded:** `GatherMate2DB` is AceDB configuration. Separate `GatherMate2Storage_*` addons have suffixed variables such as `GatherMate2HerbDBDF`, `GatherMate2HerbDBTWW` and `GatherMate2HerbDBMN`; those and `GatherMate2_Data` are not inputs. Input must be literal SavedVariables, at most 16 MiB and 25,000 base nodes. Invalid rows, repeated keys in recognized databases and files without supported nodes are refused without replacing the existing snapshot.

## Reading the ranking

The ranking counts unique recorded nodes in each map by category and node type. It starts with categories that match the workspace's recorded professions, based on [upstream profession associations][professions] and [skill-line IDs][skills]. Matching supports `skill-line:<id>`, the English names and legacy keys derived from those names. Skinning can be listed but has no GatherMate2 category. Engineering is shown when recorded because it can harvest gas. Missing profession observations are unknown; if none can be matched to a category, Atlas shows all imported nodes. The all-nodes option also includes categories such as Treasure and Logging that have no profession association at the pin.

The counts measure file coverage, not nodes per square yard, current spawns, or gold per hour. They do not replace the existing route benchmark or draw route lines. The addon does not label its node database by realm, so the ranking reflects the selected file, not confirmed Forever spawns. The app keeps the normalized node facts in the local event history but not the input file, its settings or any player names from it.

See [ADR 0102](../decisions/0102-gathermate2-node-snapshot-and-zone-ranking.md).

[toc]: https://github.com/Nevcairiel/GatherMate2/blob/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831/GatherMate2.toc#L17-L22
[license]: https://github.com/Nevcairiel/GatherMate2/blob/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831/LICENSE.txt
[registration]: https://github.com/Nevcairiel/GatherMate2/blob/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831/GatherMate2.lua#L219-L237
[adding]: https://github.com/Nevcairiel/GatherMate2/blob/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831/GatherMate2.lua#L380-L405
[collector]: https://github.com/Nevcairiel/GatherMate2/blob/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831/Collector.lua#L245-L269
[hbd]: https://github.com/Nevcairiel/HereBeDragons/blob/90a7b2d8c065010dfb866e2b6bd56f5bc930029b/HereBeDragons-2.0.lua#L681-L691
[coords]: https://github.com/Nevcairiel/GatherMate2/blob/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831/GatherMate2.lua#L672-L688
[types]: https://github.com/Nevcairiel/GatherMate2/blob/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831/Constants.lua
[professions]: https://github.com/Nevcairiel/GatherMate2/blob/b8a6ff4dc6f39bdf39f7f1fb619cc9c67886e831/Constants.lua#L817-L821
[skills]: https://github.com/TrinityCore/TrinityCore/blob/2ce3ec2216f642850f1aa6c9a7a93c99f07666e9/src/server/game/Miscellaneous/SharedDefines.h#L5905-L5989
