# ADR 0106: Import only the uncompressed Journalator ledger

## Context

[TheMouseNest/Journalator 0.48 (`5ae5814283c2fab31a2ffaa91a22f7d97508f313`)](https://github.com/TheMouseNest/Journalator/tree/5ae5814283c2fab31a2ffaa91a22f7d97508f313) is the last commit before the archive migration. Its root [LICENSE](https://github.com/TheMouseNest/Journalator/blob/5ae5814283c2fab31a2ffaa91a22f7d97508f313/LICENSE) is MIT, copyright 2021 plusmouse. We read the player's file with our own parser; no upstream code or assets are redistributed. The 0.48 TOC declares account-wide `JOURNALATOR_LOGS` (Interface `90100`); this pin is a storage format reference, not a recommendation to install it on Forever.

## Verified schema and decision

`Source/Initialize.lua` creates `JOURNALATOR_LOGS = {Version = 1, Invoices = {}, Posting = {}, Failures = {}}`. All rows include `time` (Unix seconds from `time()`) and `source = {realm, character, faction}`. The adapter requires a realm and character, does not import faction, and uses only these sections:

| Section and writer | Exact stored row fields besides `source` and `time` | Atlas behavior |
| --- | --- | --- |
| `Invoices[]`, `Source/Monitor/Mail.lua` | `invoiceType`, `itemName`, `playerName`, `value`, `count`, `deposit`, `consignment`, `itemLink` | Only `seller` and `buyer`. Use the item name and numeric ID from an item hyperlink when available; optional positive stack count. Do not retain `playerName` or the link. Sale proceeds are `value + deposit - consignment`; purchase expense is `value` (as in `Source/DataProviders/Invoices.lua`). Require the sale components and positive realized proceeds/cost. |
| `Failures[]`, `Source/Monitor/Mail.lua` | `failedType`, `itemName`, `count`, `itemLink` | `expired` and `cancelled` only. The upstream quantity is parsed from the mail subject or defaults to one upstream. There are no fees, price, lost deposit or posting ID. No cash. |
| `Posting[]`, `Source/Monitor/Posting.lua` | `itemName`, `buyout`, `bid`, `count`, `deposit`, `itemLink` | Calls to `PostItem` or `PostCommodity`, not confirmation of a successful posting. The commodity `buyout` is a unit ask, while `PostItem` passes its buyout argument. Do not normalize either into a trade price, realized fee or cash. |

`SaveInvoice` and `SaveFailed` log when mail disappears from the monitor's cache, not when an auction happens. This format has no general mail, vendor sales/purchases, loot, or crafting rows. The converter at [current source reference `9ab8acd9654291f5e2c6e624c637acf477018469`](https://github.com/TheMouseNest/Journalator/tree/9ab8acd9654291f5e2c6e624c637acf477018469) also recognizes an optional legacy `Vendoring` section, but it is not written by the 0.48 pin. Do not infer its schema. Current `Source/Archiving/Initialize.lua` migrates and clears `JOURNALATOR_LOGS`; vendor transactions, loot containers, basic mail and other newer entries live in `JOURNALATOR_ARCHIVE` stores. The embedded Archivist implementation uses LibDeflate print encoding, raw DEFLATE and LibSerialize binary tables. A safe reader would need bounded implementations for all three stages. Do not decode archives in this adapter.

Use a workspace-scoped, deletion-aware event-backed log with `Source = "journalator"`. User confirmation maps each source character to an existing workspace character. Stable keys replace neither earlier rows nor mappings. Atlas mail wins on potential overlap, and unmatched evidence is never summed. Do not send the legacy logs to Auction P&L: there is no reliable market/auction identity or link from a posting to its outcome. See the [integration guide](../integrations/journalator.md) for the overlap rule, validation and limitations.
