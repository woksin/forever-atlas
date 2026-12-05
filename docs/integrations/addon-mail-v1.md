# Cached mail plan v1

1. In **Inventory → Mail routing**, select the source character and enter its exact local addon character key. Under **Addon mail export**, click **Send to addon** to download `mail.json`. The app recomputes the plan from workspace observations and rules; demo and non-addon identities cannot export. Keep the download private.
2. Set `mailInputRoot` to the approved absolute directory for the download and `mailScope` to the exact exported `scope` in the [Connector configuration](connector.md). Configure the paired `workspaceId`, approved `wowRoots`, and installed `addonDirectory`. The installed TOC must declare `Generated/Mail.lua`.
3. Run `Connector write-mail --from mail.json` (a path relative to `mailInputRoot`). The offline writer checks scope, time and shape, rejects links and paths outside the configured roots, escapes Lua data literals, and atomically replaces only `Generated/Mail.lua`. It does not change SavedVariables or reload the game.
4. Reload manually. In `/fatlas` → **Settings**, enable **Mailbox mail plan helper** (off by default) and open a mailbox. The **Hub** shows the cache status even with the helper disabled.

## Data contract

All fields shown are required, with no other fields allowed. The JSON is limited to 256 KiB. The addon ships an empty `ForeverAtlasMail = { schema = 1 }` placeholder; release packaging refuses to include a replacement cache.

```json
{
  "schema": 1,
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
    { "destination": "Samplealt", "itemId": 2589, "name": "Linen Cloth", "quantity": 14, "status": "ready" }
  ]
}
```

- As with [Sell](addon-sell-v1.md), UTC Unix integer seconds satisfy `0 < generatedAt <= now < expiresAt <= 253402300799`, with a lifetime of at most six hours. For a nonempty plan the app additionally caps expiry at seven days after the oldest observed source container; if any observed source container is stale, undated or future-dated it refuses the export. Unobserved containers remain unknown.
- The Connector requires a nonzero workspace GUID matching configuration and an exact match to `mailScope`. The addon checks the shape, then matches `accountAlias` to the local account token, `characterKey` to the live character key and `build` to the live build. The client has no independent workspace pairing. Plain text limits are 120 UTF-16 code units for account alias, character key and destination, 40 for build, and 180 for item name. No blank strings, control, format, private-use, unassigned, line or paragraph separator characters, or WoW markup delimiter (`|`). A destination that cannot be copied as observed is refused, not rewritten.
- Accepts 0–300 rows, with each `(itemId, status)` pair unique. Item IDs are positive signed 32-bit integers and quantities are positive integers up to `9007199254740991`. The app refuses oversized plans rather than truncating them. An empty export can replace a previously installed plan. Names come from the item catalog when available, otherwise `Item <id>`.
- Status is exactly `ready`, `bound` or `binding-unknown`, based on the observed stacks. Only `ready` means the plan routes that quantity. Bound and binding-unknown are for inspection. Gear-set and scope-blocked lines stay in the app. Quantities include observed bags and bank after the keep amount (the largest of the rule's amount, the workspace reserve and the character's restock target) and, for a plan-reagent rule, at most what the plan still needs, not withdrawal instructions or a live remainder; partial observations are lower bounds.

## In-game behavior and verification

The panel closes with the mailbox and checks scope and expiry while open. It shows cached quantities separately from live counts by item ID, including a lower-bound label for a partial bag scan. Click a row to locate one live bag stack with the same item ID and binding state. If bags are disabled, unreadable or no matching stack can be highlighted, the panel says so. Bank contents may need withdrawing first. Ready rows expose the recipient in a separate, selectable edit box when supported; copy from it and paste manually into the game's mail UI. If the copy field is unavailable, the name is still listed. Atlas does not fill any mail field, pick up items, attach anything, set COD or send mail. Verify the actual recipient, quantity and stack before sending.

New observations and rule changes do not revoke an installed plan. Re-export and replace it, or restore the empty placeholder and reload. Do not share private JSON or generated caches.

Live Forever behavior has not been verified: `MAIL_SHOW`/`MAIL_CLOSED`, `MailFrame`, a `C_Timer.After` retry for a frame loaded on demand, frame and edit box methods/templates, the bag event and container API variants (including `isBound`), `OpenBag` and Blizzard bag widget IDs, and the live build/identity reads and clock all use guards. Legacy or hidden binding values stay unknown. The panel highlights Blizzard's bag slots; it does not hook third-party bag or mailbox addons. Outgoing mail observation is a follow-up: the successful-send event alone does not supply or reliably correlate the pre-send recipient and attachments, so this release records no outgoing mail.
