# Forever Atlas generated advice v1

This optional, local-only handoff is separate from SavedVariables. The game loads `Generated/Recommendations.lua` through the shipped TOC. The packaged fallback is exactly `ForeverAtlasRecommendations = { schema = 1 }` followed by a newline. Missing or invalid data leaves the normal observation and farm tools usable.

## Producer boundary

Only an authorized local companion may replace the already declared file, under the installed `Interface/AddOns/ForeverAtlas/Generated/` directory. Use a bounded typed serializer (literal strings, booleans, numbers and tables; one assignment), not downloaded Lua or templated user/provider code. Verify installation path, reject traversal/symlinks, verify selected account and character mapping, sanitize and cap all values, write atomically, and leave SavedVariables, TOC and other addons alone. Never store secrets, arbitrary commands, URLs to execute, or macros in this file. Verify app/update artifacts separately. The game treats TOC-listed Lua as executable code before Atlas sees the table: **the loader's contract validation is not a sandbox, signature, or protection from a compromised installer.** Restore the shipped fallback or reinstall from a trusted package on suspicion of file tampering.

You can opt in to [Connector cache refresh during `sync`](connector.md#refresh-generated-caches-during-sync) for an existing local export. This only replaces the file on disk. The addon picks it up on login or `/reload`; a first install or changed TOC can require a full restart. There is no in-game file polling, automatic reload or live network bridge. Only the scoped plan shape can supply a confirmed `importedAt`.

## Connector item recommendations

Follow the [download, write and reload steps](../decisions/0100-j-today-ranking-and-export.md#download-write-and-reload), then open **Today** (`/fatlas`). Both shapes use `schema = 1`; `generatedAt` selects the Connector shape, and mixing their fields is invalid.

| Root key | Contract |
| --- | --- |
| `schema` | `1`. |
| `scope` | `{ workspaceId, accountAlias, characterKey, market, build }`. `workspaceId` is a nonzero UUID in hyphenated form. `accountAlias`, `characterKey` and `market` are at most 120 UTF-16 code units each; `build` is at most 40. The Connector checks all five against its configuration. |
| `generatedAt`, `expiresAt` | Whole UTC Unix seconds; `generatedAt <= now < expiresAt`, with a lifetime of at most seven days. |
| `items` | Dense ordered array of at most 200 rows `{ itemId, title, note?, copper?, reasonCode? }`. `itemId` is a positive 32-bit integer. Title and optional note are at most 180 and 600 UTF-16 code units respectively. Optional `copper` is an integer from 0 to 2⁵³−1; optional `reasonCode` is 1–32 ASCII letters, digits, underscores or hyphens. |

The addon compares `accountAlias` with the token from the game's active account SavedVariables. The exact `characterKey` must agree with current character identity (player GUID or the addon's token in the game's per-character SavedVariables), and `build` must match a fresh `GetBuildInfo` read in the same format as the export. This is exact comparison, not matching by name, realm, hash or case folding. Unavailable identity, build or clock means no advice. Workspace and market are checked by the Connector, not inferred by the addon. The addon rejects unknown fields, malformed arrays, invalid UTF-8, control/invisible formatting, line separators, and the WoW markup delimiter `|`; required text is nonblank.

Today shows cached suggestions in order with item ID, title, supplied note/reason and cached copper when supplied. Missing copper is unavailable, not zero; Today’s export currently omits it. These rows do not provide guide steps, tooltip prices, farm values or import acknowledgements. The addon rechecks scope and expiry while the suggestions are visible. The complete workflow still needs live Forever client verification.

## Sell hints cache

[Connector setup](connector.md#cached-sell-hints) uses the same local file writer and exact account, character and build checks as item recommendations. The app writes JSON; Connector renders the same data as a single assignment to `ForeverAtlasSellHints` in `Generated/SellHints.lua`. The packaged fallback is exactly `ForeverAtlasSellHints = { schema = 1 }` followed by a newline. This cache is independent of `Generated/Sell.lua` and is not a SavedVariables section.

| Root key | Contract |
| --- | --- |
| `schema` | `1`. |
| `scope` | Same shape and limits as item recommendations; `market` must be `sell-hints`. |
| `generatedAt`, `expiresAt` | Whole UTC Unix seconds with `generatedAt <= now < expiresAt` and a lifetime of at most six hours. `generatedAt` is the as-of time for all rows, not the time of a sale or a market quote. |
| `items` | Dense array of up to 100 rows `{ itemId, band, sellThrough, sampleSize }`, one per positive 32-bit `itemId`. `band` is `below`, `near` or `above` the market value at listing time. `sellThrough` is a fraction in `(0, 1]`, not a percent. `sampleSize` is the number of observed outcomes in that band (integer, at least 10). An empty array is valid. |

The app uses [ADR 0146 price bands](../decisions/0146-price-band-sell-through.md) and [ADR 0142 outcomes](../decisions/0142-sell-through.md) for the selected character. A band needs at least 10 matched outcomes and at least one observed sale to be suggested. Of eligible bands, the app chooses the highest observed rate, breaking ties by larger sample, then preferring `near`, then `below`. This describes historical evidence; it does not predict a sale, set a price, or provide posting instructions. Missing rows, missing or mismatched scope, invalid or expired data, and insufficient evidence are unknown. The Sell tab and item tooltips display only text; the latter honor the existing cached sell advice tooltip setting.

## Alt holdings cache

The app exports `also-on.json`; [Connector](connector.md#cached-alt-holdings) renders a single assignment to `ForeverAtlasAlsoOn` in `Generated/AlsoOn.lua`. The packaged fallback is exactly `ForeverAtlasAlsoOn = { schema = 1 }` followed by a newline. It is not a SavedVariables section.

| Root key | Contract |
| --- | --- |
| `schema` | `1`. |
| `scope` | Same shape and limits as item recommendations; `market` must be `also-on`. The account provides the data; the exact character key and build bind the export to its intended login. |
| `generatedAt`, `expiresAt` | Whole UTC Unix seconds with `generatedAt <= now < expiresAt` and a lifetime of at most 24 hours. |
| `characters` | Dense array of up to eight names, at most 64 UTF-16 code units per name. No controls, markup or line separators. Owners refer to this array by its 1-based index. |
| `items` | Dense array of up to 100 unique positive 32-bit item IDs: `{ itemId, owners }`. Each `owners` array has one or more rows `{ characterIndex, observedAt, bags?, bank?, mail?, auction? }`, at most one per character. At least one location count is required. Counts are positive 32-bit integers and represent observed item units, not stacks or listings. Missing locations are unknown, not zero. |

Only the selected character's imported workspace account contributes, excluding that character and demo data. The app takes up to eight other roster characters by most recent character observation (ties by stable character ID) and up to 100 items by newest owner timestamp (ties by item ID). Each owner's `observedAt` is the oldest timestamp of the counts shown on that row. At export the app skips undated, future-dated or more-than-24-hour-old location evidence; the addon hides a row when its oldest observation becomes more than 24 hours old. A count is a snapshot, possibly partial; mail or auction counts are not available bag stock. Empty arrays are valid when there is no usable evidence.

While matched and current, the cache adds up to four `Also on` rows to an item's tooltip. The addon checks the live account, character key and build and suppresses rows matching the player's live name as a fallback. The stock tooltip setting applies. The line is hidden while Syndicator, BagSync, Altoholic/DataStore, Alts Forever, ArkInventory or Bagnon/BagBrother is loaded. There is no polling or gameplay automation. Live tooltip behavior on Forever remains unverified.

## Goals cache

[Addon Goals v1](addon-goals-v1.md) uses the same local producer and exact account, character and build checks. The Connector replaces `Generated/Goals.lua`, and the addon shows open goals and text-only next steps for the matched character plus workspace-wide goals. The cache expires after 24 hours.

## Original scoped plan shape

Unknown fields, unsupported schema, malformed entries, mismatched active account/character/build and expired/future-dated data are rejected. Timestamps are whole UTC Unix seconds. Plain text must be nonblank, contain no ASCII control characters or WoW markup delimiter (`|`), and meet the specified byte limit. Producers should normalize valid UTF-8 and strip invisible formatting and direction overrides. ID/code fields are ASCII letters/digits, `_` or `-`, at most 64 bytes; item/recipe IDs are positive 32-bit integers. All prices are integer copper per item, not floating point. Confidence is `low`, `medium` or `high`.

| Root key | Contract |
| --- | --- |
| `schema` | `1`. |
| `scope` | `{ accountToken, characterKey, gameBuild, market }`. The first two are exact opaque local SavedVariables keys (≤128 bytes each); never publish them. `gameBuild` (≤80) must exactly match the known live addon build string. `market` (≤96) is the authorized companion market label for this dataset; no client realm inference or cross-market fallback. |
| `issuedAt`, `expiresAt`, `importedAt?` | `issuedAt <= now < expiresAt`; lifetime at most 30 days. `importedAt`, if present, acknowledges actual companion import at or before issuance. |
| `source`, `model`, `planId` | Source label (≤96), model/version label (≤48) and plan ID. Use a new `planId` for materially changed guides. |
| `actions` | Dense ordered array of up to 12 `{ title, reasonCode, reason, confidence, prerequisite?, assumption?, alternative? }`. Title ≤96; reason ≤240; optional text ≤160 apiece. `reasonCode` is an ID/code. |
| `steps` | Dense ordered array of up to 60 `{ id, title, itemId?, quantity?, prerequisite? }`. `id` is a unique code within this plan, title ≤96, optional prerequisite ≤160. Item ID and quantity (1–100,000) appear together. Steps are for the scoped character; manual checkbox only. No waypoints or executable actions in v1. |
| `items` | Map keyed by item ID, up to 1,000 rows. Fields are optional: `{ vendorCopper, marketNetCopper, disenchantCopper, transfer, reservation, upgrade, upgradeConfidence }`. Vendor and DE are nonnegative 32-bit integers; market net is signed 32-bit. Transfer, reservation and upgrade are plain labels (≤140 bytes each). An upgrade requires its confidence value. Estimates are cached, not realized sales. |

Example using synthetic identifiers and times (it will not match a real install):

```lua
ForeverAtlasRecommendations = {
    schema = 1,
    scope = {
        accountToken = "demo-account",
        characterKey = "demo-character",
        gameBuild = "Example (100)",
        market = "Demo market (not live)",
    },
    issuedAt = 1900000000,
    expiresAt = 1900003600,
    source = "Synthetic fixtures",
    model = "example-1",
    planId = "demo-1",
    actions = {
        { title = "Review materials", reasonCode = "CHECK_STOCK", reason = "Verify your bag count first.", confidence = "low" },
    },
    steps = {
        { id = "check-1", title = "Count cloth", itemId = 4306, quantity = 8 },
    },
    items = { [4306] = { vendorCopper = 100, marketNetCopper = 200 } },
}
```
