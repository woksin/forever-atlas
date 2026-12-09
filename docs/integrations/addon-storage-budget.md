# Forever Atlas addon storage budget

This is an audit of the addon writer, not the [SavedVariables v1 importer limits](addon-savedvariables-v1.md). Counts are rows or snapshots, not bytes. The writer admits at most 200 character keys and uses an existing conservative 12 MiB estimate for character sections. The estimate is not a serialized-file size or a parser guarantee: device-wide logs, the item catalog and local settings are separate, and a file from an older build can already exceed a current writer limit.

## SavedVariables writers

No active observer writes an unbounded list on this baseline. The item catalog had a gap: a supported catalog loaded above its documented 512-row bound could stay oversized because a new insert evicted only one row. The next catalog row write now trims such a catalog to the existing limit, oldest observation first (lower item ID first on equal times). An oversized catalog is not sorted or trimmed at login. No documented limit changed.

| Section | Writer | Maximum entries | Automatic retention |
| --- | --- | --- | --- |
| `characters`, `ForeverAtlasCharacterToken` | `Identity.lua`, `Schema.lua` | 200 keys; one fallback token per character | Refresh fixed identity fields; refuse a new key at the cap, never evict identity. |
| `bags` | `Bags.lua` | 480 item slots, with optional binding and vendor price scalars, plus up to six capacity rows | Replace the snapshot; cap the item scan and mark it partial when cut off. Slot stack counts use the existing item rows. |
| `bank` | `Bank.lua`, shared container reader | 480 item slots, with the same optional scalars as bags, plus up to eight capacity rows | Replace on a successful capture while open; same partial behavior as bags. |
| `equipment` | `Equipment.lua` | 31 combined occupied and known-empty slots | Replace the snapshot; inventory indices 0–30. |
| `repairQuote` | `RepairQuote.lua` | One dated total per character | Replace only on a usable quote at a repairer; prune or clear as a normal snapshot. |
| `money` | `Money.lua` | 1 purse snapshot | Replace on successful read. |
| `currencies` | `Money.lua` | 200 visible list positions; at most 200 distinct rows, optional name up to 200 bytes | Replace the partial snapshot from the capped visible list. No capture without supported readers; no history or header expansion. |
| `stats` | `Character.lua` | 1 snapshot, up to 6 named values | Replace when values are readable. |
| `talents` | `Talents.lua` | 8 tabs × 60 talents, plus one unspent-points value | Replace the snapshot from the capped client lists. |
| `professions` | `Professions.lua` | 16 skills | Replace the matching profession at the front; drop the least recently scanned skill first. |
| `recipes` | `Professions.lua` | 8 books × 320 recipes × 32 reagents | Replace the matching book; drop oldest scanned books first. Capped scans within a book, no retained per-recipe history. |
| `mail` | `Mail.lua` | 256 attachment item rows and 100 optional mail summaries | Replace while open; above-cap or unreadable attachment rows make inventory partial. |
| `outgoingMail` | `OutgoingMail.lua`, `StorageBudget.lua` | 64 successful sends per character × 12 attachments | Drop oldest sends at the cap; prune rows older than 30 days on send, login and export. One draft is held in memory and only a confirmed send is saved. |
| `auctionMail` | `AuctionMail.lua` | 100 combined invoices and unsold returns | Append newly seen mail IDs and drop the oldest captures first. Collected mail stays until dropped; this is not the inbox snapshot. |
| `auctions` | `Auctions.lua` | 150 own listings | Replace from the open owner view, with partial coverage if cut off. |
| `lockouts` | `Lockouts.lua` | 100 instance rows | Replace on saved-instance refresh; no history of resets. |
| `worldBuffs` | `WorldBuffs.lua` | 40 matching aura rows at most | Replace from 40 scanned aura positions. Buff expiry is a reading, not automatic storage pruning. |
| `instanceEntries` | `InstanceEntries.lua` | 200 entries | Append and drop oldest captures first. |
| `playedTime` | `PlayedTime.lua` | 200 snapshots shared with rested XP; 8 queued captures and 1 logout candidate in memory | Append and drop oldest captures first; retain the sequence high-water mark. Rested fields count toward the same byte budget and are aged/cleared with the snapshot. |
| `quests` | `Quests.lua` | 200 active IDs and up to 200 names; 20,000 completed IDs | Replace active and completed views independently. Completion history is a capped API scan, not a dated log of quest completions. |
| `reputation` | `Reputation.lua` | 200 standings and up to 200 legacy faction rows from the same scan | Replace both views of the same capped snapshot. |
| `foreverProgression` | `ForeverProgression.lua` | 1 legacy-points snapshot, 1 well-rested snapshot, 512 challenge rows and 38 allowlisted library-book rows | Replace each successfully read subsection independently. |
| `mounts` | `Mounts.lua` | 512 owned journal IDs | Replace the partial snapshot from a bounded, deduplicated journal scan. |
| `clientBuild` | `ClientBuild.lua` | 1 probe snapshot with fixed fields | Replace the probe; no version history. |
| `addonCost` | `AddonCost.lua` | 1 dated partial reading per character, up to 3 scalar metrics | Replace on logout or `/fatlas cost`. The table-size estimate uses the existing depth/byte-bounded budget walk, not a serialization; above-budget readings omit that metric. |
| `items` | `Items.lua` | 512 item IDs × up to 32 stat tokens, plus fixed metadata | Replace by item ID with newer observations; evict oldest first to admit a newer ID. The daily refresh interval is not an age limit. |
| `lootLog` | `LootLog.lua` | 2,000 combined window, source and item rows; 128 combined rows per window | Evict whole windows oldest first by capture index. |
| `observerErrors` | `Core.lua`, `ObserverErrors.lua` | 32 distinct failure rows per character, a count capped at 1,000,000 per row, and at most 32 pending rows before capture | Update and move a failing observer to the newest position, evict the least recently written row, prune by last failure or clear with normal Data controls. Fixed messages only; counts reflect retained occurrences. |
| `journal` | `Schema.lua` | 120 markers | Drop oldest markers first; keep the device sequence. |
| `sessions`, `activeSession` | `Sessions.lua` | 30 ended sessions and 1 active/paused session; 64 distinct loot rows per session | Drop oldest ended sessions first. Update the active session in place; additional distinct loot is marked truncated. |
| `capabilities`, `settings`, export metadata | `Core.lua`, `Schema.lua`, settings and window code | One capability flag per registered probe; fixed preference keys and scalar export metadata. Cleared invoice keys: at most 100 per saved character. | Replace current capabilities, preferences and metadata. Expired invoice keys are dropped when that character next scans invoices or clears invoice history. |
| `guide` | `Recommendations.lua` | 1 plan ID and 60 completed step keys | Replace on a different plan; toggling retains keys only for steps in the current validated plan. This is local user state, not observation history. |

