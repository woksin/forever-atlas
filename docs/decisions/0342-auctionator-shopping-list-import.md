# ADR 0342: Preview and confirm imported Auctionator lists

- **Status:** Implemented, unverified
- **Backlog:** B-536

## Context

Players already maintain lists outside the Atlas. Importing their choices must not start an auction search, buy anything, or silently change a wanted list, watchlist or restock profile. Auctionator prices and their market mappings are a separate import (B-311). [ADR 0114](0114-local-addon-price-sources.md) explicitly blocks external ingestion of TradeSkillMaster SavedVariables pending the terms and provenance review in B-325. There is no existing TSM adapter to extend; we don't read TSM groups, operations, caches or exports as a workaround.

## Decision

- In **Market → Wanted**, preview a player-selected `Auctionator.lua` SavedVariables file or paste the current Auctionator batch export (`list^entry^entry`, one list per line). Follow the [Auctionator 357 format evidence](0268-auctionator-shopping-export-and-journalator.md). Read `AUCTIONATOR_SHOPPING_LISTS` (except temporary lists) and list-based `AUCTIONATOR_SELLING_GROUPS` favourites/custom groups. Ignore recent searches, hidden items, rules-based groups and price data. The fourteenth advanced-search field, if a supported positive integer, supplies the previewed quantity; other search filters aren't imported as item identities.
- Use the existing bounded literal Lua parser and a bounded JSON upload, with limits of 16 MiB for a SavedVariables input, 256 KiB for a pasted export, 32 lists, 500 total entries, 120 characters per list name and 512 per entry. The raw command content is not audited. The preview writes no events and does not persist lists. No third-party lookup: a plain name must match exactly one distinct ID in the workspace's observed catalog (case-insensitive); a positive explicit ID is shown even if unobserved. Ambiguous names, search filters and unrecognized terms remain unresolved.
- Each list can default to a destination, and each item may override it or be skipped. Confirm one resolved item at a time. A wanted item requires an observed catalog entry and an active character; import refuses to overwrite that character's existing wanted entry. Watchlist entries require a selected market; optional membership in an existing group uses the same additive confirmation as watchlist suggestions (retaining other groups and tags). Restock requires an active character and an explicit positive quantity, prefilled only when supplied by Auctionator. Restock uses the existing compare-before-write bulk-edit command for one profile, appending to its personal targets without replacing an existing item. Reuse the existing event schemas and change history.
- The Connector command `auctionator --shopping-lists <mapping-name>` reuses the configured Auctionator source, confined path, stable snapshot and list parser. It prints an explicitly requested **private** copy/paste export, not diagnostics; nothing is uploaded or written automatically. Do not share the output. A list containing the export separator can be previewed from the SavedVariables file directly instead.

## Verification

Build, generated proxies, automated checks and in-app/Connector operation have not been verified. The supported layouts were read from Auctionator 357 source; saved files from actual WoW Forever sessions and other Auctionator releases have not been exercised.
