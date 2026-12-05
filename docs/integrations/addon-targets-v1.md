# Addon Targets cache v1

In **Inventory → Restock** or **Farming → Drop attempts**, select an imported character in **Addon targets export**, enter the exact local addon character key, and select **Send to addon**. Both pages download the same private `targets.json` from `POST /api/addon/targets/export` (`workspaceId`, `characterId`, `characterKey`). Keep it and the generated cache private. This is an explicit, one-way snapshot; it does not change a target or record an attempt.

```json
{
  "schema": 1,
  "generatedAt": 1776550800,
  "expiresAt": 1776637200,
  "scope": {
    "workspaceId": "12345678-1234-1234-1234-123456789abc",
    "accountAlias": "example-local-token",
    "characterKey": "example-local-key",
    "market": "targets",
    "build": "example-build"
  },
  "restock": [{ "itemId": 1234, "name": "Example reagent", "targetQuantity": 20 }],
  "drops": [{ "itemId": 5678, "name": "Example rare item", "attempts": 12, "userEstimatedChance": 0.02 }],
  "wanted": [1234]
}
```

- Scope has the [Sell cache](addon-sell-v1.md) shape. The workspace must be explicit and non-demo, the character must be on its roster, and its Forever Atlas SavedVariables import must match the local key and have a known game build. `accountAlias` is the original local account token, not a display name. `market: "targets"` identifies the cache, not a market to query.
- `restock` contains up to 100 rows for the selected character, one per item. `targetQuantity` is an integer from 1 to 1,000,000. This is the saved target, not a shortfall; observed stock, notes and shopping rows are not exported.
- `drops` contains up to 300 open targets from the workspace. `attempts` is the nonnegative 32-bit count recorded for the selected character at export, not the workspace total. Attempts not attributed to a character are not included. Distinct targets for the same item stay separate. Optional `userEstimatedChance` is the player's own per-attempt estimate (fraction greater than zero and at most 1), never a measured or published drop rate. Omission means unknown.
- `wanted`, when present, is a list of up to 500 distinct positive 32-bit item IDs wanted for this character. No other wanted-item fields are exported. Missing means wanted status unknown; a present empty list means nothing was wanted at export. The optional quest reward values panel reads it without recommending a choice.
- `restock` and `drops` are required and may be empty. Item IDs are positive 32-bit integers; names are plain text up to 180 UTF-16 code units with no WoW markup. Oversized exports are refused, not cut short. The JSON limit is 256 KiB. The two timestamps are UTC Unix seconds; the app sets expiry 24 hours after generation.

## Connector and addon handoff

1. Set `targetsInputRoot` to the approved absolute directory containing the JSON and `targetsScope` to the exact exported `scope`. Configure the matching `workspaceId`, approved `wowRoots` and installed `addonDirectory` as in the [Connector guide](connector.md). The installed TOC must list `Generated/Targets.lua`.
2. Run `Connector write-targets --from targets.json`. The guarded offline writer checks the current schema, scope and limits, and replaces only `Generated/Targets.lua` as one `ForeverAtlasTargets = { ... }` assignment with escaped literals. Packages include only the empty schema-1 stub. The command does not contact the app or write SavedVariables.
3. Reload the game manually. The hub reports cache status, age and expiry. As with Sell, Connector checks the workspace and the addon checks the live account token, character key and build; the game has no independent app workspace context. Invalid, not-yet-valid, expired and unmatched data is not displayed on item tooltips.

The **Cached restock and drop targets** switch under **Tooltip modules** controls both lines. Restock shows the target and, when available, a live bags-only count (not bank or total stock). Drop tooltips show up to three matching open targets with counts labelled “as exported” and any chance labelled “your estimate.” No amounts or attempts are inferred in the addon. Export and write again after changes; the addon never fills in or trades anything. The handoff is unverified on a live Forever client.