Limits shown are for new writes by these observers. Legacy or unknown sections without a current writer are **unbounded** by addon retention policy and are not silently cleaned. The importer still has its independent safety limits.

## Generated caches (not SavedVariables)

The addon validates, scopes and reads these installed files; it does not append to them. A new companion export replaces the whole file. Expiry makes the cache unavailable; the addon does not delete it. These validation bounds do not apply to arbitrary on-disk input before the game loads it. Data controls never touch cache files, even when the cache has a name similar to an observation section.

| `Generated/` file | Accepted row cap | Maximum validity window |
| --- | --- | --- |
| `Recommendations.lua` | 200 Connector items, or 12 legacy actions, 60 steps and 1,000 item IDs | 7 days for Connector, 30 days for legacy advice |
| `Agenda.lua` | v1: 200 dates; v2: 200 dates and checklist rows combined, 200 character entries; up to 8 checklist rows per character and 100 overall | 7 days |
| `Shopping.lua` | 300 shopping rows | 6 hours |
| `RaidPrep.lua` | 300 assignments, each with 50 items (3 holding locations per item) and 50 manual checks | 6 hours |
| `Sell.lua` | 300 decisions | 6 hours |
| `Route.lua` | 300 waypoints | 24 hours |
| `Targets.lua` | 100 restock targets and 300 drop targets | 24 hours |
| [`Goals.lua`](addon-goals-v1.md) | 200 goals, each with 20 owners and 5 text hints; 256 KiB source JSON limit | 24 hours |
| [`Mail.lua`](addon-mail-v1.md) | 300 mail-plan rows, including reserve-held rows; 256 KiB source JSON limit | 6 hours |

B-448 and B-449 add scalars to existing bounded rows (one family mask per container, one attached-money amount per mail and one coverage flag per inbox). They do not add a retained history, increase row limits or bypass the section byte budget. Inbox scans still retain at most 100 mail summaries and 256 item rows.

## Settings → Data

Open Data to see approximate counts across the active account's saved characters. Counts are captured on entry and again after a confirmed change, not as new observations arrive. Arrays and similar lists contribute row counts; scalar snapshots count as one. No byte estimates or garbage collection are used to display these counts.

Choose **Prune observations older than 7, 30 or 90 days** or clear one section, then confirm. Clearing applies to that section across saved characters in the local database. Pruning uses each stored row's capture time where available, otherwise the snapshot time. Recipe books, the two quest snapshots and the Forever progression subsections have independent clocks; a quest's completion date is not known. Undated observations stay. Invoices that could still be visible at the mailbox are excluded from age-pruning. Explicitly clearing invoices retains only a bounded set of invoice IDs and expiry estimates until they can no longer match a mailbox read, avoiding replay as new invoices. Removal does not reorder surviving observation history, change `recordId`, or reset the loot index, played-time sequence or journal sequence.

Identity, collection preferences, guide progress, the active/paused session, unknown sections, other addons and generated caches are not cleared. Removing a snapshot leaves it unknown, not known empty; normal observation can collect it again. Cleanup advances the local generation through the existing export path; log out or reload manually to persist. It does not delete previously imported companion data. Back up with the game closed before deleting observations you may need later.

Live Forever checks remain open: dialog availability and behavior, representative oversized exports and round-trip replay, and login/reload timing before and after cleanup. No measured byte or performance savings are claimed.
