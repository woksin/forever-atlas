# Cached addon Shopping, schema 1

In **Workshop**, choose a recipe and quantity, run **Plan production**, then open **Addon shopping-list export**. Choose a SavedVariables-imported character and enter the exact key under `ForeverAtlasDB.characters` (not the character name). Choose **Selected character only** to plan against that character's stock and known recipes, or **Whole workspace** to include the workspace's characters. Both choices keep workspace reserves and both make a cache for the selected character only. The app recalculates against the latest observations; it refuses blocked plans and does not export demo data. Workshop prefers recipes observed by the addon and labels synthetic fallback recipes. Vendor and other fixture values are not verified Forever game data.

## JSON from the app

`POST /api/workshop/export/shopping` accepts `workspaceId`, `characterId` (the app's roster ID), `characterKey` (the local addon key), `recipeId`, `quantity` (number of crafts requested), `marketKey` (the Workshop market), and `planScope` (`character` or `workspace`). An optional `includeRestock: true` adds the selected character's known restock shortfall (Inventory → Restock, [ADR 0125](../decisions/0125-restock-targets.md)) to the same list: summed into the plan row of the same item, or as a further row. Unknown shortfalls add nothing; the document format is unchanged. It returns a no-store `shopping.json` download. This example shows the shape, not a usable cache:

```json
{
  "schema": 1,
  "generatedAt": 1785000000,
  "expiresAt": 1785021600,
  "scope": {
    "workspaceId": "11111111-1111-4111-8111-111111111111",
    "accountAlias": "example-local-account-token",
    "characterKey": "example-local-character-key",
    "market": "shopping",
    "build": "example-build"
  },
  "items": [
    {
      "itemId": 4306,
      "name": "Silk Cloth",
      "quantity": 10,
      "observedQuantity": 6,
      "observedBagQuantity": 2,
      "maxUnitPriceCopper": 500,
      "source": "workshop-workspace"
    }
  ]
}
```

- Times are integer Unix seconds (UTC); the cache expires six hours after generation. There are at most 300 distinct rows, ordered by item ID. Empty `items` is valid; oversized lists are refused rather than silently truncated.
- `quantity` is the Workshop shortfall to buy, after applicable reserves and usable stock. `observedQuantity` shows observed bags and personal bank stock in the chosen plan scope, before reserves. It can be incomplete or stale. Workshop does not count uncollected mail, equipped items or listed auctions as usable stock, so they are not added here.
- `observedBagQuantity` is the target character's bag count at its last complete bag observation (including a known zero). It is omitted if there is no complete observation with a known, non-future timestamp.
- `maxUnitPriceCopper` is optional: as with the Workshop CSV it is based on an auction ask at most 24 hours old, not a vendor or reference price. This export also excludes fixture asks. It is an estimate at export, not a live quote or an enforced limit.
- `source` records the plan scope (`workshop-character` or `workshop-workspace`). Item names are plain text as displayed by Workshop (up to 180 UTF-16 code units; no WoW markup). Item IDs are positive 32-bit integers; quantities and prices are integers within Lua's exact safe-integer range. The account token and character key are private: do not share the JSON or the generated cache.

## Connector and addon handoff

Run `Connector write-shopping --from <relative-json>`. Set `shoppingInputRoot` to the approved absolute directory that contains the JSON. Set `shoppingScope` to the exact `scope` object from your own export; `market: "shopping"` identifies the cache, not a market to query. As with [Agenda](addon-agenda-v1.md), `workspaceId`, `wowRoots` and `addonDirectory` must match the workspace and approved installed addon. The installed TOC must declare `Generated/Shopping.lua`.

Connector accepts current schema 1 JSON up to 256 KiB. It uses the shared guarded writer to atomically replace `Generated/Shopping.lua` as one `ForeverAtlasShopping = { ... }` assignment with escaped literals. Release packages include only `ForeverAtlasShopping = { schema = 1 }`. The command does not contact the app, write SavedVariables or change another cache.

Reload manually and open **Shopping** via `/fatlas`. The cache is unavailable when missing, invalid, expired, not yet valid, or unmatched to the live account token, character key or build. It shows the generation time in client-local time (UTC epoch seconds if date formatting is unavailable). If a baseline and a guarded live `GetItemCount` read are available and bag collection is enabled, the addon subtracts only the net gain over the exported bag count from the planned shortfall, with a floor of zero. For example, the row above shows 7 remaining if the character now has 5 in bags. Bags already observed are not subtracted twice; spending new stock can increase the remaining quantity back up to the exported shortfall. A bag gain is not proof of a purchase: moving previously counted stock into bags can also reduce the display. Re-export after transfers, decreases below the baseline, or changes to other characters, bank, mail or reserves. Without a baseline or live read, the tab displays the exported shortfall and labels it as such.

The tab highlights when the auction house is open. It does not query the auction house, buy, bid, sell or automate any other action. The full write–reload–display flow and Forever client API/event behavior are unverified.
