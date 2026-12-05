# ADR 0115: Export ordered GatherMate2 waypoints to TomTom

**Status:** Accepted for the B-212 waypoint export. Verified in TomTom release source, not built or exercised in game.

## Context

[ADR 0102](0102-gathermate2-node-snapshot-and-zone-ranking.md) retains imported GatherMate2 node facts by workspace. These facts can suggest a route without pinning an unlicensed guide or using invented farm benchmarks as coordinates. The current farm route catalog is synthetic and has no user-authored coordinate model.

## Decision

- Pin the [TomTom v4.5.0-release package](../integrations/tomtom.md#source-pin-and-licence) for Forever and Classic Era. Its shared `modules/slash.lua` resolves `#<uiMapID>` directly and takes decimal percentages, and `modules/paste.lua` supports the same form. The release TOC declares **All Rights Reserved**. Use only the command and documented waypoint API contracts and ship no TomTom code, data or assets.
- Project the latest imported nodes into a separate live workspace read model, from the existing snapshot event. Remove the active view on workspace deletion. Keep the count-only ranking and stored facts unchanged. Observe the waypoint data only while the planner is open; replace the preview when a different snapshot is imported.
- For the selected map and `(category, nodeTypeId)` values, decode `packed` as integer map units: `qx = floor(packed / 1,000,000)` and `qy = floor((packed % 1,000,000) / 100)`. Per [ADR 0102](0102-gathermate2-node-snapshot-and-zone-ranking.md), divide each by 10,000 for normalized values or by 100 for TomTom's percentage coordinates. Start at the selected node and visit the nearest remaining node by squared distance in those map units, breaking ties by the order of the normalized snapshot. This is an open route heuristic, not optimal routing or a distance in game yards. Compute it in a browser worker so large imports do not block the UI. Do not persist route calculations or synthesize source evidence.
- Emit `/way #<uiMapID> x y Atlas N` with dot decimals and an ordinal. Copy whole commands in chunks of at most 240 ASCII bytes including a conservative line-ending budget. The text download holds all commands in order. The ordinal conveys order but does not control TomTom's navigation.

## Consequences

There is no automatic game input or movement. The previously deferred [Connector/addon cache](../integrations/addon-route-v1.md) carries up to 300 ordered waypoints for 24 hours and supplements the text handoff. The addon calls `TomTom:AddWaypoint` only on a user click, with nonpersistent pins and no arrow retargeting, and tracks returned UIDs it owns for explicit removal. The API was inspected at the same pin. Manual farm routes need a user-entered coordinate model, and external leveling-guide links and richer routing are outside this increment. Map availability and both handoff workflows still need live Forever verification.
