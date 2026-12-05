# Altoholic Forever / DataStore import

Use **Settings → Altoholic / DataStore inventory**. After the game has saved its addon data (for example, after logout), select `DataStore.lua` and at least one of the five supported module files together from the **same** `WTF/Account/<account>/SavedVariables` folder and save. Do not select `Altoholic.lua`: it contains interface preferences, not the inventory. This is a manual snapshot import, not connector discovery or sync. It does not modify your files.

The preview shows each active record's name, stored realm (including a blank realm), numeric ID and available sections. After the [Forever blank-realm hotfix](https://wowforeveraddons.com/articles/altoholic-wow-forever), the same character can have separate records with different IDs. Compare their holdings and select whichever record you want; leave the other unselected. The app does not guess the correct record, merge duplicate records, derive a region or ruleset from a realm name, or create characters. Each DataStore record and each existing workspace character can be chosen only once.

## Source pins and licences

[Altoholic_Forever 1.60.005](https://github.com/Thaoky/Altoholic_Forever/commit/873969817e8aa1a4f37cf1fe3d9e7f88218a9a2d) declares interface `16001`. The pinned [TOC](https://github.com/Thaoky/Altoholic_Forever/blob/873969817e8aa1a4f37cf1fe3d9e7f88218a9a2d/Altoholic/Altoholic.toc) names the dependencies below and the [release workflow](https://github.com/Thaoky/Altoholic_Forever/blob/873969817e8aa1a4f37cf1fe3d9e7f88218a9a2d/.github/workflows/release.yml) bundles them by cloning their default branches, not pinning revisions. The pins below identify the inspected sources (module TOCs advertise `2026.10.14` and interface `16001`), **not** what was in any particular downloaded ZIP.

GitHub's lack of a detected licence for Altoholic is not permission. `Altoholic/License.txt`, each DataStore module's own `<module>/License.txt` and `AddonFactory/License.txt` specify **All Rights Reserved** (Altoholic/DataStore say “unless otherwise explicitly stated”). Treat every repository below as reference-only. No upstream code, libraries or data are copied or distributed by this adapter.

| Bundled dependency (exact source pin) | Adapter coverage |
| --- | --- |
| [AddonFactory](https://github.com/Thaoky/AddonFactory/commit/9ad42425f4ff65ab8a49fb07a74794a11e08b309) | Reference for Forever client detection and numeric packing; no data read. |
| [DataStore](https://github.com/Thaoky/DataStore/commit/f1965f7f55888b279d763da563110913d3f960a1) | Required active character index. |
| [DataStore_Containers](https://github.com/Thaoky/DataStore_Containers/commit/79dbe2b318c9a64cc607fa4b17c4cbd69205b5a9) | Carried bags and character bank. |
| [DataStore_Characters](https://github.com/Thaoky/DataStore_Characters/commit/9585575ecc1b43b1d8d68650b0cd5d2f0512c081) | Copper balance. |
| [DataStore_Mails](https://github.com/Thaoky/DataStore_Mails/commit/2dd7570e90b38e3147a566c063c76196dca3507c) | Mail attachments only; not available stock. |
| [DataStore_Auctions](https://github.com/Thaoky/DataStore_Auctions/commit/c417ff400c5c20ec398c0c784bde51064657769f) | Own listings only. |
| [DataStore_Currencies](https://github.com/Thaoky/DataStore_Currencies/commit/bb33873ac19c47a612ecb9846c698b53cdd735eb) | Currency IDs and quantities. |
| [DataStore_Crafts](https://github.com/Thaoky/DataStore_Crafts/commit/a1e47bdb21b39e5a530aab9e37bde2709468b5ce) | Not imported. |
| [DataStore_Reputations](https://github.com/Thaoky/DataStore_Reputations/commit/e189c3c025b88809e00e48a044ad02fe739ff138) | Not imported. |
| [DataStore_Quests](https://github.com/Thaoky/DataStore_Quests/commit/2495b626e3767663b569bcc516c4f35c1bf910ef) | Not imported. |
| [DataStore_Agenda](https://github.com/Thaoky/DataStore_Agenda/commit/0981d18739419cedcd56095ca57cd8915332b89f) | Out of scope (`Characters` calendar, `SavedInstances`, `BossKills`, `ItemCooldowns`, other agenda data). |
| [DataStore_Inventory](https://github.com/Thaoky/DataStore_Inventory/commit/31c1f545e03038ec4ec5417017f5eef464f389f5) | Out of scope (`Characters[id].Inventory` and equipment metadata, not bags). |
| [DataStore_Spells](https://github.com/Thaoky/DataStore_Spells/commit/714d1b95ec945ffd51686ccc18063f26967561e0) | Out of scope (`Characters[id].Spells`, `Tabs`). |
| [DataStore_Stats](https://github.com/Thaoky/DataStore_Stats/commit/6d7c47eb7abb8fdfa5f792e66be83ce5d8cba564) | Out of scope (`Characters` stats strings, `Weekly`, `Dungeons`). |
| [DataStore_Talents](https://github.com/Thaoky/DataStore_Talents/commit/746c32550ad939d19822cbecb4808f341dfad745) | Out of scope (`Characters` talent specs and glyphs; separate specialization and covenant tables). |

## SavedVariables verified against the writers

`id` below is a numeric DataStore index, not a WoW GUID. Unless noted, the writer is `<module>/<module>.lua` in the pinned repository. Names below are the on-disk global assignments, not arbitrary filenames accepted by the browser.

| File | Writer and on-disk fields read |
| --- | --- |
| `DataStore.lua` | `DataStore.lua` creates `Default.<realm>.<name>` and `API/Utility.lua` stores it in `DataStore_CharacterIDs.Set[key] = id`, `List[id] = key`. Deletion removes the Set entry and leaves the List slot. Both must agree for an active record. An empty realm is legal. GUIDs, guilds and realm metadata are not used. |
| `DataStore_Containers.lua` | `ScanBag`/`ScanContainer`: `DataStore_Containers_Characters[id].Containers[bag] = {info, items, links, ...}`; `info` marks a scanned bag. Carried IDs `0`–`5` and character bank bag IDs `6`–`12` follow the mainline writer's range and fallback constants. `API/PlayerBank.lua:ScanMainSlots` writes `DataStore_Containers_Banks[id].{freeslots, items, links}` on the non-consolidated bank path used by interface 16001. In both cases `items[slot]` packs the item ID above 16 count bits, checked against the `item:` hyperlink at the same slot. Special links (pets, keystones), older 10-bit slots, keyring, attached bag objects, reagent bank, void storage, guild and account-wide banks are not imported. Other bank layouts have not been verified. |
| `DataStore_Characters.lua` | `DataStore_Characters_Info[id].money` is `GetMoney()` in copper. `PLAYER_MONEY` may update it without updating the character timestamp. |
| `DataStore_Mails.lua` | `DataStore_Mails_Characters[id].Mails` contains per-attachment `itemID`, `count`, `link`, `lastCheck` and other mail fields. Read ordinary item attachments only. `ScanMailbox` records inbox rows, but sent/returned mail may be appended, and COD is not preserved. `MailCache`, text, subjects, addresses, attached money, expiry reminders and availability are not imported. An empty list does not prove an empty inbox. |
| `DataStore_Auctions.lua` | `ScanAuctions` writes `DataStore_Auctions_AuctionsList[id]` rows as `zone\|itemID\|quantity\|bidder\|bid\|buyout\|timeLeft\|auctionID`. Zone is `0` or `1`. Use item ID, quantity, buyout copper and positive auction ID; deduplicate repeated auction IDs. `DataStore_Auctions_Characters[id].lastAuctionsScan` is set after reading one zone, so it cannot date all rows; an absent list with a scan marker represents no retained listings. No expiry is inferred. Bids and ledger transactions are not imported. |
| `DataStore_Currencies.lua` | `ScanCurrencyTotals` writes `DataStore_Currencies_Characters[id].Totals[currencyID]`, quantity in the low 20 bits and weekly earned above. The separate `Currencies` list uses internal `DataStore_Currencies_Catalog` indexes, not reliable game IDs; use only the ID-keyed totals and do not infer names. The display-list `lastUpdate` does not date the combined copper/currency section. |

### Storage capacity

On the verified non-consolidated path, `DataStore_Containers_Banks[id].freeslots` is a free count for the **main bank only**. The import records integers from 0 through 256 (the same bound as the slot parser) as partial, undated `storage-container-capacity-observed` evidence with source `datastore`. The main-bank size, the whole bank's free count, and sizes or free counts for carried bags and attached bank bags are **not available**: `info` is verified only as a scan marker, and item rows are not a complete slot map. An out-of-bounds count contributes no capacity evidence.

A dated capacity observation always wins over this undated evidence. A changed DataStore import can refresh an earlier undated DataStore observation, but the import time is never used to date it. See [ADR 0144](../decisions/0144-storage-advisor.md#addendum--observed-capacity).

### Deferred progression

- **Crafts:** `DataStore_Crafts_Retail.lua` and `API/Common.lua` write `DataStore_Crafts_Characters[id].{Indices, Ranks, Professions}` and separate recipe lookups. The packed/indexed profession and recipe records are not canonical profession keys or directly usable recipe books. Atlas's observed recipe import only accepts the native addon source. No profession or recipe mapping is supplied here.
- **Reputations:** `ScanSingleFaction` writes packed `DataStore_Reputations_Characters[id].Factions[factionID]` (normal standing and absolute value, friendship and renown variants). Atlas progress expects progress within a standing; do not infer Forever thresholds or flatten variants.
- **Quests:** `DataStore_Quests_Characters[id].Quests` is the quest log; `API/History.lua` writes `DataStore_Quests_History[id].{Build, Size, LastUpdate, Quests}` as numeric bitsets. Quest history needs a demonstrated lossless decode from a Forever save (Lua-number precision and the 64-boundary index rule); log format alone does not verify history. No attunements are inferred.

## Provenance and limits

The importer sends the existing inventory, auction and currency events with source `datastore`. All imported sections are **partial and undated**. Bag and bank rows may have been scanned at different times, mail may be appended rather than scanned, auctions can retain a second zone, and money/currency updates use separate writers. Neither upload time nor file modification time is an observation time. The same merge as [Syndicator](syndicator.md) and [BagSync](bagsync.md) lets undated DataStore data fill an unknown section or refresh undated DataStore data; it cannot replace dated observations or undated data from another source. Overlapping sources are not added together. Copper and currency IDs share a replacement section: select both modules if you want both in a DataStore refresh.

The batch key hashes each file's content and the confirmed numeric-ID-to-character mapping, independent of file and choice order, and is scoped to the workspace. Exact retries do not append more events. Changed content or choices make a new batch. File IDs cannot prove files are from the same account: unmatched module IDs are rejected, but accounts can reuse the same numeric IDs. The importer must choose files from the same account and save.

Accepts two to six UTF-8 files, one per recognized module, up to 8 MiB combined 200 active character records and 50,000 normalized inventory rows. The shared bounded literal parser never evaluates Lua. Unexpected shapes and over-limit sections are rejected; raw uploads are excluded from command audit. The batch keeps the hash, provenance and observations, not raw mail text, item links, character GUIDs or SavedVariables contents. The schema label identifies the inspected layout, not the installed version: the files have no reliable generation marker. Legacy databases and future layout changes are unsupported. Source-inspected only; no released ZIP, live Forever file, build or tests verified.
