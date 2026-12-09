# ADR 0312: Show vendor purchase evidence on items

**Status:** Implemented, unverified (B-511)

## Decision

Inventory item details and item entity cards read the `Merchants` snapshots imported by [B-503](0303-vendor-shopping-run.md). They show the newest retained offer for the item, including vendor, zone, observed charge and bundle size, limited-stock count when recorded, observer and age. The query is scoped to the selected non-demo workspace. It does not read legacy recipe-only sightings or create its own merchant catalog.

The vendor buy floor is the eligible retained offer with the lowest copper per item, comparing bundle rates exactly and preferring newer observations on ties. Display the original charge and quantity (not a rounded unit price), and use the winning offer's own source and timestamp. Extended costs and unknown pack sizes cannot establish a floor; a recorded stock count must cover at least one bundle. A missing count is not displayed as a quantity or a promise of unlimited stock.

This is a historical acquisition reference, separate from auction prices and the NPC **sell** value in [ADR 0111](0111-e-vendor-floor.md). Evidence from another character is not proof of access, present stock or current price. Missing sightings produce no price, including in demo. There are no new events, import fields, persisted data or addon changes.

## Verification

The build, generated Arc proxy and browser behavior still need verification. Forever merchant API, stock and bundle semantics remain unverified in the live client.
