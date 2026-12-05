# ADR 0027: One availability policy for non-bag stock

**Status:** Accepted.

## Context

Mail attachments and own auction listings are imported and shown in Inventory, but ADRs 0021 and 0026 left them out of stock: Workshop, transfers, the shopping list and Today counted bags and bank only. Excluding a player's own uncollected mail understates stock; counting listings overstates it, because they may sell.

## Decision

`AccountSnapshot` owns the single availability rule (`IsAvailableStock`, `IsAvailableTo`, `AvailableTo`, `AvailableTotals`, `BreakdownOf`). Every consumer calls it: the Workshop production plan (producer choice, stock, price-book owned stock), the Workshop comparison, the skill path price book, the transfer planner, the shopping list export and Today disposal candidates. The Inventory totals use the same breakdown. Raid readiness does not read stock and is unchanged.

- **Bags and bank**: available, as before; the only transfer sources.
- **Mail attachments**: available to the receiving character only when the policy counts mail, the mail snapshot is known (the existing seven day rule; stale or unknown is not counted) and the character has no cash-on-delivery row. The import does not tie attachments to mail rows, so one COD row keeps all of that character's mail out. A character with no observed mail rows (older snapshot) cannot be shown to have COD and is counted. Labelled "in mailbox (snapshot)". Another character's mailbox is never a source: moving it needs a transfer step, so the transfer planner and Workshop draw only from bags and bank there. The planner shows what the recipient already has in its mailbox without subtracting it from the requested additional copies.
- **Own auction listings**: never available. With "count unsold listings as recoverable" on, they appear as a separate lower-confidence quantity in Inventory totals only; nothing allocates them.
- **Default**: mail counted, listings not. Mail is the player's own item; the label and the toggle keep the assumption visible. This changes totals and plans that previously ignored mail; with mail off, results equal the previous behaviour.
- **Storage**: a per-workspace event `availability-policy-set` on a per-workspace event source, read through `WorkspaceAvailabilityPolicy`, loaded by `AccountSnapshot.Load`. It is stored server side, not in the browser, because the rule is evaluated on the server by queries that all must agree; existing events are unchanged. No row means the default.

## Consequences

All screens agree for a workspace and a change refreshes them through the account revision. Equipped copies remain uncounted. COD is judged per character, not per attachment; it errs towards under-counting. Mail expiry is not considered when counting (a mail close to expiry still counts). Auction escrow, sold proceeds, account and guild storage remain unobserved.
