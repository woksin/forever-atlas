# ADR 0125: Restock targets per character, compared with observed bags and bank

**Status:** Accepted; not built, proxies not generated, replay and client behaviour not verified.

## Context

Players keep a standing stock of reagents, ammunition, food, potions and raid consumables, and restock addons tell them what is missing. Atlas already observes bags and bank per character, protects stock in the Sell advisor ([ADR 0107](0107-sell-advisor.md)) and exports a shopping list to the addon. It has no licensed item data, so it cannot ship lists of "class reagents" or consumable IDs.

## Decision

A **restock profile** is a stream per workspace and character (`Inventory/Restock`), keyed deterministically so saving replaces it. It holds rows of item ID, display name, target quantity and an optional note. One command, `SaveRestockProfile`, writes the same rows to every chosen character; that is how a profile is applied to several characters. An empty list clears a profile. Atlas ships no item lists or IDs: the player picks from the observed item catalog, from items observed in the inventory, or enters an ID. The stored name is the one chosen or entered; screens and exports prefer the observed catalog name when the item has been observed.

Only targets are stored. The **shortfall** is derived on read from the character's last bag and bank sections:

- Bag and bank quantities are shown separately and summed. Mail, auction listings and equipped items are not counted.
- A location that was never observed is unknown. A partial section gives the quantity it lists and unknown for an item it does not list.
- The shortfall is a number only when bags and bank are both complete. Otherwise it is unknown, except that stock already at the target is "at target" whatever the other location holds.
- A stale (over seven days) complete observation still gives a shortfall; the view shows each section's age and a stale warning.

**Shopping.** The existing flow is reused; there is no new addon cache format. The Workshop shopping export accepts an optional `includeRestock` flag that adds the selected character's known shortfalls to the same schema-1 document, summed into a plan row for the same item or added as a row with the same `source`. The Restock view also feeds its summed known shortfall into the existing text, CSV and Auctionator shopping-list export. Unknown shortfalls add nothing.

**Sell advisor.** After the existing protections, a character's transferable stacks of a target item are marked Keep with the reason "Restock target" until current stacks cover the target. Stacks are kept whole, as with the reserve; a stack kept for another reason counts towards the target; a stale stack is kept without counting. The addon sell export's Keep reason gains "Restock target".

**Today.** An optional hint appears while a character has a known shortfall. It reads "Restock below target before raid" and names the raid time only when an upcoming, non-cancelled raid plan lists that character; otherwise it is an informational line.

Profiles are in the workspace export as an optional `restockProfiles` list and are removed on workspace deletion through the projected-ID list.

## Consequences

The addon shopping export needs a Workshop plan to carry restock rows; there is no restock-only addon export. Whole-stack keeping can protect more than the target. The shortfall query combines three live observations per workspace, including full character details, and re-evaluates each minute. Exported profiles are not imported back yet. There are no demo fixtures for restock profiles. Soul shards and other items are ordinary rows; nothing is class-aware.
