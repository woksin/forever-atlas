# 0148 — Show current storage insights on Today and MCP

## Status

Accepted. Not built or run.

## Context

The [Storage advisor](0144-storage-advisor.md) has current advice and the latest capacity observations, not a history of capacity or advice as of a Recap period. Putting the current view in Recap would make it look like a past-period result.

## Decision

- Today flags near-full bags only when general-purpose capacity is positive, at most five of those slots are free, and the observation is current by the shared seven-day freshness rule. Five slots is a display threshold, not a game limit. Stale, undated or incomplete general-purpose capacity does not signal bag pressure. Confirmed vendor candidates and cross-location partial stacks also surface the alert; surplus alone does not. Surplus remains visible in the Storage advisor.
- MCP catalog 1.4 adds a read-only storage tool with paged bag capacity, vendor candidates and consolidation hints. The tool reads the same snapshot through the validated grant's workspace ID; all contributing reads are scoped to that workspace. There is no workspace selector. Page validation precedes the existing per-grant audit HMAC. Names use the existing clipped, untrusted observation envelope and nested partial-stack locations are bounded.
- Today and MCP use only the backpack and general-purpose equipped bags (IDs 0–4 with subclass null or 0) for bag totals. In MCP, unavailable total and free counts stay null, dated counts retain their observation time and freshness, and observed keyring and specialty bags are listed separately. Surplus is not a sell recommendation. No storage actions or additional game data are introduced.
