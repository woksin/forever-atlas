# ADR 0113: Build item sources from personal loot observations

**Status:** Accepted; client behavior, generated proxies and replay not yet verified.

## Context

[ADR 0110](0110-att-item-source-licence.md) blocks importing or redistributing ATT item-source data pending a licence decision. Players still need to see where they have personally encountered an item. [ADR 0108](0108-e-observed-item-catalog.md) supplies optional observed item names, not source data.

## Decision

The Forever Atlas addon captures visible loot slots on `LOOT_READY`/`LOOT_OPENED` and commits the best capture once when the window closes (or on logout). Use guarded client APIs. Keep only source kind, NPC or object entry ID when available, the matching target's name if observed, map ID, UTC time, and item IDs and quantities. Do not keep full GUIDs, links or target names borrowed from other targets. An `Item` GUID does not reveal a reliable entry ID. Money-only and currency-only windows count when the API exposes their source. Empty windows with no attributable slots and kills or opens with no window are not counted.

`ForeverAtlasDB.lootLog` is an optional account-wide ring with its own version and a 2,000-row budget. Evict whole windows so a retained window never loses rows. Local collection is on by default and can be disabled under addon Settings without erasing prior captures. No third-party source data is used.

The workspace retains the first accepted window under a stable key derived from workspace and addon record ID, with import batch, source, addon version and game build as reported by the export. Later snapshots and ring eviction do not rewrite or remove imported windows. Workspace deletion removes projected loot windows via the workspace index, as for other imported observations.

Group an item's sources by type, entry ID and map. Count one observation per window for each source/type/map regardless of how many units or copies of the item appear in that window. Compute the personal observed rate as eligible windows containing the item divided by eligible windows for the same source/type/map. Incomplete captures and sources without entry IDs do not contribute to the rate. Show the denominator, label the rate as a small personal sample, and never imply it is a server drop rate or that visible loot was collected. `ItemLabel` uses the workspace's observed item catalog, retaining its ID fallback. The Farming log also lists observed items by map.

## Consequences

The feed has no backfill, shared crowd data, or rate for kills and opens the client never exposes. Several entities of the same entry ID in one area-loot window count once. Map IDs describe the player's map when captured, not verified source locations. The addon ring is bounded; the workspace archive grows with imports. Queries currently aggregate retained windows in the requested workspace on read.
