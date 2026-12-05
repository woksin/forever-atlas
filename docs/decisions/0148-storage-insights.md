# 0148 — Show current storage insights on Today and MCP

## Status

Accepted. Not built or run.

## Context

The [Storage advisor](0144-storage-advisor.md) has current advice and the latest capacity observations, not a history of capacity or advice as of a Recap period. Putting the current view in Recap would make it look like a past-period result.

## Decision

- Today summarizes the existing advisor. Flag a character as near full only if its bag total is positive, its free count is known and at most five, and capacity evidence is current by the shared seven-day freshness rule. Five slots is a display threshold, not a game limit. Do not draw a conclusion about bag pressure from stale, undated or incomplete capacity. Count confirmed vendor candidates per character and item, and count distinct items for cross-location partial stacks and surplus. These are counts from observed stock, not claims about unseen stock.
- MCP catalog 1.4 adds a read-only storage tool with paged bag capacity, vendor candidates and consolidation hints. The tool reads the same snapshot through the validated grant's workspace ID; all contributing reads are scoped to that workspace. There is no workspace selector. Page validation precedes the existing per-grant audit HMAC. Names use the existing clipped, untrusted observation envelope and nested partial-stack locations are bounded.
- Capacity and advice remain observations. In MCP, unavailable total and free counts stay null, and dated counts retain their observation time and freshness. These counts do not imply all free slots accept all items, and surplus is not a sell recommendation. No storage actions or additional game data are introduced.
