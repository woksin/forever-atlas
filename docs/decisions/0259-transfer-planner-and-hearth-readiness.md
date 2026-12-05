# 0259 — Transfer checklists from existing intent and observed hearth readiness

## Status

Accepted. The transfer checklist is written, not built or tested on this track. Hearth readiness already existed.

## Context

[B-103](../product/BACKLOG.md) had two adjacent entry points. The Inventory item detail transfer preview lists observed sources for a manually entered amount. Mail routing can follow a saved production plan through a player-authored rule. It already checks binding, scope and reserves, and [ADR 0166](0166-mail-routing-capacity-guard.md) adds dated capacity with [ADR 0231](0231-bag-families-and-inbox-gold.md) separating general and specialty slots. [ADR 0195](0195-claimed-and-free-stock.md) counts restock, craft, reserve and goal claims separately from evidence. The missing path was from existing player intent to a short, copyable transfer checklist without authoring mail rules.

B-411 already has a [client observer and both app views](0212-observed-travel-and-purse.md). The observer reads `GetBindLocation` and hearthstone item cooldown when available; it never uses the item. Character detail and the login route already show bind, readiness estimates (a range for older readings) and age in English and Norwegian Bokmål. The existing `character-hearth-observed` event and the optional character `hearth` section (`observedAt`, `bindLocation`, `remainingSeconds`; saved variables also carry `version` and `completeness`) continue to round-trip through the workspace snapshot. No new hearth capture, fixture or schema is needed.

## Decision

- **Inventory → Transfer checklist** previews one recipient and one item. Its target is the greater of effective restock (including templates) and the highest open item-holding goal with that active owner, plus inputs to the owner's unfinished craft steps. A legacy plan total contributes a target only when its craft steps all resolve to the same active crafter and at least one is unfinished. Shared and workspace-wide goals protect stock but do not name a delivery destination.
- Only complete, recently dated recipient bags and bank establish a shortfall. A dated partial donor reading is a lower bound; only observed unbound units can move. Donors must have matching known realm, faction, account alias, region and ruleset. Retired characters, identity aliases, mixed demo/live stock, equipped items, auctions and inbox stock cannot supply transfers. Use retained sends to avoid offering already-sent bag items, and refresh any bank holding of the item that predates a send. Advise checking inbox or in-transit evidence before planning another send of that item.
- Reuse counted B-398 claims, including workspace reserves. Protect each owner's target and scoped shared goals from depletion. A proposed transfer may satisfy the recipient's claim, but not consume the units backing other counted claims. Name-only claims do not add quantities; observed gear-set items remain protected.
- Use the mail guard's dated general bag-space reader for the recipient and any sender who must retrieve items from the bank. Count stacks per sender without assuming merges across senders, merges with occupied destination stacks, or compatibility with specialty bags. Unknown stack size permits at most one unit per sender. Choose the greatest feasible coverage of the shortfall, then the fewest sender groups; a group may include a bank pickup before mailing. Show the relevant stock, stack and capacity evidence ages. Actual mailbox capacity is not observed, so even a checklist that fits is only an estimate.
- The copy action contains localized plain text, evidence ages and the demo label when applicable. No checklist is saved, so no event, backup, restore, deletion or import contract is introduced. [Sell hints](0149-addon-sell-hints.md) have a scoped cache channel, but it is specific to sell hints; this optional addon checklist export is not implemented. No MCP tool or catalog version change.

## Consequences

A checklist does not claim stock or slots. Different previews can compete for the same stock or space and must not be combined; this is not a global multi-item scheduler. Conservatism can leave a shortfall even when another in-game route is possible. Verify recipient, stock, bank pickups, stack rules and actual mailbox room in game; import new observations before previewing again. Forever client verification for hearth APIs and capacity evidence remains open under B-007.
