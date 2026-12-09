# Syndicator inventory import

**Source shape verified in the published addon package; live Forever client not verified. Not compiled or run.** This is a read-only data integration with plusmouse's [Syndicator](https://addons.wago.io/addons/syndicator), not an addon dependency.

## Source and pin

The task named `github.com/plusmouse/Syndicator`. That repository does not exist publicly (`git clone` answers "Repository not found", and no Syndicator repository is listed for the author), so there is **no commit SHA to pin**. The format was instead read from the author's published release package:

- Release **294** from Wago Addons, file id `BQenpLmd` (`https://addons.wago.io/download/BQenpLmd`), downloaded 2026-12-05.
- SHA-256 of the zip: `3c8b34f3da5c11ce398ea98ea704ce21be838d492c704b8f0191f3deb72926f5`.
- `Syndicator.toc`: `## Version: 294`, `## Interface: 120107, 120105, 16001, 50504, 38001, 20506, 11509` (16001 is Forever), `## SavedVariables: SYNDICATOR_CONFIG, SYNDICATOR_DATA, SYNDICATOR_SUMMARIES`.

Files read: `Syndicator.toc`, `LICENSE`, `Core/Constants.lua`, `Core/Utilities.lua`, `Tracking/Initialize.lua`, `Tracking/BagCache.lua`, `Tracking/MailCache.lua`, `Tracking/AuctionCacheLegacy.lua`, `Tracking/AuctionCacheModern.lua`, `Tracking/CurrencyCache.lua`, `Tracking/GuildCache.lua`, `Tracking/EquippedCache.lua`. The scratch copy was outside the repository and was deleted.

## Licence

`LICENSE` in the package reads "All Rights Reserved, Copyright (c) 2023-2026 plusmouse". We treat it as **reference only**: our parser is our own, no upstream code or assets are copied, distributed or executed, and only field names (facts about a file format) are recorded here.

## Data layout (verified in release 294)

The file is `Syndicator.lua` in an **account's** `SavedVariables` folder. `SYNDICATOR_DATA` is created with `Version = 2`, `Characters = {}`, `Guilds = {}`; a `Version = 1` file differs only in `details.hidden` instead of `details.show`, which we do not read. Both versions are accepted; anything else is refused. The import records the source version as `savedvariables-data-v2` (or `-v1`): it labels the layout, not the installed addon release.

| Section | Shape | Imported |
| --- | --- | --- |
| Character key | `Characters["<name>-<normalized realm>"]`. On clients with regional unique names (Forever), the realm part is Syndicator's regional ruleset name, not a realm | Shown for the user's choice only |
| Details | `details = { character, realm, realmNormalized, className, class, faction, race, sex, show }` | `character`, `realm`, `className`, `faction` shown in the preview only |
| Bags | `bags[bagIndex][slot] = { itemID, itemCount, iconTexture, itemLink, quality, isBound, hasLoot }`; an empty slot is `{}` | Yes: `itemID`, `itemCount` |
| Bank | `bank[bagIndex][slot]` with the same entry; on clients with bank tabs `bankTabs[tab] = { slots = { … }, name, iconTexture, depositFlags }` and `bank` is cleared | Yes, both forms; tab names are not read |
| Mail | `mail[n] = { itemID, itemCount, iconTexture, itemLink, quality, expirationTime }`, one entry per attachment | Yes: `itemID`, `itemCount` |
| Own auctions | `auctions[n] = { itemID, itemCount, … }`; the modern auction house form adds `auctionID` and `expirationTime` | Yes: quantity, and auction id and expiry when present. Buyout is not stored by Syndicator and stays unknown |
| Money | `money` in copper | Yes, when above zero |
| Currencies | `currencies[currencyID] = quantity`, `currencyByHeader` | Yes: id and quantity from `currencies` in `CurrencyBalancesObserved`. Names, maximums and observation times are unknown; `currencyByHeader` is not read; entries without a positive quantity are counted as skipped |
| Guild bank | `Guilds["<guild>-<realm>"] = { bank = { { slots, name, … } }, money, details = { guild, realm, faction, … } }` | **No**: there is no guild bank container in the inventory model, and the key is a guild name. Guilds are counted as skipped; names are not read into any output |
| Account-wide bank | `Warband[1] = { bank, money, details }` | No (not a character container). Counted |
| Equipped | `equipped[slot]` | No. Counted |
| Void storage, container info | `void`, `containerInfo` | No |

**Storage capacity: not available.** The verified layout documents empty slot entries, but does not establish complete slot coverage for each container or a size/free-slot mapping in `containerInfo`. Neither is used as capacity evidence.

Syndicator writes **no observation timestamp** anywhere in `SYNDICATOR_DATA`. The only times are mail and modern-auction `expirationTime`, which are computed expiries, not observation times.

