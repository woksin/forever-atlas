# BagSync inventory import

**Source shape verified in the public repository at a pinned commit; live Forever client not verified. Not compiled or run.** This is a read-only data integration with Xruptor's [BagSync](https://github.com/Xruptor/BagSync), not an addon dependency.

## Source and pin

- Repository `https://github.com/Xruptor/BagSync`, commit **`f9c72bc7c6c19ff7bd40258b04c1bfbcbeed0c0c`** (2026-12-02, "chore: update TOC interface numbers → v20.52"), read from a shallow clone outside this repository on 2026-12-05. The clone was deleted.
- `BagSync.toc`: `## Version: 20.52`, `## Interface: 120107, 50504, 40402, 38002, 30405, 20506, 16001, 11509` (16001 is Forever), `## SavedVariables: BagSyncDB`.

Files read: `BagSync.toc`, `LICENSE.md`, `core.lua` (database setup, `ParseItemLink`, `EncodeOpts`, `DecodeOpts`, `Split`, `GetShortItemID`), `wireframe/scanner.lua` (`SaveBag`, `SaveBank`, `SaveEquipment`, `SaveMailbox`, `SendMail`, `SaveAuctionHouse`, `RemoveAuction`, `SaveCurrency`, `SaveGuildBank`, `SaveWarbandBankMoney`), `wireframe/data.lua` (`OnEnable`, `FixDB`, `CheckGuildDB`, `CheckWarbandBankDB`, `CheckExpiredMail`), `wireframe/unit.lua` (player name and realm on Forever), `wireframe/events.lua` (`PLAYER_MONEY`).

## Licence

