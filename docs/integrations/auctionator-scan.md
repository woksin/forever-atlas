# Auctionator scan import (B-311)

**Format unverified.** This reads the player's own Auctionator price database from a SavedVariables file they choose in the app or configure in the Connector. The layout below is an assumption. It was not read from the addon's source (the repository was not reachable) and no file written by a WoW Forever client (Interface 16001) was inspected. The adapter may reject every real file. It is a read-only data integration, not an addon dependency.

Every observation is labelled **"Auctionator scan (user's own client), unverified format"**, provider id `auctionator-scan`.

## Use

1. Scan the auction house in game, then log out or reload so the client writes the file.
2. Open **Market → Sources**, find the Auctionator source and choose `<client>/WTF/Account/<account>/SavedVariables/Auctionator.lua`.
3. Review what was recognized. For each realm and faction key you want, type the region, ruleset and house of that market. A key left blank is not imported.
4. Import.

The browser sends the file text and its modified time to the local application. The text is parsed, never stored, and kept out of the command audit trail (`[NotAudited]`).

To import automatically, [configure a named Connector mapping](connector.md#watch-auctionator-scans-b-311), run `auctionator --dry-run <name>` to check the current file, then start `sync` before logging out or reloading. The Connector uses the same import command, file timestamp and validation. It ignores the existing file at startup and skips unchanged content after subsequent writes. **Settings → Data coverage** shows the last time the paired workspace received asks via Connector, separate from the age of those asks.

## Assumed layout (schema label `unverified-0`)

```lua
AUCTIONATOR_PRICE_DATABASE = {
  ["__dbversion"] = <whole number>,          -- optional; recorded in the schema label
  ["<realm and faction key>"] = {
    ["<item id>"] = {
      m = <minimum buyout, copper>,          -- the only value imported
      h = { ["<day>"] = <high> },            -- not imported; day keys date the entry
      l = { ["<day>"] = <low> },             -- not imported; day keys date the entry
      a = { ["<day>"] = <available> },       -- not imported; day keys date the entry
    },
  },
}
```

Entry keys of the form `d<N>` are also read as day indexes. The stored schema label is `unverified-0/db-<version or unknown>/<day layout>`, where the day layout is `day-tables`, `day-keys`, `mixed-days` or `no-days`.

## What is rejected, skipped or counted

| Seen | Result |
| --- | --- |
| Not literal SavedVariables data, or over the bounded parser's limits | Rejected with the parser's line, column and reason |
| No `AUCTIONATOR_PRICE_DATABASE`, or it is not a table | Rejected |
| The database or a realm key stored as a string (encoded or serialized) | Not decoded. The whole file is rejected, or that key is shown as unreadable |
| No realm key with at least one usable entry | Rejected |
| Item key that is not a plain positive item id (variants, pets, links) | Skipped and counted. Never mapped to a base item |
| Entry without a whole-number `m` above zero, or not a table | Counted as a rejected row |
| The same item id under two keys of one realm table | Both counted as rejected rows |
| Unknown `__` metadata keys | Ignored, with a warning |
| More than 25,000 priced items in the mapped keys | Refused whole. Nothing is truncated |

Imported: item id and minimum buyout only. **Asks, never sales.** No item name (shown as `Item <id>`), category, median, listing count, quantity, depth or history is taken from the file, and none is made up. The addon's `h`, `l` and `a` values are not imported because their meaning is unverified.

## Market scope

A realm and faction key is the addon's own text. Nothing is derived from it: no region, ruleset or house is parsed, suggested or defaulted. The player types all three for each key. The key is stored beside the observation as the provider's market key. Two keys cannot be mapped to one market in the same import, and the fixture's `Demo` markets are refused. WoW Forever blanks realm names, so one key may cover what the player thinks of as several realms; that is the player's call when mapping.

## Age

- The day index is assumed to count days from **2020-01-01 UTC** (unverified; the addon may also count in local time).
- Day indexes are used only when the newest one in the file lands between one year before and one day after the file's modified time. Then an entry is observed at the start of its newest day, never later than the file time. Evidence type `observed`. Precision is a day.
- Otherwise, and for any entry without a day index, the observation time is the file's modified time and the evidence type is `inferred`. That time is the latest the scan can have happened, not when it happened. Such a price is **never shown as fresh** by the screener, the item page or the scenario panel (it shows as aging at best, with the reason in the tooltip), and cannot trigger a watchlist alert.
- The browser or Connector supplies the local file time. A time more than ten minutes in the future is refused.

## Policy

Local, user-owned data. Manual import and opt-in Connector import send only to the local app. The Connector uses its existing loopback pairing; nothing is uploaded off the machine. Imported prices are kept as local market observations until the application data is deleted; the file is not kept. The addon's licence was not reviewed, which matters for redistributing its code or data, not for a player reading their own file.

## Limits and unknowns

- The whole layout, the epoch and the unit of `m` (assumed copper per unit) are unverified. Pin them from the addon's source or a consented sample before trusting any number.
- Manually importing a file again adds another observation. The Connector skips the last successfully processed hash for its path, mapping and pairing, but imports a changed database as a batch. Entries dated by file time can add points even for items that were not scanned again, which can raise the sample count behind the confidence label.
- Screens and features that judge age from the observation time alone (portfolio marks, Today, workshop costing, forecasts) do not yet apply the reduced freshness of an `inferred` time.
- Each priced item is one appended event. Large scans are slow.
- An existing item name from another source in the same market is replaced by `Item <id>`.
- Synthetic sample for specifications: `fixtures/savedvariables/Auctionator.synthetic.unverified-0.lua`. It was written by hand to match the assumed layout and proves nothing about real files.
