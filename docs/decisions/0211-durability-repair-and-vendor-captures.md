# 0211 — Dated durability, repair quotes and stack vendor prices

**Status:** Accepted for B-408 and B-409. Unverified client data; B-007 is pending.

## Context

Players checking several alts need to know which gear was low on durability and what a repairer last quoted. For bag and bank stock, they need to know how the vendor floor compares with one auction listing after cut and deposit loss (B-366), without assuming a sale ([ADR 0142](0142-sell-through.md)) or treating reserved stock as available (B-398, [ADR 0144](0144-storage-advisor.md)).

## Decision

- Keep durability on the existing equipment snapshot and use its timestamp for every equipped slot read during it. Take one optional, separately dated repair quote when the player opens a repairer. Guard the APIs and require a readable nonnegative total and a consistent repair-needed flag. A non-repair merchant, missing API or failed read does not overwrite a usable quote; zero is a real reading. The addon performs no merchant interactions or transactions.
- A `repair-quote-observed` event on the character stream preserves the last quote by reading time; absent sections are not events. The app shows the quote's age and a display bracket: round down/up to gold for prices of at least one gold, to silver for prices of at least one silver, and otherwise show the copper reading. If both endpoints are equal display one value. This is not a forecast from present damage or a bound on a future bill. Use the existing gear and low-durability hooks in equipment audit, group run prep and login checklist; the capture gap points to a manual repairer visit.
- Capture an optional per-unit `vendorSellCopper` on each existing bag or bank row. Its age and quantity come from the same snapshot. Do not copy prices from the previous snapshot, the item catalog or a different stack. Count unknown stacks and units separately from explicit zero. Use the existing occupied-slot caps, the shared SavedVariables byte budget and one scalar per priced row, with a lookup cache only for the current scan. Repair quotes use normal snapshot pruning and clearing. Neither the root SavedVariables version nor the bag and bank section version changes.
- Reuse the existing auction valuation and recorded fees for the stock owner's market, without fixture quotes. Inventory item detail and Market Deals display the vendor observation beside that estimate. Show the net comparison only when both fees are known and the evidence qualifies; claimed or protected stock is marked, and a bound stack is not a vendor-vs-auction candidate. This is neither sell-through nor a sale recommendation. Existing auction flip floors and Sell cache advice are unchanged. The panel shows up to 200 rows per request, with unknown counts computed across the scope.
- Old exports and events remain readable. The pinned own-export layout continues to defer section validation to the reader. English and Norwegian Bokmål views label the new data unverified, irrespective of raw capture flags.

## Consequences

A later repair, gear swap or repairer discount can make the old quote inapplicable; the reading and quote ages are independent. Bank prices age independently of bags. A client may omit either observation entirely. B-007 must verify that the client APIs and events supply the expected fields and signatures. No builds, tests, CI or live client runs were performed for this change.
