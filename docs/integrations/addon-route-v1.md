# Cached waypoint route v1

1. In **Farming → TomTom waypoint export**, select a map, node types and a start from a GatherMate2 import. Select **Generate route**, then **Send to addon** to download `forever-atlas-route.json`. Routes over 300 waypoints still have the existing text and macro exports; the JSON route is not truncated. Alternatively, in **Inventory → Vendor run**, select a character and choose **Download TomTom route**. The vendor export uses the same file and cache, including only stops with known map positions.
2. Put the file in a trusted local input directory. In the [Connector configuration](connector.md), set `routeInputRoot` to that absolute directory and `workspaceId` to the same app workspace. Set `addonDirectory` to the installed `Interface/AddOns/ForeverAtlas` under a client flavor in a configured `wowRoots` entry. Its TOC must already list `Generated/Route.lua`.
3. Run `Connector write-route --from forever-atlas-route.json`. The relative path is under `routeInputRoot`. The one-shot offline writer uses the same bounded read and confined atomic replacement as other caches. It rejects links and paths outside configured roots, requires the exact TOC entry, and writes only `Generated/Route.lua` as a fixed Lua table with escaped data literals. It does not reload the client, change the TOC, or synchronize automatically.
4. Reload manually and open `/fatlas` → **Route**. The panel lists the waypoints even without TomTom. If a separately installed TomTom is loaded and exposes `AddWaypoint`, **Add to TomTom** adds them in route order. No login, reload, panel open or cache write adds pins. Waypoint order is a suggestion, not automatic navigation.

## Data contract

The maximum input size is 256 KiB. All fields shown here are required; unknown fields are rejected. The addon ships an empty placeholder (`ForeverAtlasRoute = { schema = 1 }`), and the packager refuses any replacement.

```json
{
  "schema": 1,
  "generatedAt": 1786021200,
  "expiresAt": 1786107600,
  "scope": { "workspaceId": "11111111-1111-4111-8111-111111111111" },
  "waypoints": [
    { "mapId": 37, "x": 0.3425, "y": 0.507, "label": "Atlas 1" },
    { "mapId": 37, "x": 0.3478, "y": 0.5118, "label": "Atlas 2" }
  ]
}
```

- UTC Unix integer seconds satisfy `generatedAt <= now < expiresAt`. Lifetime is at most 24 hours. The Connector checks its local clock at write; the addon checks the client clock at read and before adding. Expiry hides the list and prevents adding; it does not remove previously added pins.
- Each of the 1–300 ordered rows has a positive 32-bit `mapId` (`uiMapID`), finite numeric `x` and `y` from 0 to 1 inclusive, and a nonblank label of at most 96 printable ASCII characters without `|` (WoW markup). GatherMate exports use `Atlas N`; vendor runs use the stop number and a sanitized merchant name. Map IDs come from imported data, not live map discovery. The panel displays coordinates as percentages.
- The Connector checks the nonzero workspace ID against configuration. The cache is shared by the installed addon, not character- or account-specific. It has no credentials, character identities, or SavedVariables data, but contains the workspace ID, locations, and any vendor names used as pin labels. Keep generated caches and JSON local, and do not check them in. The addon validates data shape, not authenticity; only use files you trust.

## TomTom behavior and verification

The API was inspected at the [v4.5.0-release source pin](tomtom.md#source-pin-and-licence). The addon passes normalized coordinates and sets each pin's title to the label, source to Forever Atlas, and persistence and arrow targeting off. Existing matching pins are left alone. **Clear Atlas waypoints** is available for pins created during this UI session when TomTom exposes `RemoveWaypoint` and the removal callback Atlas uses to discard stale handles. It removes only Atlas-owned pins via returned UIDs, even after the cache expires. TomTom can still remove pins according to its own settings; Atlas does not persist pins or UIDs across reloads. Other versions without those removal capabilities can still accept pins, but Atlas will not attempt to identify pins by location to clear them.

The route workflow has not been built, packaged or tested in a live Forever client. Verify on Forever that a stock install and a missing/expired cache are safe, that the ordered rows display without TomTom, that pins appear only after the click, and that Clear leaves existing and user-recreated matching pins alone.
