# ADR 0303: Derive vendor runs from observed purchase offers

**Status:** Implemented, unverified (B-503)

## Context

Inventory restock and Workshop production plans already say what to buy. Recipe vendor sightings (B-445) report a merchant's purchase offers, but were recipe-only and lacked coordinates and pack size. Vendor value (B-409) is what the merchant pays the player, not a purchase quote. Using it for a shopping total would reverse the direction of the trade.

## Decision

- Extend the existing recipe vendor observation additively, with bounded coin-only merchant offers in a separate list. Keep recipe sightings under their original cap. Store the client's bundle size and optional normalized player position at merchant open. Import, backup, and erase through the existing observation paths. No new event type or persisted run state.
- Derive the checklist for a selected character from positive, known effective restock shortfalls (including templates) and unchecked shopping lines on unfinished, non-archived saved Workshop plans assigned to that producer. Treat restock and plan purchases as separate needs and sum their quantities. Use the active character's own sightings and confirmed aliases; never assume another character can use a merchant.
- Assign each item to the observed eligible merchant with the lowest full-quantity cost, preferring known positions and then newer observations on ties. Round purchases up to whole bundles. Skip extended costs and insufficient limited-stock readings; do not split a line across vendors. Legacy offers without bundle size or costs outside the UI's safe integer range cannot produce a numeric total. Stock and prices describe the visit, not today's merchant.
- Prefer known Classic faction-capital map IDs, then group by map. Within a map start at the first vendor by name and choose the nearest remaining stop using normalized coordinates. This is a heuristic, not a pathfinder. Locations missing from observations stay visible as “location unknown” but do not enter the route.
- Export the existing private schema-1 `forever-atlas-route.json` through Connector `write-route`. The explicit write replaces the shared route cache, and the player explicitly adds those waypoints in the addon. There is no new generated file, scope, or TomTom behavior. Demo data cannot export.

## Verification and limits

Live Forever merchant API results, bundle/stock semantics, capital map IDs and map positions are unverified. Runs do not infer travel times, opening hours, discounts or future stock. Checklist checks are temporary and never complete Workshop purchases or buy anything in game.
