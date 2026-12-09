# ADR 0170: Wanted items extend the Market watchlist

**Status:** Accepted (B-364); verification pending.

## Decision

- The existing watchlist identifies an item in a market and already supports ask thresholds and alert delivery. It has no owner or holdings status. **Market → Wanted items** adds player intent keyed by workspace, owner character, and observed catalog item ID. Different characters can want the same item. The player can save or edit an optional positive unit-price target and a short note, or remove the entry.
- `SetWantedItem` requires an active workspace and an observed catalog item. The owner must belong to the workspace and have no `RetiredAt` ([ADR 0160](0160-character-identity-links-and-archive.md)). Later retirement leaves the entry visible and removable but no longer editable or eligible for the Screener’s Watchlist view; restoring or unlinking the character can make it active again. Entries never silently change owners.
- Scope the existing current-price query to the owner’s known region, ruleset, and auction house. Show the latest ask with provider, age and fixture label where applicable; no market, quote or ask means unknown, not zero. An ask equal to the target meets it. This comparison describes the last observation, not a guarantee of a current listing or notification. Existing price read paths, watch alert settings and delivery are unchanged.
- Positive holdings for the owner in observed bags, bank, or equipment mark the item done on read. Mail and own auction listings are not in hand. Completion can change with later observations; it does not establish that the player bought the item, and the list shows the observation’s age when available. No completion or price event is appended.
- Open entries augment the existing Screener Watchlist filter in the matching market, without creating watch entries or changing alert settings. Deals and Workshop shopping quantities are unchanged. No in-game actions or new game data.

## Data and compatibility

`WantedItemSet` and `WantedItemRemoved` record intent on the workspace stream. The `WantedList` reducer keeps up to 500 entries through the write path and removes its read model on `WorkspaceDeleted`, including notes. Deletion follows the existing event-retention policy; it does not rewrite event history.

Workspace export schema 2 gains optional `wantedItems` (owner ID, item ID, optional target copper and note). It contains no quotes or computed holdings status. Older files need no changes. Import validates shape and catalog IDs, remaps owners through the existing snapshot identities, and leaves out entries with missing, archived or absorbed owners with a warning. No alert thresholds are created or restored from this section.
