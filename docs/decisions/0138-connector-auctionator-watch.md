# ADR 0138: Watch Auctionator scans with the local Connector

**Status:** Accepted for B-311

## Context

Manual Auctionator import accepts the player's own SavedVariables in the assumed `unverified-0` layout. The realm and faction key is not a reliable market identity. The game writes this file on logout or reload, not on every scan.

## Decision

- Opt in by adding a named entry to `auctionatorSources` in the private `connector.json`. Each name identifies one approved root, optional relative install path, account folder and exact realm/faction-key-to-region/ruleset/house mapping. Reject missing or incomplete mappings. Do not infer a market or store mappings on the server.
- In `sync`, watch only the fixed account-level `Auctionator.lua` under that path. An existing file at startup is a baseline, not a new scan. After a change, wait for the quiet period and reuse the Connector's bounded, stable read. Never interact with the client to trigger a write.
- Send through the existing loopback pairing to the same import command used for manual uploads. Do not copy the parser. `auctionator --dry-run <name>` checks the current file through the same validation and reports what would be imported, without recording prices, coverage or a cursor.
- Store the last successfully processed content hash and time in the local cursor, scoped to the path, mapping and pairing. Skip unchanged contents even if the client rewrites the file. This is local deduplication, not a server idempotency guarantee if the Connector stops after posting but before saving its cursor.
- In Settings → Data coverage, show the last successful Connector import with usable asks for the paired workspace, separate from scan age. Keep the same unverified source and asks-only evidence for both manual and Connector imports.

## Consequences

Players must configure a mapping and start `sync` before the write they want to catch. Manual import remains available. No file layout or real-client write behavior was verified; the assumed layout may reject real scans. See the [Auctionator integration](../integrations/auctionator-scan.md) and [Connector setup](../integrations/connector.md#watch-auctionator-scans-b-311).
