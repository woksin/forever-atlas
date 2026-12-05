# In-game Sell cache (schema 1)

From Market → Sell or keep, download one imported character's Sell JSON. The app recalculates advice, regardless of the current table filters, and exports only **Post** and **Vendor**. Synthetic fixture prices never enter the addon cache, even when enabled in the app. Empty exports are valid and replace the previous cache.

## Wire format

`POST /api/market/sell/export` accepts `workspaceId` and `characterId` (app GUIDs) and `characterKey` (the original local key from the addon). The response is no-store JSON or a refusal. It requires a real workspace, a matching SavedVariables import, and a known exact client build. Field names are camelCase; timestamps are UTC Unix seconds.

| Object | Fields |
| --- | --- |
| Root | `schema: 1`, `generatedAt`, `expiresAt`, `scope`, `items`. Expiry is at most six hours after generation and no later than the earliest included inventory or market freshness deadline. |
| Scope | `workspaceId`, `accountAlias` (imported addon account token), `characterKey` (local key), `market: "sell"` (cache identifier, not an auction house), `build` (exact imported build). |
| Item | `itemId` (positive 32-bit item ID), `name` (plain display name, up to 180 UTF-16 units), `quantity`, `action: "post"` or `"vendor"`, `unitCopper` (gross suggested auction ask or player-observed vendor value). |

`quantity` and `unitCopper` are positive safe integers (at most 2^53−1). Quantities sum the recommended stacks for the character by item ID and action; the same item can have different recommended actions on distinct stacks. The export does not identify slots, guarantee that those copies are in bags or sellable, or carry app prices for kept or unknown stacks. The app shows the evidence and estimated net proceeds separately. The export refuses documents over 300 rows or 256 KiB rather than truncating.

## Install and use

1. Keep `sell.json` private. Set Connector's `sellInputRoot` to the approved absolute directory for JSON and `sellScope` to the exact exported `scope`. Configure the paired `workspaceId`, approved `wowRoots`, and installed `addonDirectory` as for [Agenda](addon-agenda-v1.md). The installed TOC must declare `Generated/Sell.lua`.
2. Use `Connector write-sell --from <relative-json>`. The shared writer rejects unsupported, mismatched, expired, future-dated, oversized or unsafe input, confines the paths, escapes Lua literals, and atomically replaces only `Generated/Sell.lua` with the `ForeverAtlasSell` data assignment. It does not change SavedVariables or reload the game. Release packaging refuses a non-default cache.
3. Reload manually and open **Sell** in `/fatlas`. The cache is unavailable for a different live account, character or client build, or after expiry. The addon checks live bag counts when enabled and available; they indicate presence of an item ID, not which stack should be sold. Prices, advice and quantities are cached. Verify the actual stack, tradeability and price before acting manually. There is no vendor-window helper, automatic posting or automatic selling.

A new import, price or keep decision does not revoke an already-installed file. Re-export and replace it, or restore the empty `ForeverAtlasSell = { schema = 1 }` file and reload. Do not share exports or private generated caches.
