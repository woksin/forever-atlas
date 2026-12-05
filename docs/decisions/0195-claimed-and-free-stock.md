# 0195. Derive claimed and free stock from workspace evidence

Status: accepted (B-398). Not built or run.

## Context

Market stock can already be needed by an alt or a plan. These needs have different meanings: a restock target is a stock floor, a craft consumes units, and a wanted item's optional target is a price, not a quantity. Holdings are observations, not the current game inventory.

## Decision

`StockForItem` derives one item's position, dated holdings and source claims from the workspace's current read models. There are no new events or persisted balances. Deals and the Sell advisor use the same calculation, loading claim sources once per list, and request the item breakdown on demand. Retired characters (archived or linked away) and characters of the wrong demo/live mode do not contribute holdings or character-scoped claims.

Display each claim with its source, name or owner when available, requested quantity, and the units it adds to the balance. A claim with no quantity adds zero. Count quantities in this order:

1. **Never sell** is an unquantified workspace rule, not a request for every observed unit. Warn even if the numeric free balance is positive. Existing sell protections still apply.
2. **Effective restock targets** count once per active character: a personal target overrides the inherited target, otherwise the largest matching template target wins (ADR 0185). Different characters' targets add.
3. **Open item-holding goals** for the same active owner set share one floor (the largest goal quantity). That floor counts only the excess over those owners' restock. Different owner sets may reuse their own counted restock but not each other's extra goal units: no assumed allocation across overlapping sets. An explicitly scoped goal with no remaining active owners is omitted. Only the player's done mark closes a goal; reaching a holdings target is not permission to sell below it.
4. A **workspace reserve** and **unscoped item goals** are workspace floors. They can reuse all the units already counted in location-independent floors above them; the reserve has precedence in the breakdown, then the largest unscoped item goal. A reserve with only an earmark is unquantified.
5. **Open craft steps** of unfinished saved plans claim their inputs in addition to the floors because the inputs are consumed. Steps with a recorded inactive crafter are excluded. Completed steps no longer count when step inputs were saved; archived plans never count. Legacy plans fall back to the full saved reagent quantities until the crafts are complete; if those totals mix active and retired crafters and cannot be split, the legacy claim is shown without a quantity. Plans and open steps add; the balance does not credit expected purchases or outputs.
6. **Wanted items** of active owners are named, unquantified claims, even if seen in the owner's holdings. A restock target of 10 and a wanted entry for the same item still count 10, not 11. A goal of 15 for that owner adds 5, and a separate craft needing 4 adds 4 more.

Free stock is based on bags and bank. Mail, equipment and units listed at auction appear separately when observed and do not count. For fresh, complete evidence the balance is `held − counted claims`. The displayed free amount has a zero floor, with any deficit shown separately as over-claimed. For stale but complete coverage, compare fresh quantities alone with last-seen dated totals and label the range an estimate, not a ceiling or guarantee. With partial or missing coverage, show the fresh-observation endpoint and leave the upper end unknown. No usable dated observation means free stock is unknown, not zero. A deficit against incomplete evidence is explicitly a shortfall against observed stock. Use the shared evidence age, range and staleness rules (ADR 0190).

## Consequences

This is a workspace planning view, not an allocation of particular stacks, a transfer/binding check, or permission to sell. Market Deals and the Sell advisor show warnings; sell decisions and the addon/cache path are unchanged. B-369's addon “Needed for” remains out of scope. The B-392 card is absent on this track and can reuse the item query after integration.
