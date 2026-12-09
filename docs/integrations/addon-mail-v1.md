# Cached mail plan v2

1. In **Inventory → Mail routing**, select the source character and enter its exact local addon character key. Under **Addon mail export**, click **Send to addon** to download `mail.json`. The app recomputes the plan from workspace observations and rules; demo and non-addon identities cannot export. Keep the download private.
2. Set `mailInputRoot` to the approved absolute directory for the download and `mailScope` to the exact exported `scope` in the [Connector configuration](connector.md). Configure the paired `workspaceId`, approved `wowRoots`, and installed `addonDirectory`. The installed TOC must declare `Generated/Mail.lua`.
3. Run `Connector write-mail --from mail.json` (a path relative to `mailInputRoot`). The offline writer checks scope, time and shape, rejects links and paths outside the configured roots, escapes Lua data literals, and atomically replaces only `Generated/Mail.lua`. It does not change SavedVariables or reload the game.
4. Reload manually. In `/fatlas` → **Settings**, enable **Mailbox mail plan helper** (off by default) and open a mailbox. The **Hub** shows the cache status even with the helper disabled.

## Data contract

New downloads use schema 2. The Connector and addon still accept a current schema-1 cache containing the original three statuses and no keep, plan or outgoing-mail details. The JSON is limited to 256 KiB. The addon ships the unchanged empty `ForeverAtlasMail = { schema = 1 }` placeholder; release packaging refuses to include a replacement cache.

```json
{
  "schema": 2,
  "generatedAt": 1786021200,
  "expiresAt": 1786042800,
  "scope": {
    "workspaceId": "11111111-1111-4111-8111-111111111111",
    "accountAlias": "22222222-2222-4222-8222-222222222222",
    "characterKey": "character-key-example",
    "market": "mail",
    "build": "1.16.1 (12345)"
  },
  "items": [
    { "destination": "Samplealt", "itemId": 2589, "name": "Linen Cloth", "quantity": 4, "status": "reserve-held", "keepReason": "reserve", "keepNote": "First Aid", "planName": "Tailoring", "neededByPlan": 20, "sentFromBags": 6 },
    { "destination": "Samplealt", "itemId": 2589, "name": "Linen Cloth", "quantity": 14, "status": "ready", "keepReason": "reserve", "keepNote": "First Aid", "planName": "Tailoring", "neededByPlan": 20, "sentFromBags": 6 }
  ]
}
```

- As with [Sell](addon-sell-v1.md), UTC Unix integer seconds satisfy `0 < generatedAt <= now < expiresAt <= 253402300799`, with a lifetime of at most six hours. For a nonempty plan the app additionally caps expiry at seven days after the oldest observed source container; if any observed source container is stale, undated or future-dated it refuses the export. Unobserved containers remain unknown.
- The Connector requires a nonzero workspace GUID matching configuration and an exact match to `mailScope`. The addon checks the shape, then matches `accountAlias` to the local account token, `characterKey` to the live character key and `build` to the live build. The client has no independent workspace pairing. Plain text limits are 120 UTF-16 code units for account alias, character key and destination, 40 for build, and 180 for item name. No blank strings, control, format, private-use, unassigned, line or paragraph separator characters, or WoW markup delimiter (`|`). A destination that cannot be copied as observed is refused, not rewritten.
- Accepts 0–300 rows including reserve-held rows, with each `(itemId, status)` pair unique. Item IDs are positive signed 32-bit integers and quantities are positive integers up to `9007199254740991`. The app refuses oversized plans rather than truncating them. An empty export can replace a previously installed plan. Names use the observed item catalog first, then the plan's restock target names, and finally `Item <id>` if neither name fits.
- Each row requires `destination`, `itemId`, `name`, `quantity` and `status`. Status is `ready`, `bound`, `binding-unknown` or `reserve-held`. Only `ready` means the plan routes that quantity. Bound and binding-unknown are for inspection. A reserve-held row shows the source's allocated share even if there is nothing left to route. It is not an instruction to mail that stock to the rule's destination. Gear-set and scope-blocked lines stay in the app.
- The optional `keepReason` is `rule`, `reserve` or `restock`, whichever set the largest keep amount; it is `reserve` on reserve-held rows. `keepNote`, when present, is the reserve earmark and requires `keepReason: "reserve"`. An optional `neededByPlan` gives the plan's remaining need after the destination's observed holdings, before allocation to any source. It is a nonnegative integer up to `9007199254740991` (zero is meaningful). `planName` may accompany it; when no usable name remains, the panel shows unnamed plan need. Names and earmarks are cleaned and, if necessary, shortened with an ellipsis. `keepNote` and `planName` are limited to 111 and 64 UTF-16 code units respectively, so each formatted reason fits within 120 UTF-16 units.
- Optional `sentFromBags` is the positive quantity already deducted from a strictly older source bag snapshot for observed outgoing mail ([ADR 0132](../decisions/0132-addon-outgoing-mail.md)). This per-item quantity can appear on several rows and must not be added across rows or subtracted again. It is not proof of delivery and does not count as stock held by the recipient. The adjustment never touches bound or bank stock or a bag snapshot taken in the same second as the send.
- No other fields are allowed. Cached routing quantities reflect observed bags and bank after any outgoing deduction and applicable keep amount and plan cap. They are not withdrawal instructions or a live remainder; partial observations are lower bounds.

## In-game behavior and verification

The panel closes with the mailbox and checks scope and expiry while open. It shows cached quantities and their keep, plan and outgoing-mail context separately from live counts by item ID, including a lower-bound label for a partial bag scan. Click a binding-status row to locate one live bag stack with the same item ID and binding state; reserve-held rows do not highlight bags or offer a recipient. If bags are disabled, unreadable or no matching stack can be highlighted, the panel says so. Bank contents may need withdrawing first. Ready rows expose the recipient in a separate, selectable edit box when supported; copy from it and paste manually into the game's mail UI. If the copy field is unavailable, the name is still listed. Atlas does not fill any mail field, pick up items, attach anything, set COD or send mail. Verify the actual recipient, quantity and stack before sending.

New observations and rule changes do not revoke an installed plan. Re-export and replace it, or restore the empty placeholder and reload. Do not share private JSON or generated caches.

Live Forever behavior has not been verified: `MAIL_SHOW`/`MAIL_CLOSED`, `MailFrame`, a `C_Timer.After` retry for a frame loaded on demand, frame and edit box methods/templates, the bag event and container API variants (including `isBound`), `OpenBag` and Blizzard bag widget IDs, and the live build/identity reads and clock all use guards. Legacy or hidden binding values stay unknown. The panel highlights Blizzard's bag slots; it does not hook third-party bag or mailbox addons. The schema-2 write, reload and display flow and wrapped row layout have not been verified in the live client.