Which auction form the Forever client uses (`AuctionCacheLegacy` or `AuctionCacheModern`, chosen by `IsLegacyAH`) is not verified against a live client; the parser accepts both.

## Mapping characters

Nothing is matched automatically. The preview lists the workspace's characters with their region and ruleset, and the importer chooses one for each Syndicator character or leaves it out. When exactly one workspace character has the same name, it is pre-selected as a suggestion; it is still only imported after the confirm step. The Syndicator key and realm label are never turned into a region, ruleset or realm, and are not stored in any event. Only characters that already exist in the workspace can be chosen, so import the Forever Atlas addon or Alts Forever first. Unknown region or ruleset is fixed with the existing mapping in Settings.

## Events and identity

Import uses the existing events through the shared section translation (`ImportTranslation.SectionsOf`):

| Event | Event source |
| --- | --- |
| `AccountExportImported` (source `syndicator`, account alias unknown, game build unknown, `ExportedAt` = import time) | Import batch id: `ImportBatchId.For(workspace, "syndicator:" + SHA-256(file content hash + sorted character choices))` |
| `InventorySectionObserved` for Bags, Bank, Mail | The chosen existing character id |
| `AuctionListingsObserved` | The chosen existing character id |
| `CurrencyObserved` (legacy money and currency payload used by Inventory) | The chosen existing character id |
| `CurrencyBalancesObserved` (independent balances used by Characters) | The chosen existing character id |
| `WorkspaceImportIndexed` | The workspace id (so removing the workspace removes the batch) |

No `CharacterObserved` is written: the import never creates a character or changes its name, level or last-observed time. The same file with the same choices is one batch and is recorded once. Every section event carries the batch id and, since the provenance change, an optional `Source` (`syndicator` here; `forever-atlas-addon` or `alts-forever` for the other imports; null on events recorded earlier). The character, directory and inventory read models keep the source per container, and Inventory (observation state and currency), the character page and the data coverage page show it.

Item locations are `syndicator:bags:<bag>:<slot>`, `syndicator:bank:<bag or tab>:<slot>` and `syndicator:mail:<n>`.

## Dedup rule

Per character and container the newest observation wins, using the existing `SectionMerge.ShouldReplace` plus `SectionProvenanceMerge` (inventory read models only; progression, lockouts and mail expiry are unchanged). Because Syndicator has no observation time, every Syndicator section is `Partial` with no observed-at, which makes it the oldest possible observation:

- It **fills** a container nothing is known about (for example mail or own auctions on a character that came from Alts Forever).
- It **never replaces** a container that already has a dated observation, or an undated one from another source.
- It **refreshes** a container whose current observation is also undated and also from Syndicator (`SectionProvenanceMerge`: an undated observation replaces an undated one only when both record the same non-null source). Events recorded before `Source` existed have a null source, so they are never refreshed this way.
- Any later dated observation from another source **replaces** it.

Quantities from two sources are never added together. The preview says which of bags, bank and money the chosen character already knows and will keep. We do not use the file's modification time or the import time as an observation time: that would let stale Syndicator data overwrite a newer real observation.

Consequence: importing a newer Syndicator file refreshes containers an earlier Syndicator import filled, and nothing else. Two different-source undated observations never replace each other, and the first one in event order stays.

## Honest limits

- Sections are `Partial`. A slot whose item data was not cached when Syndicator scanned is stored as empty.
- A bank Syndicator never opened, an empty mailbox, an empty auction list and zero money are not imported: the file cannot tell "never seen" from "empty".
- Mail can include items Syndicator predicted (mail sent between your own characters, auction buyouts) rather than saw in the mailbox.
- Mail expiry is per attachment in Syndicator and is not imported into the mailbox expiry model.

## Privacy and limits

The file is parsed by the bounded literal Lua parser (16 MiB, depth 32, entry limits; no code is executed). Further bounds: 1000 character entries, 200 characters with inventory, 64 containers per section, 1000 slots per container, 5000 items per section. Item links, icons, tab names, guild names and guild contents are not read into any output. The account folder name is never read. File content is not written to the audit log.

## Connector

`discover` lists `Syndicator.lua` and reports the installed Syndicator version ("source shape verified" for 294). The connector does not read, send or sync the file, because import needs the character choices made in the app.

## Fixture

`fixtures/savedvariables/Syndicator.v2.lua` is synthetic: invented characters and placeholder links, written from the layout above. It includes a guild and an account-wide bank only to prove they are skipped.

## Not verified

- Syndicator's `currencies` shape was read from the package; no real file was seen. The independent snapshot follows [ADR 0139](../decisions/0139-character-currencies.md) and does not borrow the money snapshot's time or coverage.

- No build, spec, lint or app run. The React component imports command proxies that the next build generates.
- No real Syndicator SavedVariables file from a Forever client was seen; the layout comes from reading the writer code only.
- BagSync has its own adapter: see [BagSync inventory import](bagsync.md).
