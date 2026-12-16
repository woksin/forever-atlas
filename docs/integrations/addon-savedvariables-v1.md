# Forever Atlas addon SavedVariables v1

**Unverified in a live Forever client.** This is the data contract for manual import, not a live protocol. `/fatlas export` increments `exportGeneration` and stamps `exportedAt`. The game writes `WTF/Account/<account>/SavedVariables/ForeverAtlas.lua` on logout or `/reload`; the addon cannot flush the file itself. Run the command again before importing a new observation batch.

The generated [sell hints](addon-generated-data-v1.md#sell-hints-cache), [alt holdings](addon-generated-data-v1.md#alt-holdings-cache) and [Agenda](addon-agenda-v1.md) caches travel in the other direction (app to addon) and are not stored in SavedVariables.

The optional Agenda login panel uses the local `settings.agendaLoginPanel` boolean (absent means off) and `settings.agendaLoginPanelShownAt` (Unix seconds at last display, for the 60-second account-local rate limit). Neither is imported as character evidence. An older `agendaLoginNotice` setting no longer enables a chat count and does not opt the user into the panel. The SavedVariables schema stays `1`.

## Example

```lua
ForeverAtlasDB = {
  schema = 1, addonVersion = "0.1.0", accountToken = "ac_58201d",
  deviceId = "fa-dev-7c2b8e", exportGeneration = 7,
  gameBuild = "1.x.y (12345)", exportedAt = 1764849600,
  characters = {
    ["Player-1234-00000001"] = {
      name = "Aelindra", class = "Mage", race = "Human", level = 60,
      faction = "Alliance", region = "Unknown", ruleset = "Unknown", -- "Hardcore" when reported; otherwise choose in Atlas
      observedAt = 1764849300,
      sections = {
        bags = { completeness = "complete", observedAt = 1764849300, items = {
          { itemId = 13463, location = "bag:0:1", quantity = 12 },
        } },
        bank = { completeness = "unknown" },
        equipment = { completeness = "complete", observedAt = 1764849300, slots = {
          { slot = 16, itemId = 19356 },
        } },
        professions = { completeness = "partial", observedAt = 1764849300, skills = {
          { professionKey = "alchemy", skill = 285, maxSkill = 300 },
        } },
        money = { completeness = "complete", observedAt = 1764849300, copper = 423000 },
      },
    },
  },
}
```

## Fields

| Scope | Contract |
| --- | --- |
| Root | `ForeverAtlasDB` is a literal table. `schema` must be the number `1`. `addonVersion` and `gameBuild` are source metadata. `accountToken` and `deviceId` are stable, locally generated identifiers, not credentials. `exportGeneration` is the integer generation counter. `exportedAt` is Unix seconds (UTC). |
| `characters` | Table keyed by a player GUID when available, otherwise a randomly generated, persisted per-character token. The fallback token is stored separately in the game's per-character SavedVariables; it is used as a key, not read as an extra import file. |
| Character | `name` and identity `observedAt`; `class`, `race`, `level` and `faction` may be absent. Missing or unknown `region` and `ruleset` normalize to `Unknown`. The addon reports `ruleset` as `Hardcore` when `C_GameRules.IsHardcoreActive()` returns true, otherwise as `Unknown`, chosen in the app. There is no realm inference or identity matching by character name. |
| `sections` | Optional `bags`, `bank`, `equipment`, `professions`, and `money` tables, plus the extensions below. Each present section has `completeness` (`unknown`, `partial`, or `complete`). `observedAt` is the section's own Unix timestamp; it is required for `complete` and optional otherwise. |
| `bags` / `bank` | `items` entries have integer `itemId`, string `location` (for example `bag:0:1` or `bank:-1:1`), and positive integer `quantity`. Optional boolean `suffixFree` is `true` when the item link has no random suffix, `false` when it has one, and omitted when unknown. Optional boolean `bound` (added after addon 0.2.1) is the `isBound` value the client reported for that stack: `true` when bound to the character, `false` when not, and omitted when unknown. It is omitted on clients without `C_Container.GetContainerItemInfo`, when that call leaves the field out or hides it, and in every export from an older addon. An omitted `bound` is never unbound. Since 0.2.19, positive bag-slot tooltip evidence can also mark `bound = true`; see below. The root `schema` stays `1`; a bag or bank section keeps its earlier rows until it is next captured, so one export can mix rows with and without the field. Whether the Forever client reports `isBound` has not been verified. See [ADR 0128](../decisions/0128-observed-item-binding.md). No item links or secret values. |
| `equipment` | `slots` entries have numeric `slot` and `itemId`. Optional per-slot `durabilityCurrent` and `durabilityMaximum` are exported together when readable (`0 <= current <= maximum`, maximum positive). Optional `enchantId` is the numeric second field of the item string (0 for a zero or empty field; omitted when unreadable or unparseable). Optional `itemLevel` is a positive integer reported by `GetDetailedItemLevelInfo`, only when that API is available and returns a readable level. Optional `suffixFree` has the same meaning as for bag and bank items. No links are exported. Optional `emptySlots` lists distinct observed empty slot numbers (0–30), disjoint from `slots`; an empty list means no empties were observed, while omission means no empty-slot evidence. |
| `professions` | `skills` entries have `professionKey`, numeric `skill`, and optional `maxSkill`. The addon reports this section as partial. |
| `money` | `copper` is a nonnegative integer when known; omitted or `nil` is unknown, not zero. |

Absence is not an explicit unknown observation, and neither means known empty. A never-observed bank is `{ completeness = "unknown" }`, without an `items` array or observation time. A completely observed, empty inventory has `items = {}`. The addon only reads the bank while open; previously observed data is a snapshot, not evidence that the bank is still current.

Equipment reads use the client’s equipped-slot bounds (at most 31 slots), with equipment changes, durability updates and merchant close coalesced by the observer queue. `complete` refers to slot occupancy, not coverage by the optional durability or item-link APIs. In a partial snapshot, unlisted slots are not known empty. Older exports without the audit fields remain valid; unknown durability and enchants are not interpreted as zero. Imports preserve these fields on the character's existing `EquipmentObserved` snapshot. Live Forever client behaviour has not been verified.

## Repair quote and per-slot durability (B-408)

The equipment timestamp dates every guarded durability reading in that snapshot. Updated captures mark the readings with `durabilityUnverified = true`. When the player opens a merchant that reports it can repair, the guarded `MERCHANT_SHOW` observer may write `repairQuote = { version = 1, completeness = "complete", observedAt = <Unix seconds>, copper = <total>, unverified = true }`. Copper is a nonnegative safe integer; zero is a valid observed quote if the client reports no repairs needed. An unavailable or inconsistent quote or a non-repair merchant leaves the previous quote untouched. One quote per character is retained. The addon never opens or interacts with merchants, submits a repair, or sells an item.

In normalized account export JSON, this is optional `sections.repairQuote: { observedAt, copper }`; `observedAt` is an ISO instant after the Unix epoch. All such readings are treated as unverified client data regardless of the Lua markers. The app brackets the last quote for display, not the cost of present equipment damage. Without a quote the cost is unknown.

## Bags and bank capacity (section version 2)

The root `schema` stays `1`. Captured `bags` and `bank` sections now write `version = 2` and may include `capacity` next to the existing `items`, `completeness` and `observedAt` fields. An absent version or version 1 is still an item observation. Unknown versions do not supply capacity. A bank capture runs only while the bank is open; an export with no bank capacity has no evidence of its size or free space.

```lua
capacity = { complete = false, containers = {
  [1] = { id = 0, slots = 16, freeSlots = 7 },
  [2] = { id = 1, slots = 12, freeSlots = 2, bagItemId = 22250, bagSubclass = 2 },
} }
```

- Carried storage uses IDs `0`–`4` and `-2` for the keyring when present. Bank storage uses `-1` and `5`–`11`. Each ID appears at most once; each section has at most eight capacity rows. An observed unequipped bag may have `slots = 0`; an unreadable container is omitted, not assumed to have zero slots.
- `slots` is bounded to `0`–`480` per row. `freeSlots`, when known, is `0`–`slots`; it comes from the existing slot scan or the guarded free-slot API. Unknown is omitted. `bagItemId` and `bagSubclass` are optional evidence for equipped bag objects; class-1 subclass `0` means a general-purpose bag. No bag subclass is inferred from its name or contents. Forever client reporting for the free-slot, equipped bag item, subclass and keyring APIs is unverified.
- Each nonempty container row can include `bagFamily`, an unsigned 32-bit mask from the guarded free-slot API. `0` means general-purpose; a missing mask on an equipped bag stays unknown. The keyring remains separate. Family masks and availability are unverified on Forever.
- `capacity.complete` covers the container list, not the `items` or free-slot fields. A section total is known only with complete container coverage, and the free-slot total also requires a known `freeSlots` for each container. Capacity uses the enclosing section's timestamp, which is required when capacity is present. Bags and bank age independently.
- An occupied slot already has its stack count in `items[].quantity` and its slot identity in `items[].location`. No duplicate stack array or empty-slot rows are written. The occupied-item scan remains capped at 480 slots per section. Keyring capacity does not add keyring items to storage holdings.

## Vendor price in bag and bank snapshots (B-409)

Version 2 `bags` and `bank` sections may add `items[].vendorSellCopper`, a nonnegative safe integer per item reported in `GetItemInfo`'s `sellPrice` result when item data is cached. The existing `quantity` gives the number of items in that stack and the section's `observedAt` dates the reading. With the item details observer and price API available, updated snapshots mark this data with `vendorPricesUnverified = true`. Zero is an explicit zero value; omission means unknown. No price is copied from another snapshot, location, or item catalog. When available, the cache probe skips uncached items; otherwise the guarded read only uses a price it receives immediately. Bank values are only captured while the personal bank is open.

Normalized account export JSON uses the same optional `vendorSellCopper` item field on dated `bags` / `bank` sections of partial or complete coverage. Older snapshots without the field remain readable and their vendor prices are unknown. These prices do not supply the app's separate item catalog or auction flip floors.

## Optional v1 mount journal evidence

`characters[key].sections.mounts` uses `completeness = "partial"`, an `observedAt` Unix timestamp and `ownedMountJournalIds` (1–512 distinct positive 32-bit integers). The canonical JSON section uses the same fields with a UTC timestamp. Absence is valid in v1.

The candidate API contract is `C_MountJournal.GetMountIDs()` returning an array of journal IDs, and `GetMountInfoByID(id)` returning boolean `isCollected` at position 11 and the matching `mountID` at 12. The observer reads at most the first 512 entries on world entry or a new-mount event. Only explicit `true` with the ID echo is evidence; this is not a spell ID, item ID, display index or usability check. No journal filters, selection or summons are changed. Availability and signature in the actual Forever client are **unverified**. There is no legacy fallback.

A missing API, unreadable value, empty scan or absent ID cannot establish non-ownership. The observer writes only positive snapshots; a previous snapshot may remain, with its original time. The observing character and addon account token identify the source, **not** the in-game scope of the collection. Neither character-only nor account-wide ownership is verified.

## Bag binding and group-loot trade windows (B-533)

From addon 0.2.19, a dated bag `items` row can add `binding?` (`soulbound`, `bindOnEquip`, `bindOnUse`, or `account`) and `tradeWindow? = { remainingSeconds, readAt }`. `readAt` is UTC Unix seconds, no later than the section time. `remainingSeconds` is a positive integer no greater than 7,200 (two hours), derived from the rounded duration shown by the client. Missing kind or duration means unknown, not unbound or expired. The binding and trade line must come from the actual slot tooltip outside combat, not from a generic item template. Unsupported APIs, unreadable text and unrecognized localized formats do not produce a duration. Neither tooltip text nor party information is exported. Bank rows do not gain these fields.

The normalizer drops unrecognized binding kinds and invalid trade windows without dropping the stack. Valid `readAt` values become ISO 8601 timestamps. Import reuses the existing `inventory-section-observed` event and workspace erasure path. Soulbound/account binding or evidence of an observed group-loot trade window marks the stack restricted for mail, generic transfers and auction listing advice; a recognized trade line restricts the stack even if its duration is unreadable. The Agenda deadline is an estimate from this snapshot, not a live trade check. No slot, tooltip or item ID is used to track eligibility across captures. Root and bag schema versions do not change. See [ADR 0333](../decisions/0333-observed-bag-binding-and-group-loot-trade.md).

## v1 optional extension: `quests`, `reputation`, `attunements`

The importer reads these three optional `sections` tables for Progression (M7). `schema` stays `1`, and absence emits nothing. The addon exports partial `quests` and `reputation` snapshots for the current character when it can read them. The following example shows importer input with synthetic fixture IDs and keys; it is not an example of addon-observed quest history or attunement state.

```lua
quests = { completeness = "partial", observedAt = 1764849300,
  completed = { 9910001, 9910002 }, completedObservedAt = 1764849200,
  active = { 9910003 }, activeObservedAt = 1764849300 },
reputation = { completeness = "partial", observedAt = 1764849300, factions = {
  { factionId = 9920001, standing = 5, value = 1800, max = 6000 },
}, standings = {
  { name = "Fixture Vanguard", standingId = 5, barMin = 3000, barMax = 9000, barValue = 4800,
    isHeader = false, factionId = 9920001 },
  { name = "Fixture Outriders", standingId = 4, isHeader = false },
} },
attunements = { completeness = "partial", observedAt = 1764849300, attunements = {
  { key = "fixture-vault-key", state = "inProgress" },
} },
```

| Section | Contract |
| --- | --- |
| `quests` | `completed` and `active` are optional arrays of nonnegative integer quest IDs (game IDs), indexed from 1, at most 50,000 entries each. Anything else is rejected. The normalizer leaves omitted arrays unset unless the legacy fallback below supplies `active`. Optional `activeNames` contains up to 200 rows with a positive `questId` and a readable `name` of at most 256 characters. Optional `activeObservedAt` and `completedObservedAt` are UTC Unix seconds for their respective lists. Observation events carry empty lists for unset arrays, so use `partial` when coverage is incomplete. |
| `reputation` | Optional `standings` holds up to 200 visible rows with `name?`, `standingId?`, `barMin?`, `barMax?`, `barValue?`, `isHeader?`, and `factionId?`, as returned by the client. A row needs a readable name or ID. `factions` remains the v1 goal-tracking list: integer `factionId`, optional `standing` (1 to 8: Hated through Exalted), and optional `value` and `max` (progress inside the current standing). A missing or out-of-range `standing` normalizes to Unknown. |
| `attunements` | `attunements` entries have a string `key` and optional `state`: `complete`, `inProgress`, or anything else/absent as Unknown. |

The addon scans up to 200 visible entries per list. `quests.active` reports visible quest log IDs, including quests ready to turn in; quest log status is not completion history. `quests.completed` comes only from the client's completion history (`C_QuestLog.GetAllCompletedQuestIDs`, otherwise `GetQuestsCompleted`): distinct positive IDs in ascending order, at most 20,000, reread on world entry and after a turn-in. When an API returns no readable data, that list retains its previous snapshot and time if one exists; otherwise it is omitted. An empty array means the API listed no readable IDs. The section stays `partial`. Older files without per-list observation times retain unknown times for the individual lists. Older addon snapshots used `quests.quests` rows (`questId`, optional `complete`). In a partial section, the importer reads those IDs as active if `active` is absent; the rows must contain positive integer IDs, and the readiness flag is ignored. An explicit `active` array takes precedence, even when empty. Missing IDs in a partial snapshot are not evidence that a quest is incomplete.

For reputation, `standings` is a partial view of up to 200 visible entries. The addon uses the reputation APIs (`GetNumFactions` and `GetFactionInfo` on Classic, or their `C_Reputation` counterparts where available) without opening collapsed rows. Header rows and entries without an ID may be retained. Bar values in `standings` are raw coordinates, not caps or goals; an absent ID stays absent and is not inferred from a name. The app lists non-header standings separately from the goal tracker, which only matches by numeric ID.

For the existing `factions` list, the addon exports in-standing progress only when it can read a consistent current standing and bar range: `value` is the current bar position minus the lower threshold, and `max` is the span from lower to upper threshold. Both are omitted when these readings do not establish a range. Older rows may include an ignored `name` and a raw bar position in `value` without `max`. For v1 compatibility the number is still accepted and can be displayed as supplied. The importer cannot rebase it without thresholds, and the number alone cannot support a remaining-to-goal estimate. Capture a fresh snapshot for in-standing progress. Progression matches factions by numeric ID only: uncatalogued IDs remain uncatalogued, and fixture names and keys are not aliases for real factions.

The addon does not export `attunements`. It ships no table of attunement quest IDs, because those IDs are unverified in the Forever client. Attunement state can be derived in the app from `quests.completed` once a verified catalog defines the final-step quests. The importer still accepts explicit attunement rows from other sources. A missing observation stays unknown; in the app, observed quest activity and manual quest-step marks do not establish attunement state.

Import emits one event per present section (`QuestStateObserved`, `ReputationObserved`, `AttunementStateObserved`). `ReputationObserved` carries `standings` when present and is appended to the character's event source.

## Own observer error ledger (B-452)

`characters[key].sections.observerErrors` is optional: `{ version = 1, completeness = "partial", observedAt, rows }`.
Rows are `{ observer, message, count, firstAt, lastAt, addonVersion?, clientBuild? }`. Times are Unix seconds; `firstAt <= lastAt <= observedAt`. Each character retains up to 32 distinct observer IDs in order of last recorded failure, evicting the least recently written entry first. Counts saturate at 1,000,000 per retained row. The versions identify the most recent failure in the row and are omitted if unavailable or not numeric (dots are allowed for addon versions).

The guarded runner classifies failure text into `Restricted client value` or `Observer raised a Lua error`. It never saves the original error, a substring, a stack trace, an API argument, a path, a player or realm name, or other addons' errors. Failures before identity are staged in memory and are not exported if the client never identifies a character in the session. An absent section does not mean that every observer succeeded. An API call deliberately treated as unavailable by an existing adapter is not a thrown observer failure.

The importer validates the fixed observer IDs (with `probe:` for Atlas capability checks), messages, version format and bounds. It records the newest reported ledger separately from actual section observations and preserves it in portable workspace snapshots. A recorded error can explain a coverage gap; it is not proof of missing data, and later successful captures do not erase the history. See [ADR 0227](../decisions/0227-own-addon-diagnostics.md).

## Optional v1 client build observation

`characters[key].sections.clientBuild` is a partial observation of the active character's client, with an `observedAt` timestamp. Its optional fields are:

| Field | Source | Type |
| --- | --- | --- |
| `version`, `build`, `date` | First three returns of `GetBuildInfo` | Strings (up to 32 bytes each in addon output) |
| `tocVersion` | Fourth return of `GetBuildInfo` (Interface number) | Positive integer |
| `realm` / `normalizedRealm` | `GetRealmName` / `GetNormalizedRealmName` | Strings (up to 128 bytes each in addon output) |
| `portal` | `GetCVar("portal")` (or `C_CVar.GetCVar`) | String (up to 32 bytes in addon output) |
| `projectId` | `WOW_PROJECT_ID` | Positive integer |
| `hardcoreActive` | `C_GameRules.IsHardcoreActive` | Boolean |
| `seasonActive` / `activeSeasonId` | `C_Seasons.HasActiveSeason` / `C_Seasons.GetActiveSeason` | Boolean / nonnegative integer |

All calls are guarded. Missing APIs and blank, unreadable or unexpected values leave the corresponding fields absent; `false` and season ID `0` are retained when reported. API availability and values on Forever, Classic Era and Anniversary are unverified.

The app records this section as `ClientBuildObserved` on the character's event source, and shows reported values and observation age under **Data coverage → Client build**. The Addons compatibility center links to these facts. These are probe readings only: the app neither classifies the client nor assigns a ruleset or flavor from them. The root `gameBuild` string still describes the exporting client; it is not backfilled onto historical characters with no `clientBuild` section. Older v1 observations with no probe fields remain valid.

## Guild bank reference

`sections.guildBank` is optional (`version = 1`, `completeness = "partial"`). Its `observedAt` is the last section update in Unix seconds. `guildName` and tab `name` are plain text (up to 128 characters). `tabs` contains at most eight viewed tabs. Each has a unique `tabIndex` (1–8), its own `observedAt`, and a `stacks` table of at most 98 rows with unique `slot` (1–98), positive `itemId` and positive `quantity`. An empty `stacks` table describes a viewed tab with no visible items at that time. A missing tab carries no evidence.

This section is reference-only, independent of `bank` and all owned inventory. It contains no guild money, logs or roster data. The existing `clientBuild.hardcoreActive` boolean is a client-reported flag; omission means unknown and does not imply an eligibility decision.

## Import mapping and parser boundary

The normalizer reads `ForeverAtlasDB` and derives batch ID `addon:<deviceId>:<exportGeneration>`. It maps `accountToken` to the account alias and uses the first 32 hex characters of SHA-256 of the addon character key as the opaque source key. Unix timestamps convert to UTC. The importer ignores unknown keys and reports warnings; other schema numbers are rejected (`unsupported addon schema N; update Forever Atlas`).

The companion parses Lua as bounded literal data; it never executes it. Accepted values are strings, numbers, booleans, `nil`, and tables in top-level assignments. Function calls, concatenation, identifiers used as values, and duplicate top-level names are rejected. Limits include 16 MiB input, depth 32, strings up to 64 KiB, 500,000 entries total, 100,000 per table, and 64 characters per number literal. The addon does not read credentials, import data over the network, or store item links. Share only consented, redacted fixtures; character observations can still identify a player.

## v1 optional extension

Addon 0.2 adds fields without changing schema number `1` or the original fields. The importer normalizes identity, bags, bank, equipment, professions and money, plus supported optional sections including `mail`, `outgoingMail`, `auctions`, `auctionMail` and `talents`. Unrecognized fields are ignored and may be reported as warnings. New readers must opt into extension decoding; do not assume these rows have been imported or reconciled. Missing fields, unknown fields and incomplete snapshots must not be treated as zeros, confirmed trades or complete account-wide totals.

| Optional character section | Payload in addition to `completeness` and `observedAt` |
| --- | --- |
| `mail` | `items`: v1 item rows with `mail:<inbox index>:<attachment index>` locations; mailbox open and inbox updated only. No sender, subject or body. `mails` (optional, added after addon 0.2.0): one row per inbox mail that has attachments or attached money, at most 100, `{ attachments, expiresAt?, moneyCopper?, cod?, codCopper?, attachedMoneyCopper? }`. `expiresAt` is the mail's expiry as Unix seconds, derived from the remaining days the client reports at observation (rounded down to the minute) and omitted when unreadable or secret; `moneyCopper` is gold attached to the mail and `cod = true` with `codCopper` marks cash on delivery, both the character's own copper. `attachedMoneyCopper` is optional claimable copper (0–2,147,483,647, including a known zero); it never includes a COD charge. The section's optional `attachedMoneyComplete` is true only if all inbox money fields were readable in the capped scan; an explicit empty list with this flag means no gold was observed. A false flag means partial coverage, and an absent flag on legacy data does not promote `moneyCopper` into an inbox-gold total. A missing list is unknown, not an empty inbox. An unavailable header API omits the list; unreadable rows in a supported scan make the money evidence partial. Header fields are unverified on Forever. Imported as `MailExpiriesObserved`; the agenda shows per character the earliest expiry as "Mail expires", with the snapshot time, and marks it stale when the snapshot is older than three days or the expiry has passed. What Forever does with expired mail (return to sender, delete) is not verified. Inbox indices are snapshot positions, not persistent identities. Imported as a mail inventory section: at most 256 rows, positive `itemId` and `quantity`; `partial` (cut off, secret or unreadable rows) is kept and means a lower bound. Mail is not yet collected, so it is never transferable or workshop stock. A snapshot without `mail` leaves mail unknown, not empty. |
| `auctionMail` | Unversioned/v1 or additive `version = 2`; the root remains schema `1`. Existing `records` are unchanged: `{ id, kind, pending?, itemName?, itemId?, quantity?, bidCopper, buyoutCopper?, depositCopper?, feeCopper?, firstSeenAt, expiresAt }`. `kind` is `sale` (seller invoice) or `purchase` (buyer invoice), with `pending = true` on sale notices whose money has not arrived. `itemId` is read from a purchase attachment only. Sales have `depositCopper` and `feeCopper`; purchases have neither. v2 adds `returns`: `{ id, kind, itemName, itemId?, firstSeenAt, expiresAt }` with `kind = "expired"` or `"cancelled"`. These come from non-replyable mail with an unambiguous localized `AUCTION_EXPIRED_MAIL_SUBJECT` or `AUCTION_REMOVED_MAIL_SUBJECT` match and a readable returned attachment. `itemName` comes from that attachment, never from the subject. An unavailable template is not replaced with hard-coded text. Optional IDs come from guarded attachment-link reads. Neither these globals nor the exact return-mail header/attachment behavior have been verified on live Forever. See [auction mail details](#auction-mail-details). |
| `currencies` | `currencies`: `{ currencyId, name?, quantity, maxQuantity? }` from at most 200 visible currency-list positions, always partial. The observer checks `C_CurrencyInfo` or the legacy global list APIs and writes nothing without supported readers. The legacy reader needs a currency link to identify a row and supplies no maximum. The modern reader keeps a positive maximum when exposed. Explicit zero quantities are valid; omitted currencies, names and maximums stay unknown. The normalizer imports it separately from `money` as canonical `currencyBalances` (`balances` rows, up to 500 distinct positive IDs; UTC `observedAt` when provided). Only a workspace snapshot may provide the original `source`. Client availability and fields on live Forever are unverified. See [ADR 0139](../decisions/0139-character-currencies.md). |
| `recipeVendorSightings` | Optional `version = 1`, partial. `vendors` entries are `{ vendor, zone, at, items }`; item rows are `{ itemId, name?, priceCopper, stock?, hasExtendedCost }`. `stock` is only the nonnegative limited-stock reading (including zero), not availability now. At most 16 vendors, 128 recipe items per vendor. Vendor name plus zone keys the latest snapshot per character. From 0.2.8, optional `merchants` holds ordinary coin-only offers in the same row format, with a separate cap of 16 vendors and 128 items each. Both arrays can include optional `position = { mapId, x, y }` (the player's normalized position when opening the vendor) and optional `bundleQuantity` on items; `priceCopper` is the amount for one bundle. Older rows may omit both. These fields and the reported stock semantics are unverified on live Forever. |
| `professionSkillLines` | Optional `version = 1`; `lines` has up to 64 `{ name, header, skill, maxSkill }` rows under client-reported profession and secondary headers. A collapsed relevant group makes the sample partial. Absent evidence leaves the legacy `professions` section as the fallback; an empty observed array does not. |
| `itemSetProgress` | Optional, dated, `version = 1`, always `partial`. Up to 16 `sets`: `{ name, equipped, total, observedAt, members, bonuses, pieces }`. `members` and `bonuses` are indexed `{ text }` rows. `0 <= equipped <= total <= 20`; the member count equals `total`. Name/member strings are limited to 128 bytes and up to 12 bonus lines to 512 bytes each. `pieces` contains up to 20 distinct `{ itemId, name, equippedSlot?, equipType? }` rows actually read from equipment or bags. `equippedSlot` is 1–19 when observed; `equipType` is optional client text up to 64 bytes. No item links, color escapes or set catalog. Absence is not an empty set list. See [ADR 0338](../decisions/0338-item-set-progress.md). |
| `weaponSkillLines` | Optional dated `version = 1`, always `partial`; up to 96 visible rows `{ name, header, rank, maxRank? }` outside recognized profession headings. Names and headers are client text, up to 96 bytes in the addon. Zero rank is evidence; an unobserved row is not zero. The Forever skill API and heading conventions are unverified. |
| `recipes` | Section `version = 2`; partial `books`: `{ professionKey, observedAt, name?, rank?, maxRank?, recipes }` per opened own Trade Skill or Craft window. Rows: `{ recipeId?, name?, outputItemId?, minMade?, maxMade?, reagents?, difficulty?, readyAt? }`, with at least a recipe ID or a name. Reagents: `{ itemId?, count?, name? }`, where `count` is required per craft, not stock; an empty array means the API returned zero reagents, while omission means unknown. Classic difficulty is `orange`, `yellow`, `green` or `grey` at the book's scan time. `readyAt` is the book time plus the reported remaining seconds (rounded up); omission is unknown, not ready. Unknown values are omitted. Classic profession keys can be localized. Retains up to 8 books per character, 320 recipes per book, and 32 reagents per recipe. The app still accepts version 1 (including no `version` field); legacy books/rows lack the newer fields. |
| `lockouts` | `instances`: `{ name, difficultyId?, difficulty?, locked, extended?, raid?, resetsAt? }` from the client's saved instance refresh. No instance GUID or inferred reset time when the API omits it. |
| `auctions` | `listings`: `{ itemId, quantity, auctionId?, buyoutCopper?, expiresAt? }` from a refresh of the open owner view only. `buyoutCopper` is the listing buyout, not a unit price or observed sale; absence or a disappearing row proves nothing about sales. Imported as own listings: at most 150 rows, positive `itemId` and `quantity`; `auctionId`, `buyoutCopper` and `expiresAt` are optional and, when present, must be positive (nil is unknown, never zero). Completeness is kept. Listed items are not available stock and are not counted again with bags or bank; Inventory shows the time-left bucket (short, medium, long, very long) derived from `expiresAt`. A snapshot without `auctions` leaves listings unknown. |
| `stats` | `values` with any available `strength`, `agility`, `stamina`, `intellect`, `spirit` and `maxHealth`. |
| `talents` | Dated `partial` snapshot with `unspentPoints?` and `tabs` (at most 8): `{ index, name?, pointsSpent?, icon?, background?, talents }`. Each tab has up to 60 observed rows `{ index, name, tier, column, rank, maxRank }`. Indexes, tiers and columns are one-based; ranks are 0 to `maxRank` (at most 20). Points are nonnegative integers; zero is an observed value, not a default. Names are bounded to 128 bytes and texture strings (paths or decimal file IDs) to 260 bytes. |

The talent observer uses the Classic tab and talent APIs on login or supported talent change events. Fields with ambiguous or unavailable returns stay absent. Unspent points use the first result of `UnitCharacterPoints("player")` when available. If the required APIs are missing, no new snapshot is written. Older `loadoutId`/`ranks`-only payloads are not imported. The app keeps the latest snapshot per character without merging old ranks into it or inferring builds.

`?` marks optional fields. Times are UTC Unix seconds. These are observations of client-exposed state, not evidence of universal coverage. Talents, reputation, currencies, recipes and quest rows can be filtered or withheld by the client. Bank is personal storage only; account-wide item totals can be incomplete, stale or overlap across differently timed snapshots. To avoid cutting coverage silently, bounded inventories/listings report partial when capped. `region` is set only for a recognized supported client region value; the client build observation does not infer a ruleset.

| Optional root field | Meaning |
| --- | --- |
| `capabilities` | Boolean flags for detected client entry points (`identity`, `playerGUID`, `region`, `clientBuild`, `realmClock`, `secretValues`, `containers`, `bank`, `equipment`, `money`, `currencies`, `mail`, `outgoingMail`, `auctionInvoices`, `auctions`, `professions`, `recipes`, `recipeCooldowns`, `reputation`, `lockouts`, `quests`, `questHistory`, `mounts`, `stats`, `talents`, `items`, `lootLog`, `playedTime`, `requestTimePlayed`). An available API may still return no data or a secret value. Flags reflect the current client's API checks, not the provenance of every historical character. |
| `eventCalendar` | Optional `{ version = 1, rows = { ... } }`: positive login sightings with `kind` (`holiday` or `world`), `title`, `observedAt`, and `reportedEndAt` (Unix seconds). Empty is unknown. |
| `apiCapabilities` | Optional `{ version = 1, rows = { ... } }`: allowlisted API `group`, `state` (`answered`, `absent`, `empty`), `firstSeenAt`, and `lastSeenAt` (Unix seconds). No API payload or error text; unverified. |
| `journalSequence` / `journal` | Increasing device-local sequence and up to 120 recent records `{ sequence, kind, category, at, characterKey? }`. Journal kinds are `character`, `observation`, `session-running`, `session-paused`, and `session-ended`. Journal rows are markers, not replayable game events. If consumed, use device ID plus sequence as the record identity. |
| `sessions` / `activeSession` | Up to 30 ended sessions and at most one active or paused session. Rows contain `{ id, characterKey, startedAt, endedAt?, elapsedSeconds, runningSince?, rawCopper?, manualCostCopper?, note?, loot, lootCapture?, lootObserved?, lootTruncated?, lootGap?, moneyGap? }`. `loot` is capped at 64 rows `{ itemId, quantity, sourceKind? }`; see confirmed receipts below. Older rows without `sourceKind` are unverified bag gains. `rawCopper` is signed observed net purse movement, not loot income or profit. Explicit costs are separate, not automatically subtracted. Local notes are user-entered, at most 180 plain bytes. Offline and paused intervals are excluded. |
| `items` | Account-wide optional item details: `{ version = 3, byId = { [itemId] = observation }, suffixStatsSkipped? }`. Readers also accept version 2. See below. |
| `lootLog` | Optional account-wide loot-window ring, `{ version = 1, windows = { [position] = window }, first, nextIndex, rows }`. See below. |
| `settings` / `guide` | Local collection, frame and tooltip preferences; manual checklist state for at most one plan. These are not importable observations. |

New Atlas data is bounded before export (200 character keys and a conservative 12 MiB estimate for character sections, plus the capped device-wide lists). A cap may leave an earlier snapshot in place; it is not confirmation of fresh data. There is no login-time cleanup migration. The [storage budget](addon-storage-budget.md) lists the writer limits, including the repair of oversized item catalogs on the next catalog write. Before upgrading or resetting, back up the existing files with the client closed if you want recovery. An explicitly confirmed local reset starts a new device/account generation and cannot erase imported or backed-up copies.

**Settings → Data** can remove local observations without resetting device/account identity or changing the schema version. It keeps survivor IDs and the `playedTime.sequence`, `journalSequence` and `lootLog.nextIndex` high-water marks even when no rows remain. Loot ring positions can change. Age pruning retains invoices that might still match a mailbox read; explicit invoice clearing can retain local deduplication keys in `settings.clearedAuctionInvoices` (up to 100 `{ id, expiresAt }` pairs per character, not imported). Pruning or clearing a local observation is not an app-side delete or evidence of an empty snapshot.

`/fatlas export` prepares a new generation. A normal logout or reload also seals a new generation when data has changed since it was last sealed. Preparing a generation does not prove that the file has been flushed or that the companion imported it. If observations change between preparing an export and the actual logout/reload, the written generation can be newer.

## Auction mail details

Only the current character is scanned while the mailbox is open. `firstSeenAt` is the time of observation; `expiresAt` is mail expiry derived from the header's remaining days at first sight. Neither is the time of the auction outcome. Sender, subject, body, other players' names and attached gold are never exported. The observer is read-only.

This is a partial log, not an inbox snapshot. At most **100 rows total** across invoices and returns are retained; collected mail stays until pruned or dropped by the cap. IDs use the kind, item name hash, invoice amounts (when present), mail expiry hour and an ordinal for identical mail; stored observations are reused on subsequent scans. Reset databases or different devices can assign a different ID near an hour boundary. There is no confirmed listing ID.

The server keeps one observed outcome per workspace, character and mail record ID. v1 sale/purchase events and Ledger behavior are unchanged: net sale proceeds are `bidCopper + depositCopper - feeCopper`, purchase cost is `bidCopper`, and pending sale notices contribute to no total. Returns map to `PersonalAuctionExpiryObserved` and `PersonalAuctionCancellationObserved`; they have no amounts and do not enter the Ledger. See [ADR 0142](../decisions/0142-sell-through.md) for sell-through precedence.

## Optional `instanceEntries` section, version 1 (addon 0.2.1)

`characters[key].sections.instanceEntries` is separate from `lockouts`, which is unchanged. It has `version = 1`, `completeness = "partial"`, an `observedAt` epoch-seconds timestamp, and `entries` (at most 200, oldest first). A missing section means no observed entry log; it does not mean that the character made zero entries. An entry belongs to the enclosing character key and contains:

| Field | Meaning |
| --- | --- |
| `recordId` | Stable opaque token minted once at capture; retained across exports and used for per-character/per-source replay deduplication. |
| `name`, `instanceId`, `difficulty`, `difficultyId` | Optional results of `GetInstanceInfo()`. The instance ID identifies the instance map, not a particular copy. An absent value is unknown. |
| `raid` | Optional Boolean from the instance type at entry: `true` for a raid and `false` for a party. Absent on older rows; an unclassified entry is not attributed to a raid. |
| `enteredAtServer`, `enteredAtUtc` | Independent readings of `GetServerTime()` and `time()`, in Unix seconds. At least one must be present; no substitution is included in the SavedVariables record. The app normalizes the instants and prefers the server reading for its estimate. |

The addon samples world/zone transitions into party and raid instances. The first sample establishes a baseline, so a login or reload inside an instance is not counted as a fresh entry. Re-entry may count; rapid or unobserved transitions may be missed. Collection uses the normal addon settings and export generation path. Unsupported section versions fail preview rather than being reinterpreted. No live Forever client capture or game limit is verified. See [ADR 0103](../decisions/0103-instance-entry-import-and-estimates.md).

## Optional `outgoingMail` section, version 1

This additive section leaves the root `schema` at `1`. `characters[key].sections.outgoingMail` is `{ version = 1, completeness = "partial", observedAt, records }`, with Unix seconds for `observedAt` and at most 64 successful sends from the last 30 days in the addon writer. The canonical account export uses the same field names with date-time strings. Earlier exports can omit the section; omission is not evidence that no mail was sent.

Each record has `recordId` (stable, unique within the sender's log), `recipientName`, optional `recipientRealm`, `sentAt` (Unix seconds in SavedVariables and a date-time string in canonical JSON), `moneyCopper`, `codCopper` and `items` (up to 12 `{ itemId, quantity }` rows, both positive integers). `moneyCopper` is attached money; `codCopper` is money requested from the recipient. Both are nonnegative and at most one is nonzero. A record must contain an attachment or attached money. Unknown realm is omitted. Subjects, bodies and item links are not recorded.

Settings → Data can clear or age-prune the section. Observation means the standard compose send succeeded, not that delivery or collection was observed. Client compatibility and the correlation assumptions are unverified on Forever; see [ADR 0132](../decisions/0132-addon-outgoing-mail.md).

## Optional `playedTime` section, version 1

`characters[key].sections.playedTime` has `version = 1`, `completeness = "partial"`, an `observedAt` epoch-seconds timestamp, a `sequence` counter (the last value handed out; the importer ignores it) and `snapshots` (at most 200, oldest first; the oldest are dropped first). A missing section means nothing was observed; it never means zero played time. The root `schema` stays `1`, and older exports without the section import as before. Each snapshot contains:

| Field | Meaning |
| --- | --- |
| `recordId` | Opaque token minted once at capture; retained across exports and used for per-character replay deduplication. |
| `reason` | `login`, `logout`, `levelUp` or `played`. |
| `at` | Unix seconds from `GetServerTime()`, or `time()` when that is unavailable. Required. |
| `sequence` | Per-character counter, increasing by one per snapshot. Two retained snapshots with consecutive values have no dropped snapshot between them; anything else is treated as a gap. |
| `level`, `xp`, `xpMax` | Optional `UnitLevel`, `UnitXP` and `UnitXPMax` of the player. A `levelUp` snapshot takes its level from the event; if the client still reports the previous level when the snapshot is written, `xp` and `xpMax` are left out. |
| `restedXp` | Optional nonnegative integer from `GetXPExhaustion()`. Only an explicit numeric zero is stored as zero; a nil reading is unknown. |
| `isResting` | Optional boolean from `IsResting()` at logout (addon 0.2.25+). `false` is distinct from a missing reading. |
| `initialLogin` | Optional boolean on login snapshots (addon 0.2.25+): true for an explicitly reported initial login and false for a UI reload. Missing if the client could not identify the entry. |
| `totalPlayedSeconds`, `levelPlayedSeconds` | Only on `played` snapshots: the two values of `TIME_PLAYED_MSG`. `totalPlayedSeconds` is required there; `levelPlayedSeconds` may not exceed it. Any other snapshot carrying either field is rejected. |

In 0.2.25+, `PLAYER_LEAVING_WORLD` buffers a read-only logout candidate; only `PLAYER_LOGOUT` persists it. Re-entering the world (such as a zone change) discards the candidate. With no buffered reading, logout tries the same reads directly. Valid older snapshots still import as before; malformed `xpMax`, `restedXp`, `isResting` or `initialLogin` values are dropped without dropping the snapshot. See [ADR 0344](../decisions/0344-rested-xp-bank.md).

`played` snapshots are written only when the client fires `TIME_PLAYED_MSG`, for example after the player types `/played` or another addon calls `RequestTimePlayed`. The setting `settings.requestPlayedOnLogin` (off by default) makes the addon call `RequestTimePlayed` once per login, not after a UI reload where the client tells the two apart. The client then prints its usual played-time lines; the addon does not hook or unregister chat frames to hide them. The collection category **Played time and level snapshots** is on by default and records nothing about played time until the client reports it. Capability flags `playedTime` and `requestTimePlayed` report the detected entry points. Unsupported section versions fail preview rather than being reinterpreted. Live Forever behavior is unverified. See [ADR 0127](../decisions/0127-played-time-and-leveling-pace.md).

## Observed item information (section versions 2 and 3)

`ForeverAtlasDB.items` is an optional account-wide section. The root `schema` stays `1`. Version 3 adds stats and armor; version 2 imports as before with unknown stats and armor. Older exports without this section, and exports with an unsupported item-section version, still import without adding item observations.

```lua
-- Synthetic example for the shape only, not game data.
items = { version = 3, suffixStatsSkipped = 2, byId = {
  [9951001] = { observedAt = 1764849300, name = "Demo cloth vest", requiredLevel = 10,
    equipSlot = "INVTYPE_CHEST", stats = { ITEM_MOD_STAMINA_SHORT = 2, RESISTANCE0_NAME = 5 }, armor = 5 },
} },
```

`byId` has at most 512 distinct positive integer item IDs as keys. Each row requires its own UTC Unix `observedAt` and a plain client-localized `name` (at most 128 bytes). Optional fields are `quality`, `itemLevel`, `requiredLevel`, `classId`, `subclassId` (nonnegative integers), `equipSlot` (plain string, at most 64 bytes), `stackSize` (positive integer), `vendorSellCopper` (nonnegative safe integer per unit), and `icon` (a decimal file ID or plain texture path, at most 256 bytes). Unreadable fields, secret values, item links and unresolved names are not exported. This is base item metadata for the ID, not per-instance or equipped scaling. Zero sell value is a client observation, not a price default.

When available, `GetItemStats` supplies a `stats` map with up to 32 exact client tokens (1–64 ASCII letters, digits or underscores) and finite numeric values from −1,000,000 to 1,000,000. Optional `armor` is a nonnegative integer (up to 1,000,000) copied when an armor token is available; that token is still present in `stats`. An absent or empty client result is not a known zero score. These are base stats for the observed suffix-free item, read with its base item link rather than counting enchants or gems. Random suffixes change the stats for the link, so they are never used to collect per-ID stats. `suffixStatsSkipped` is an optional cumulative count (capped at 2,147,483,647) of sampled rows with known nonzero suffixes, not distinct items; it stays in the export as a collection diagnostic. Unknown suffix status does not increment it. The app requires `suffixFree = true` on a holding or equipped row before applying the catalog's base stats; older rows or other sources without this evidence stay unscored.

The addon only requests IDs from its own exported bags, bank, equipment, mail, auction listings/invoices, recipe outputs and personal loot observations; only bags, bank and equipment currently provide suffix evidence for stats. A cache miss waits for `GET_ITEM_INFO_RECEIVED` (up to 128 pending IDs, 30 seconds, and two event-driven retries after the initial lookup). Known rows refresh daily for currently observed IDs; a new suffix-free observation can fill missing stats sooner. New observations displace the oldest when the section is full. Collection can be disabled without discarding retained observations. API shape and cache behavior still require verification in the live Forever client.

The app normalizes these rows into optional canonical `AccountExport.items`. Each workspace retains the latest observation per item ID. Older or equal timestamps and repeat imports do not replace it; omitted rows do not remove retained observations. Item names and quality are display metadata, not market prices, recipe knowledge, or evidence that an item is still held.

## Optional `foreverProgression` section, version 1

`characters[key].sections.foreverProgression` has `version = 1`, `completeness = "partial"` and `observedAt` (Unix seconds of the latest section refresh). It contains at least one of the following independent readings. Each present reading has its own `observedAt` (Unix seconds); consumers use that time for freshness. Missing readings and unlisted IDs are unknown, not zero or incomplete.

| Reading | Fields |
| --- | --- |
| `legacyPoints` | `pool` (account spendable pool at capture, including points spent on this character) and `spent` (points spent on this character); both non-negative integers. |
| `wellRested` | `rank` (0–5), as reported by the Adventure trait node. |
| `challenges` | `rows`: 1–512 distinct `achievementId` records, each with optional plain `title`, `completed` (character flag, boolean), and positive `rewardPoints`. Not all challenges are necessarily visible. |
| `libraryBooks` | `rows`: 1–128 distinct completed `questId` records for independently corroborated library book quests. Empty or unavailable reads are not exported. |

The addon reads only on clients exposing the verified Legacy feature marker. Turning off **Forever progression** stops capture without erasing prior readings. This does not change root schema `1` or the existing quest section. Unsupported section versions fail preview. See [ADR 0109](../decisions/0109-forever-progression-observers.md) for verified sources, caveats and the blocked quest classification.

## Optional `pvpProgress` section, version 1

A single dated capture lives in `characters[key].sections.pvpProgress`. Captures require `version = 1`, `completeness = "partial"`, `verified = false` and `observedAt` (Unix seconds in Lua, ISO 8601 in the account export). At least one reading must be present. Omitted fields are unknown; zero is recorded only when read from the client.

| Optional fields | Meaning |
| --- | --- |
| `honor`, `rankPoints` | Observed PvP currency balances. |
| `rank` | Reported rank, 0 (unranked) through 14. |
| `weeklyHonor`, `weeklyRankPoints` | Honor and rank points reported for this week, separately from balances. |
| `nextRankThresholdMin`, `nextRankThresholdMax` | Inclusive client-reported threshold bounds in rank points, both present or both omitted. An exact reading uses equal bounds. |
| `weeklyCapMin`, `weeklyCapMax` | Inclusive client-reported weekly rank-point cap bounds, both present or both omitted. This is not the currency wallet limit. |
| `weeklyResetsAt` | Client-reported next reset of the captured week, later than capture time (Unix seconds in Lua, ISO 8601 in the account export). |

PvP values are nonnegative integers. The guarded probe tries named readings from candidate `C_PvP.GetPVPRankProgress`, direct or client-supplied currency IDs, and the named currency list (unique exact `Honor` / `Rank Points` labels as a best-effort fallback). `GetHonorCurrency` and `UnitPVPRank` with `GetPVPRankInfo` are fallback candidates for honor and rank respectively. The scalar legacy rank bar and positional legacy weekly statistics are not used. All API behavior and units are pending a B-007 client check. No rank threshold, cap, holiday week or bonus number is shipped or inferred from balance or currency limits.

The category can be turned off and its snapshot cleared or pruned in addon settings. An older export without this section imports unchanged; a newer dated capture replaces the older capture in the app, without mixing measurements from different times. A portable workspace backup uses the same `sections.pvpProgress` shape in its account exports. Its optional top-level `pvpBonusWeekNote` is a single object with `resetDate` (`yyyy-MM-dd`) and `text` (nonblank, at most 300 characters); it is not part of the addon export. If it is absent, importing the backup does not create or clear a note. A merge keeps an existing note. See [ADR 0214](../decisions/0214-pvp-progress-observations.md).

## Personal loot log (section version 1)

The root `schema` stays `1`. Older exports without `lootLog` or exports with an unsupported loot-log version add no loot observations. The addon settings category **Personal loot log** is on by default; disabling it stops new captures and retains earlier ones.

```lua
lootLog = { version = 1, first = 0, nextIndex = 1, rows = 3, windows = {
  [1] = { recordId = "fa-loot-opaque-0", observedAt = 1764849300, mapId = 1429, isRateSample = true, sources = {
    { sourceType = "Creature", sourceId = 6, sourceName = "Kobold Vermin", items = {
      { itemId = 2589, quantity = 2 },
    } },
  } },
} }
```

- A window has a stable opaque `recordId`, `observedAt` in UTC Unix seconds, an optional positive `mapId` from the player's current map, and `sources`. `isRateSample` is true when the slots were readable and attributable; this says nothing about windows the client did not expose.
- Source rows group the window's slots by GUID type and entry ID. `Creature` and `GameObject` have a positive `sourceId`; `Item` has no entry ID. Unattributed items have no type, ID or name. The optional `sourceName` is the current target's name only when its GUID matched that source. No raw source GUIDs or item links are exported.
- Each item row has a positive `itemId` and `quantity`. A source with known money or currency slots and no item slots has `items = {}`; coin and currency amounts are not retained. Empty windows with no attributable slots are not logged.
- The ring budgets 2,000 rows total and at most 128 per window, counting each window, source and item row. Old windows are evicted whole. `first`, `nextIndex`, `rows` and numeric window positions are addon bookkeeping, not import identities. The companion uses `recordId`, not table order, and normalizes to optional `AccountExport.lootLog` with a version and window array (timestamps become UTC date-times).

Import `ForeverAtlas.lua` through Settings. Confirmed records remain in the selected workspace with their first import provenance; later ring snapshots do not duplicate or erase them. Check **Farming → Loot log** to browse captured windows or inspect an item. These are personal loot-window samples, not observed pickups, all kills/opens, or game drop rates. See [ADR 0113](../decisions/0113-personal-loot-observations.md).

## Optional `worldBuffs` section, version 1

`characters[key].sections.worldBuffs` has `version = 1`, `completeness`, an `observedAt` epoch-seconds timestamp and `buffs`: `{ spellId, remainingSeconds }` rows, at most 40. It is read at login and again at logout, so it describes the character at `observedAt` only. `remainingSeconds` is the aura's expiry minus the client clock at that moment; the companion never counts it down. `completeness` is `partial` when an aura slot could not be read. A missing section means not observed, not "no buffs"; an empty `buffs` list means none of the listed auras was seen.

Only these Classic Era spell ids are recorded. Whether Forever has these buffs or uses these ids is unverified; an unused id records nothing.

| Buff | Spell ids |
| --- | --- |
| Warchief's Blessing (Rend) | 16609, 355366 |
| Rallying Cry of the Dragonslayer (Onyxia or Nefarian head) | 22888, 355363 |
| Spirit of Zandalar | 24425, 355365 |
| Songflower Serenade | 15366 |
| Dire Maul tribute (Fengus' Ferocity, Mol'dar's Moxie, Slip'kik's Savvy) | 22817, 22818, 22820 |
| Sayge's Dark Fortune (Darkmoon Faire) | 23735, 23736, 23737, 23738, 23766, 23767, 23768, 23769 |

The category can be turned off in the addon's settings (`worldBuffs`). See [ADR 0123](../decisions/0123-world-buff-observations.md).

## Optional `activeBuffs` and `personalWorldBuffs` sections, version 1 (addon 0.2.2)

`characters[key].sections.activeBuffs` is `{ version = 1, completeness, observedAt, buffs }`: at most 40 `{ spellId, name, remainingSeconds? }` helpful auras observed on the player outside combat. No expiry reported means the duration is absent. `complete` with an empty list means no helpful auras were seen; `partial` means the scan could not establish the full list. Missing means unobserved. Import records `ActiveBuffsObserved` and keeps the latest dated snapshot.

`characters[key].sections.personalWorldBuffs` is `{ version = 1, completeness = "partial", observedAt, supported, rows }`, with up to 50 `{ id, spellId, name, at, zone? }` gains. Only a new spell from the `worldBuffs` list between complete scans counts. `supported` is the Classic non-seasonal flavor gate with observed Hardcore excluded; an observation of `false` hides saved history. Layer is always unknown and has no export field. The local file import records `PersonalWorldBuffGainsObserved` and deduplicates records by opaque `id`. Both sections use Unix seconds in Lua and ISO timestamps in canonical JSON, and round-trip through local workspace backups. The `activeBuffs` setting controls both observations. See [ADR 0293](../decisions/0293-buffs-consumables-and-supplies.md).

## Optional `xpGains` section, version 1

`characters[key].sections.xpGains` has `version = 1`, `completeness = "partial"`, an `observedAt` epoch timestamp and `spans` (up to eight, oldest first). Each stretch has an opaque `recordId`, `startedAt`, an optional `endedAt` and `gains` (1–80 rows). All times are epoch seconds. The same stretch ID can be exported again with more gains or its end; an absent end never contributes to pace. An end is at least five minutes after the start. Settings → Data can clear the section or age-prune whole stretches by end time (start time for a fragment), without deleting app evidence.

A gain is `{ at, xp, cause, restedXp? }`. `xp` is a positive change confirmed by the player's XP bar. `cause` is `kill`, `quest`, `exploration`, or `other`. The last includes bar changes not reconciled with a named source. `restedXp` is a positive separately stated portion of a `kill` gain, not extra XP or a rested balance. No chat text, kill/discovery names or quest IDs are exported. Live Forever capture is unverified (B-007). The root schema stays `1`; older exports without the section import unchanged. See [ADR 0213](../decisions/0213-observed-xp-and-deaths.md).

## Optional `deaths` section, version 1

`characters[key].sections.deaths` has `version = 1`, `completeness = "partial"`, an `observedAt` epoch timestamp and `records` (1–128, oldest first in SavedVariables). A record is `{ recordId, at, level?, zone? }`. `recordId` is opaque and stable across exports; `at` is epoch seconds from the death notification. Level and zone text are omitted if unreadable. No death cause is collected or exported: `PLAYER_DEAD` supplies none, and the observer does not inspect combat data. The app shows the cause as unknown. These are unverified client observations (B-007). Age pruning uses `at`. The section's absence is not proof of zero deaths, and older exports import unchanged. See [ADR 0213](../decisions/0213-observed-xp-and-deaths.md).
## Optional `realmClock` section, version 1 (B-542)

`realmClock` is an optional character section `{ version = 1, completeness = "complete", observedAt, realm, minuteOfDay }` in addon 0.2.16. On login/entering the world and manual export, the addon pairs `GetGameTime()` (hours 0–23 and minutes 0–59) with Unix seconds from `GetServerTime()`. `minuteOfDay` is `hours * 60 + minutes` (0–1439); `realm` is client-reported plain text (128-byte cap). The addon does not substitute the PC clock or infer a realm time from an epoch timestamp alone. An unavailable API adds no reading; a previously stored reading keeps its original age. Normalized JSON keeps `observedAt` (ISO 8601), `realm` and `minuteOfDay` in `sections.realmClock`. Root schema remains 1. Live Forever API behavior is unverified.

## Optional travel and purse observations (B-410–412)

All three additions are unverified against a live Forever client (B-007). Older files omit them. Unsupported section versions do not produce observations. The addon reads only; it does not use the hearthstone, take a flight, or operate a transaction window.

- **`hearth`** is a character section `{ version = 1, completeness = "partial", observedAt, bindLocation?, remainingSeconds? }`. At least one reading is present. Bind text is the client's own plain text (128-byte cap). Remaining seconds are rounded up, from 0 to 86,400; zero is an explicit ready reading, not a missing API, item or result. Normalized JSON retains `observedAt` (ISO 8601), `bindLocation?`, and `remainingSeconds?` under `sections.hearth`. The client clock is sampled again when a supported observation refreshes. The app estimates readiness from the reading's age; it is not a live check.
- **`flightMaps`** is a character section `{ version = 1, completeness = "partial", observedAt, maps }`. A map row is `{ zone, observedAt, nodes }`; saved node rows are `{ name }` and normalize to an array of strings. `sections.flightMaps` in normalized JSON is the map array, with ISO 8601 row timestamps. There are at most 64 zones per character and 128 distinct node names per map, with each zone/name limited to 128 plain bytes. A zone means the client-reported zone *where the player opened the map*, not the location of every node on the map. The addon records only names from slots explicitly reported as `CURRENT` or `REACHABLE`. No coordinates, routes or shipped node table. Missing character/zone pairs are unknown, whether never opened, unsupported, or not retained. Data pruning uses each map's individual `observedAt`.
- **Session loot receipts.** During a running session, guarded loot windows retain up to 64 slots. The addon matches localized own-player `CHAT_MSG_LOOT` messages or comparable full-bag gains before/within three seconds after closing; the two signals never double-count an offered stack. Items are never classified by their type. Optional `sourceKind` is `creature`, `object`, `fishing`, `herb`, `ore`, `skinning`, `chest`, `disenchant` (only with the attribution below), or `unknown` (unavailable, mixed or unrecognized source). `lootCapture = { partial, unverified }` indicates incomplete capture and that the API assumptions have not been verified on Forever. The addon retains no source GUIDs, chat text or cast names in the export.
- **`coinMovements`** is optional on an addon session: `{ version = 1, partial, rows, recent? }`; one total row per kind `{ kind, inCopper, outCopper }` from `vendor`, `mailbox`, `trade`, `auctionHouse`, `questTurnIn`, `loot`, and `other`. The addon buckets signed purse changes immediately at `PLAYER_MONEY`. A positive change matching the loot slot’s reported coin, with no competing window, can be recorded as loot. That bucket may contain up to nine `lootSources` rows `{ sourceKind, inCopper }`, with positive attributed amounts no greater in total than the bucket’s incoming coin. Changes without a single supported cause, including readings at session/window boundaries, go to `other`. Amounts in the totals are nonnegative safe Lua integers. The optional `recent` trail keeps only the last 32 nonzero movements as `{ kind, deltaCopper }` (signed); the session importer uses the full-session totals, not this trail. When complete, total in minus total out must match session `rawCopper`. `partial` or `moneyGap` means the available totals can undercount. No counterpart, item, or transaction identifiers are included. The existing finished-session import reads the optional data separately from account export JSON; duplicate session IDs and unsupported versions behave as before. Activity Yield compares net purse movement per active hour only for gap-free sessions, separately from realized profit and without ledger or committed-balance postings.

### Trainer visits and watched quests (B-436, B-437)

These optional, version 1 extensions use candidate client API shapes (unverified on Forever, B-007). They are separate from the general quest snapshot and fixture training catalog. Disabling collection stops reads; the Storage budget counts trainer visits/service rows and watched quest readings and can clear or prune dated rows without changing the authored watch list.

| Scope | Contract |
| --- | --- |
| `characters[key].sections.trainerVisits` | `version = 1`, `completeness = "partial"`, `observedAt`, `visits`. Keep at most 8 distinct trainer names per character. Each row `{ trainer, at, listedServices?, services }` describes one visit, with the client name (128 plain bytes), time, optional reported service count, and up to 128 rows. The count can exceed the rows actually retained. |
| `services` | `{ name, rank?, state?, requiredLevel?, costCopper? }`: client plain text (128/64 bytes), `available`, `unavailable` or `known` (client `used` normalizes to `known`), level 1–255, and nonnegative copper up to 2,147,483,647. Missing fields are unknown. No trainer filters are changed and no service is bought. |
| Root `watchedQuestList` | `{ version = 1, configuredAt, revision, rows }`. At most 64 unique positive 32-bit quest IDs as `{ questId, label, group? }`; plain player text up to 96/64 bytes; positive integer revision. `/fatlas watch 123, 456; label; group` also accepts pasted quest links, `/fatlas watch remove 123` removes an ID and `/fatlas watch list` lists the current watches. Only the ID is used from a link. An authored empty list clears watches; missing means no change. |
| `characters[key].sections.watchedQuests` | `version = 1`, `completeness = "partial"`, `observedAt`, `rows`. Each of at most 64 rows is `{ questId, at, name?, inLog?, ready?, turnedIn? }`. The optional name (128 plain bytes) is from the client quest log; the three independent optional booleans are observations. Explicit `false` is not missing. No quest name, history, state or prerequisite is derived from an absent reply or from the watch list. |

Workspace/account JSON keeps `sections.trainerVisits` in the same shape with ISO 8601 timestamps. The importer combines the current root watch list into each character's `sections.watchedQuests` as `{ version, completeness, configuredAt, revision, watches, rows }` with ISO 8601 timestamps and only readings for listed IDs. An older addon or workspace file without the sections does not clear them. The workspace backup retains the facts and authored watch metadata, not a bill or calculated chain progress. See [ADR 0223](../decisions/0223-trainer-visits-and-watched-quests.md).


### Own loot receipts (B-444)

The optional `characters[key].sections.ownLoot` table is `{ version = 1, completeness = "partial", observedAt, rows }`. Each of at most 128 distinct rows is `{ itemId, at }`, a positive 32-bit item ID and a Unix timestamp no later than `observedAt`. The corresponding account/workspace JSON section `ownLoot` uses ISO 8601 timestamps and is intrinsically partial. Missing means no new evidence. The addon keeps only full matches to the client's self-receipt templates in `CHAT_MSG_LOOT`; it stores no chat text, item link, recipient, source, count or other-player data. The Own loot receipts collection switch controls new captures. Template support on Forever remains unverified. This is not loot window evidence or loot history. See [ADR 0230](../decisions/0230-d-soft-reserves-and-trade-chat.md).

### Instance run observations (B-468)

Optional `characters[key].sections.instanceRecaps = { version = 1, completeness = "partial", observedAt, rows }` adds up to 32 rows `{ id, name?, enteredAt, exitedAt?, goldCopper?, loot?, encounters? }`. `id` is the matching own `instanceEntries` token. Times in Lua are Unix seconds. An exit is a subsequent observed transition out of the instance in the same client lifetime; disconnect/reload and unsupported transitions leave it missing. Only a closed row may carry positive observations: `goldCopper` is confirmed self loot coin (positive safe-integer copper), `loot` holds up to 32 `{ itemId, quantity }` rows (positive item IDs and quantities up to 1,000,000), and `encounters` holds up to 24 `{ encounterId, name, phase, at }` rows with a positive encounter ID and phase `start` or `end`. Missing observations do not imply zero. No raw chat, links or other-player evidence is saved.

Canonical JSON uses ISO timestamps and carries `version`, `observedAt` and `rows`; optional Lua arrays normalize to empty arrays (no positive observations). Merge keeps a closed row over an entry-only row for the same character and token, and retains the newest 32 by entry time. A missing section never clears retained data. Settings → Data can clear or age-prune the addon section. App workspace deletion removes it with the character projection. See [ADR 0271](../decisions/0271-addon-batch-8.md).

### Rare and elite sightings (B-469)

Optional `sections.rareSightings = { version = 1, completeness = "partial", observedAt, rows }` holds up to 64 rows `{ name, classification, zone, at }`, respectively plain client name, `rare`, `rareelite`, `elite` or `worldboss`, client zone text, and Unix seconds. An observed live creature must be the player's target or mouseover while out of combat. No GUID, other character names, NPC catalog, kill or estimated timer is exported. Canonical JSON keeps the same row names, with ISO timestamps. A newer sighting replaces the same name/classification/zone for that character; older imports cannot replace it. Absence means unknown, not despawned. Settings → Data can clear or age-prune the section; workspace deletion clears the character projection.

### Hunter pet roster (B-470)

Optional `sections.hunterPets = { version = 1, completeness = "partial", observedAt, active?, stable? }` has independently dated `{ at, pet }` and `{ at, pets }` readings, with up to 64 stabled pets. Each pet has plain `name`, optional `family`, optional `level` (1–1000), optional plain `loyalty` and optional `happiness` (1–3). At least level or family must be known. Empty `pets` means the last supported stable read reported none; absent `stable` is unknown. Absent or dismissed active pets do not overwrite the last positive active reading. No pet identifier is exported. Lua times are Unix seconds, canonical JSON uses ISO timestamps. Merge retains the newest reading of each kind independently. Settings → Data can clear the section or prune by its observation time. Workspace deletion clears the retained roster with the character.

### Disenchant receipts (B-472)

Optional `sections.disenchantYields = { version = 1, completeness = "partial", observedAt, rows }` holds at most 64 `{ id, itemId, at, materials }` receipts. `id` is a local opaque token, `itemId` the input item and `at` the loot window time. `materials` contains 1–16 unique `{ itemId, quantity }` rows with positive item IDs and quantities up to 1,000,000. This is positive receipt evidence, not a drop table or an assertion that nothing else was offered. Capture requires matched own Disenchant start/success, a single client loot source resolvable to a pre-cast bag item, and confirmed own loot messages. Bag/source GUIDs are compared only in memory and are never saved. Unsupported or ambiguous input attribution is not inferred from material types, cast target text or bag deltas. The same explicit attribution can label the existing farm-session source `disenchant`.

Lua timestamps are Unix seconds; canonical JSON times are ISO timestamps. Merge deduplicates the opaque token per character, retaining the newest 64 receipts; missing observations do not clear data. Settings → Data can clear or age-prune the section. Workspace deletion removes it with the character projection.

### Quest objectives (B-483)

Optional `sections.questItemNeeds = { version = 1, completeness = "partial", observedAt, rows }` holds up to 128 current objectives. Rows are `{ questId, questTitle, objective, text, itemId?, have?, need?, finished? }`; quest and item IDs are positive integers, the objective index is 1–32, and known counts are 0–1,000,000. The quest ID and objective index are unique within a reading. `observedAt` is Unix seconds in Lua and an ISO timestamp in canonical JSON. Missing item ID or counts stay unknown; only a readable snapshot replaces an older one, including an explicitly empty `rows`. Settings → Data can clear or age-prune it as a snapshot. See [ADR 0274](../decisions/0274-addon-batch-9.md).

### Own gathering-node receipts (B-484)

Optional `sections.gatheringNodes = { version = 1, completeness = "partial", observedAt, rows }` holds up to 96 `{ id, kind, nodeName?, zone, mapId?, x?, y?, at, items }` rows. `id` is an opaque local receipt key; `kind` is `herb`, `ore` or `skinning`. `x` and `y` are paired optional 0–200 cell indices for the given map (divide by two to display percent). `items` holds 1–16 distinct positive item IDs with positive received quantities (at most 1,000,000 each). Missing position/name is unknown. Times are Unix seconds in Lua and ISO timestamps in canonical JSON. Merge retains the newest 96 distinct receipts; Settings → Data can clear or age-prune them. See [ADR 0274](../decisions/0274-addon-batch-9.md).

### Quest reward choice offers (B-485)

Optional `sections.questRewardOffers = { version = 1, completeness = "partial", observedAt, rows }` contains up to 24 `{ id, questId, questTitle, at, choices }` offers. Each `id` is opaque and `choices` contains 1–16 contiguous `{ index, itemId?, quantity?, vendorUnitCopper?, bindType? }` rows. Missing item identity, count, binding, or price is unknown; explicit vendor zero is preserved. `vendorUnitCopper` and `bindType` are optional client readings for identified items only. Times are Unix seconds in Lua and ISO timestamps in canonical JSON. Merge deduplicates by offer key and retains the latest 24 offers; Settings → Data can clear or age-prune them. No selected choice is recorded. See [ADR 0274](../decisions/0274-addon-batch-9.md).

### Daily and weekly repeatable quests (B-493)

Optional `sections.repeatableQuests = { version = 1, completeness = "partial", observedAt, dailyResetAt?, rows }` holds up to 32 unique positive quest IDs. Each row is `{ questId, name?, cadence, cadenceAssumed, assumeResetFlag, seenInLog, completionFlag?, turnedInAt?, rewardCopper?, reputation? }`. `cadence` is `"daily"` or `"weekly"` in Lua and `0` (daily) or `1` (weekly) in canonical JSON; `rewardCopper` and `reputation` are user-entered assumptions, not client rewards. A missing completion flag is distinct from explicit `false`. Times are Unix seconds in Lua and ISO timestamps in canonical JSON; the JSON section omits `completeness` because this section is always partial. The newest supported snapshot wins, including an empty snapshot; an absent section does not clear prior evidence. The addon-local `repeatableQuestAssumptions` lookup itself does not enter the account export. See [ADR 0295](../decisions/0295-repeatable-quest-evidence.md).

## Optional `playSessions` section, version 1 (B-544)

Addon 0.2.27 optionally writes `characters[key].sections.playSessions = { version = 1, completeness = "partial", observedAt, receipts }`. `observedAt`, `startedAt` and `endedAt` are Unix seconds; `0 < startedAt <= endedAt <= observedAt`. The newest-first list retains at most 20 receipts per character. Each receipt has a plain opaque `receiptId` (up to 128 UTF-8 bytes) and the two endpoint timestamps. The following fields are optional; a missing field is not a zero:

| Field | Evidence |
| --- | --- |
| `coinCopper` | Signed integer net copper (absolute value at most 9,007,199,254,740,991). No source or spend category is inferred. |
| `xpDelta`, `levelDelta` | Signed XP and level changes; XP requires a comparable bar and an unambiguous single-level rollover when applicable. |
| `bagItemDelta` | Net quantity of item units across comparable complete bag scans, not the number of occupied slots. |
| `durabilityDelta` | Net change in current durability points of comparable equipped slots (same item ID and maximum at both readings). Not a repair or breakage attribution. |
| `deaths` | Nonnegative count of the character's `PLAYER_DEAD` events, with zero only when availability is reported. No cause is captured. |
| `playedSeconds`, `playedFrom`, `playedTo` | Difference between two observed cumulative `/played` reports during the session, with their timestamps. `startedAt <= playedFrom < playedTo <= endedAt`. Not elapsed wall time. |
| `reputation` | Up to 20 `{ factionId, name?, points?, standing? }` changes, keyed by positive faction ID. Points come from comparable raw bar values; standing is a signed number of client-reported reaction steps. An empty table means no change among compared standings; absent means no comparable reading. |

The collector uses an opening baseline from login/reload (the first fresh observer snapshots within ten seconds for scan-based readings). Logout or UI reload closes with already-cached values and does not trigger scans for the receipt. A dirty scan cache that has not caught up is unobserved. A crash, skipped close event or a disabled receipt collector yields no new receipt. No extra `/played` requests are made. The per-section collection switches still apply. Live Forever support is unverified.

Canonical JSON uses ISO 8601 timestamps and the same names, except `playedTime: { from, to, seconds }` replaces the three flat Lua played-time fields. Lua and canonical import drop unknown section versions and unusable rows, ignore unknown and malformed optional values and truncate over-count arrays. Existing file-wide limits are unchanged. The app keeps bounded observations without undo, preserves them in workspace backups and includes their streams in erasure. The Week plan total groups sessions by the date they ended in the selected time zone, not by elapsed hours. See [ADR 0350](../decisions/0350-addon-play-session-receipts.md).

## Private in-game journal notes

`/fatlas note <text>` saves text for the current character. Without text it opens a small private text box (Enter or Save to record, Escape or Cancel to close). `/atlas note` also works when that alias is available. Text is limited to 500 bytes in game. The addon keeps the newest 25 notes for each character and warns when the oldest is replaced. Use a normal logout or reload before importing. Editing or deleting a note in the app does not change the addon's local file.

`characters[key].sections.quickNotes` is optional and private, with `version = 1`, `completeness = "partial"`, `observedAt` (Unix seconds), and `notes`, a numeric array of up to 25 rows. Each row has `text`, `notedAt` (Unix seconds), and optional `zone` (up to 96 bytes in game). `notedAt` cannot exceed the section's observation time. The importer strips control characters and recognises the same note by source account, source character, timestamp and text across batches, even if the journal entry was edited or deleted. A private full workspace export carries these receipts so the same notes do not reappear after restore. If the journal is full, other observations still import; make room and import the file again to pick up the skipped notes. No part of a note is broadcast or written to generated addon caches.
