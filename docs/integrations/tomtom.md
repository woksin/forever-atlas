# TomTom waypoint export

On **Farming → TomTom waypoint export**, open the planner in a workspace with a [GatherMate2 import](gathermate2.md). Select a map ID, one or more node types and a starting node. Select **Generate route** to preview the ordered commands. The nearest-neighbour heuristic measures straight-line distance in map coordinates. It does not account for terrain, travel time or current spawns. The file's map IDs and nodes are not independently verified against Forever.

Copy a chunk into a WoW macro or into TomTom's `/ttpaste` window, then activate it yourself. In chat, submit one `/way` line at a time. Each chunk uses at most 240 ASCII bytes including a conservative allowance for line endings. **Download all waypoints** saves one command per line in route order. The `Atlas N` descriptions preserve the suggested order in the labels; TomTom still controls its arrow according to its own settings when using the commands.

Alternatively, **Send to addon** downloads an expiring [Route cache](addon-route-v1.md) for Connector. After writing the cache and reloading manually, open Forever Atlas → **Route** and choose **Add to TomTom**. Viewing the cached route never adds pins.

## Source pin and licence

Source-verified against **v4.5.0-release**, the Forever download from the [author's TomTom release page on Wago](https://addons.wago.io/addons/tomtom) (artifact ID `169gqVrd`, ZIP SHA-256 `40ba58f6dd524d7449257aaeba67d7acb6c158c15bbc2fe84c0754c29164ee73`). Its `TomTom/TomTom.toc` lists both `16001` (Forever 1.60.1) and `11509` (Classic Era 1.15.9) and loads the same slash and paste modules. The TOC declares **All Rights Reserved**. Atlas does not redistribute TomTom code, assets or data. Install it separately. This is source inspection, not live Forever verification.

- `TomTom/modules/slash.lua` registers `/way`, `/tway` and `/tomtomway`. `ResolveZone` accepts an exact `#<uiMapID>` and looks up the numeric ID in HereBeDragons map data, bypassing localized name matching. The parser takes `x` and `y` as percentages, divides by 100, and passes the rest of the line as the waypoint title. A map absent from TomTom's map data is refused. Use `/tway` in chat or a macro if another addon owns `/way`.
- `TomTom/modules/paste.lua` registers `/ttpaste`, dispatches pasted lines in order, and exports the same `/way #<uiMapID> x y [title]` syntax itself. Example: `/way #37 34.25 50.70 Atlas 1`.
- `TomTom/README.md` and `TomTom/core/waypoints.lua` document and implement `TomTom:AddWaypoint(uiMapID, x, y, options)`, which takes normalized `0–1` coordinates, not percentages. Options include `title`, `from`, `persistent`, `crazy` and `silent`. TomTom copies extra option keys only onto a newly created UID; a duplicate (same map, coordinates and title) returns the existing UID unchanged.
- `TomTom:RemoveWaypoint(uid)` takes that returned UID table. `TomTom.RegisterCallback(owner, "WaypointRemoved", handler)` reports the removed UID, including when a TomTom waypoint reload drops it. Atlas tracks only UIDs it created and discards them on that callback; it does not use global clearing or match by coordinates to remove pins.

See [ADR 0115](../decisions/0115-tomtom-waypoint-export.md).