`LICENSE.md` reads "All Rights Reserved, Copyright (c) 2025 Xruptor (Andre)", with listed exceptions (use in game, submissions back to the author, a change to LGPL-3.0 after the author's death or three years of inactivity). GitHub reports no recognised licence. We treat it as **reference only**: our parser is our own, no upstream code or assets are copied, distributed or executed, and only field names and the item string format (facts about a file format) are recorded here.

## Data layout (verified at the pinned commit)

The file is `BagSync.lua` in an **account's** `SavedVariables` folder. `BagSyncDB` is keyed by realm, then by unit name. Keys containing `§` are settings (`options§`, `blacklist§`, `whitelist§`, `savedsearch§`, `forceDBReset§`, `warband§`); unit keys containing `©` are guilds.

BagSync has no data version field. `BagSyncDB["forceDBReset§"]` is its database generation (`3` at this commit), written when the database is created. The adapter accepts only generation 3 and refuses anything else. The import records the source version as `savedvariables-db-generation-3`: it labels the layout, not the installed addon release.

An **item** is a string: `"itemID"` (one item), `"itemID;count"`, or `"itemID;count;key=value|key=value"`. Option order is not fixed. Options seen in the writers: `bonus`, `suffix`, `mailexp`, `auction`, `aid`, `bagslot`, `petdata`. Battle pets are stored under an invented id of 10,000,000,000 or more.

| Section | Shape | Imported |
| --- | --- | --- |
| Character key | `BagSyncDB["<realm>"]["<name>"]`. On Forever the name is the full name (first name and surname) and the realm part is a label BagSync builds from the active game rules ("Forever PvE", "Forever PvP", "Forever RP", "Forever RP-PvP", "Forever Hardcore") | Shown for the user's choice only |
| Details | `class` (English class token), `faction`, `race`, `gender`, `guid`, `guild`, `guildrealm`, `realmKey`, `rwsKey` and more | `class` and `faction` shown in the preview only |
| Bags | `bag[bagId] = { item, … }`: the items in that bag in scan order, **without slot numbers**; a scanned empty bag is `{}`. Bag ids can be zero or negative | Yes: item id and count |
| Bank | `bank[bagId] = { item, … }`, the same form; written only while the bank is open | Yes |
| Mail | `mailbox = { item, … }`, one entry per attachment, with `mailexp` when available | Yes: item id, count and attachment expiry |
| Own auctions | `auction = { bag = { item, … }, count, lastscan }`; each item has `auction=<expiry>` and, on the modern auction house, `aid=<auction id>` | Yes: quantity, expiry, auction id when present, and `lastscan` as the observation time. Buyout is not stored by BagSync and stays unknown |
| Money | `money` in copper, written at login and on every money change | Yes, when above zero |
| Currencies | `currency[currencyID] = { name, header, count, icon }` | Yes: id, `name` and `count` in `CurrencyBalancesObserved`; maximum and time are unknown, `header` and `icon` are not read, and entries without a positive count are counted as skipped |
| Equipped | `equip = { item, … }`: equipped items in scan order with empty slots left out, so the slot is not recoverable | **No**: `EquipmentObserved` needs a slot. Counted |
| Equipped bags | `equipbags = { bag = { item, … }, bank = { item, … } }` | No. Counted |
| Reagent bank, void storage | `reagents[bagId]`, `void` | No (no such container). Counted |
| Guild bank | `BagSyncDB["<realm>"]["<guild>©"] = { tabs, money, faction, … }` | **No**: there is no guild bank container in the inventory model, and the key is a guild name. Guilds are counted as skipped; names are not read into any output |
| Account-wide bank | `BagSyncDB["warband§"]` | No (not a character container). Counted |
| Professions | `professions[skillLine]` | No, not read |

**Storage capacity: not available.** The verified bags and bank lists retain occupied entries only, not total or free slots. Neither an equipped bag record nor an empty list establishes capacity.

### Observation time

The only observation time BagSync stores is `auction.lastscan`, set to `time()` at the end of every own-auction scan. Own auctions are therefore imported with that time when it is between 2004 and one day after the import (a later value is not believable and the auctions are imported undated, with the skip counted). After the scan, BagSync removes sold, cancelled and expired auctions from the list without changing `lastscan`, so the list can be newer than its time, never older. A scanned list with no auctions is imported as a dated observation of no listings.

`mailexp` is an absolute expiry written as whole Unix seconds in the attachment's item options. A mailbox scan adds the header's remaining days (converted to seconds and rounded down) to the scan clock. For predicted attachments, BagSync uses the send or auction-removal clock plus 30 days, or 3 days for outgoing cash-on-delivery mail. The reader compares `mailexp` directly with the current clock to prune expired entries. Neither `mailexp` nor `auction` is an observation time; bags, bank, mail, money and currencies are undated.

Which auction form the Forever client uses (`IsLegacyAH` or the modern one) is not verified against a live client; the parser accepts both.

## Mapping characters

Nothing is matched automatically. The preview lists the workspace's characters with their region and ruleset, and the importer chooses one for each BagSync character or leaves it out. When exactly one workspace character has the same name, it is pre-selected as a suggestion; it is still only imported after the confirm step. The BagSync realm label is never turned into a region, ruleset or realm, even when it reads "Forever PvE", and it is not stored in any event. Only characters that already exist in the workspace can be chosen, so import the Forever Atlas addon or Alts Forever first.

## Events and identity

Import uses the existing events through the shared section translation (`ImportTranslation.SectionsOf`). No new event type.

| Event | Event source |
| --- | --- |
| `AccountExportImported` (source `bagsync`, account alias unknown, game build unknown, `ExportedAt` = import time) | Import batch id: `ImportBatchId.For(workspace, "bagsync:" + SHA-256(file content hash + sorted character choices))` |
| `InventorySectionObserved` for Bags, Bank, Mail (`Source = "bagsync"`, partial, undated) | The chosen existing character id |
| `MailExpiriesObserved` (`Source = "bagsync"`, partial, undated; when at least one importable attachment has a valid expiry) | The chosen existing character id |
| `AuctionListingsObserved` (`Source = "bagsync"`, partial, observed at `lastscan` when believable) | The chosen existing character id |
| `CurrencyObserved` (`Source = "bagsync"`, partial, undated; legacy payload used by Inventory) | The chosen existing character id |
| `CurrencyBalancesObserved` (`Source = "bagsync"`, partial, undated; independent balances used by Characters, [ADR 0139](../decisions/0139-character-currencies.md)) | The chosen existing character id |
| `WorkspaceImportIndexed` | The workspace id |

No `CharacterObserved` is written: the import never creates a character or changes its name, level or last-observed time. The same file with the same choices is one batch and is recorded once.

Item locations are `bagsync:bags:<bag id>:<n>`, `bagsync:bank:<bag id>:<n>` and `bagsync:mail:<n>`, where `<n>` is the position in BagSync's list, not a slot.

## Dedup rule

The same as [Syndicator](syndicator.md): per character and container the newest observation wins (`SectionMerge.ShouldReplace` plus `SectionProvenanceMerge`), and quantities from two sources are never added together.

- Bags, bank, mail (including expiry), money and currencies are `Partial` with no observed-at. They fill a section nothing is known about, never replace a dated observation or an undated one from another source, and are refreshed only by a later BagSync import. Previously imported files with the same choices are still duplicates, so re-importing them does not backfill expiry events.
- Own auctions with a scan time are dated: they replace an older auction observation from any source and are replaced by a newer one.

We do not use the file's modification time or the import time as an observation time.

## Honest limits

- Sections are `Partial`. An item whose link was not available when BagSync scanned is not stored.
- A bank BagSync never opened, an empty mailbox, an auction list without a scan time and zero money are not imported: the file cannot tell "never seen" from "empty".
- Mail can include items BagSync predicted (mail sent between your own characters, ended auctions) rather than saw in the mailbox.
- Each expiry row represents one attachment, not a distinct message. Identical timestamps do not establish message identity, and no attached money or COD metadata is imported. Missing, malformed or out-of-range timestamps are ignored; import keeps the 100 earliest valid attachment expiries and counts the excess as skipped. Agenda reminders and the addon agenda export still require a dated mailbox observation, so these undated BagSync estimates do not trigger reminders.
- Battle pets and any entry without a plain item id and positive count are counted as skipped.

## Privacy and limits

The file is parsed by the bounded literal Lua parser (16 MiB, depth 32, entry limits; no code is executed). Further bounds: 200 realm tables, 1000 unit entries, 200 characters with inventory, 64 containers per section, 5000 items per section. Guild names and contents, character GUIDs, options and saved searches are not read into any output. The account folder name is never read. File content is not written to the audit log.

## Connector

`discover` lists `BagSync.lua` and reports the installed BagSync version ("source shape verified" for 20.52). The connector does not read, send or sync the file, because import needs the character choices made in the app.

## Fixture

`fixtures/savedvariables/BagSync.gen3.lua` is synthetic: invented characters and names, written from the layout above. It includes a guild, an account-wide bank, equipment and a reagent bag only to prove they are skipped.

## Not verified

- No build, spec, lint or app run. The React component imports command proxies that the next build generates.
- No real BagSync SavedVariables file from a Forever client was seen; the layout comes from reading the writer code only, and the fixture is hand-written in the form the client serializes tables.
- How BagSync treats a database with a different `forceDBReset§` at load was not read; other generations are refused here.
- Whether the Forever client offers the currency list API BagSync scans, so whether `currency` is ever filled there.
