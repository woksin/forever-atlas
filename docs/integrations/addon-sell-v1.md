# In-game Sell cache (schemas 1 and 2)

From Market → Sell or keep, download one imported character's Sell JSON. The app recalculates advice regardless of the current table filters. It now writes schema 2: **Keep** for protected, current stock in addition to **Post** and **Vendor**. Synthetic fixture prices never enter the addon cache, even when enabled in the app. Empty exports are valid and replace the previous cache. The Connector and addon still accept schema 1 (Post/Vendor only, without reasons); use an updated Connector and addon for a schema-2 export.

## Wire format

`POST /api/market/sell/export` accepts `workspaceId` and `characterId` (app GUIDs) and `characterKey` (the original local key from the addon). The response is no-store JSON or a refusal. It requires a real workspace, a matching SavedVariables import, and a known exact client build. Field names are camelCase; timestamps are UTC Unix seconds.

| Object | Fields |
| --- | --- |
| Root | `schema: 2` (or legacy `1`), `generatedAt`, `expiresAt`, `scope`, `items`. Expiry is at most six hours after generation and no later than the earliest included inventory or market freshness deadline. |
| Scope | `workspaceId`, `accountAlias` (imported addon account token), `characterKey` (local key), `market: "sell"` (cache identifier, not an auction house), `build` (exact imported build). |
| Item | `itemId` (positive 32-bit item ID), `name` (plain display name, up to 180 UTF-16 units), `quantity`, `action`. |
| `"keep"` (v2) | Required `reason` (plain text, at most 120 UTF-16 units); no `unitCopper` or `reasonCode`. The reason summarizes saved plan needs (one name, shortened if necessary), raid prep, reserves, the keep-list imported gear sets and/or a restock target across the grouped stacks. |
| `"post"` / `"vendor"` | Required `unitCopper` (gross suggested auction ask or player-observed vendor value), no `reason`. Schema 2 requires `reasonCode`: `fresh-ask` for Post; `no-supply`, `beats-net` or `beats-upper-bound` for Vendor. Schema 1 has no `reasonCode`. |

`quantity` and, where required, `unitCopper` are positive safe integers (at most 2^53−1). Quantities sum the recommended stacks for the character by item ID and action; the same item can have different recommended actions on distinct stacks. The export does not identify slots, guarantee that those copies are in bags or sellable, or carry app prices for kept or unknown stacks. The app shows the evidence and estimated net proceeds separately. The export refuses documents over 300 rows or 256 KiB rather than truncating.

## Install and use

1. Keep `sell.json` private. Set Connector's `sellInputRoot` to the approved absolute directory for JSON and `sellScope` to the exact exported `scope`. Configure the paired `workspaceId`, approved `wowRoots`, and installed `addonDirectory` as for [Agenda](addon-agenda-v1.md). The installed TOC must declare `Generated/Sell.lua`.
2. Use `Connector write-sell --from <relative-json>`. The shared writer rejects unsupported, mismatched, expired, future-dated, oversized or unsafe input, confines the paths, escapes Lua literals, and atomically replaces only `Generated/Sell.lua` with the `ForeverAtlasSell` data assignment. It does not change SavedVariables or reload the game. Release packaging refuses a non-default cache.
3. Reload manually and open **Sell** in `/fatlas`, or enable **Cached sell advice** in tooltip settings to see matching actions and reasons on item hover. The cache is unavailable for a different live account, character or client build, or after expiry. The addon checks live bag counts when enabled and available; they indicate presence of an item ID, not which stack should be sold. Prices, advice and quantities are cached. Verify the actual stack, tradeability and price before acting manually. An optional merchant-window helper (off by default, Settings) lists cached Vendor rows next to the merchant frame, flags Keep items and highlights bag slots on click; it never sells. There is no automatic posting or automatic selling.

A new import, price or keep decision does not revoke an already-installed file. Re-export and replace it, or restore the empty `ForeverAtlasSell = { schema = 1 }` file and reload. Do not share exports or private generated caches.

## Manual posting at the auction house

1. Install a Sell v2 export as above. In `/fatlas` → **Settings**, choose **Enable auction-house Post helper**, next to the merchant helper. It is off by default and requires character identity and bag observations.
2. Open the auction house. The helper lists live bag slots with Post advice from a matched, unexpired cache, with each stack's live count, cached unit copper, reason code and cache age. Legacy schema 1 is not used in this panel. If the same item ID also has Keep advice, all listed copies are marked **KEEP** because the cache does not identify slots.
3. Click a row to highlight its slot in Blizzard's bag UI, opening the bag if needed. If highlighting is unavailable, use the displayed bag and slot. For non-Keep rows, the helper offers a selectable unit price in copper. It is not a stack total and is never sent to an auction field. Do not post Keep rows. Check the item, tradeability and current price, then enter the price and post manually in Blizzard's UI. The panel closes with the auction house and does not post, bid, buy or cancel.

The helper anchors to Blizzard's `AuctionFrame` whether or not Auctionator is active; it never reads Auctionator internals. Live Forever compatibility is unverified for the auction and bag events, `AuctionFrame`, `C_Timer.After` on load-on-demand, the panel and `EditBox` widget methods and templates, `C_Container`/legacy bag reads, and `OpenBag` and the Blizzard bag widgets' numeric IDs. Verify the layout with Auctionator and slot highlighting with the default bags in the live client.
