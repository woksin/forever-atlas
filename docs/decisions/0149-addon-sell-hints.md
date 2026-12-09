# 0149 — Cache observed sell hints for the addon

## Status

Accepted. Not built, tested, or verified in a live client on this track.

## Context

[ADR 0142](0142-sell-through.md) counts observed sales, expirations and cancellations, not active or vanished listings. [ADR 0146](0146-price-band-sell-through.md) uses `ObservedListingLog` or Journalator postings and historical market asks to band outcomes when the evidence supports a match. Players can use that evidence in game without treating an observed rate as a prediction or having the addon act on it.

## Decision

- Export a separate schema 1 `sell-hints.json` for one imported character in a non-demo workspace. Reuse the price-band summarizer, the 30-day outcomes window, source precedence and sample floor. Fixture market data is excluded. Use only the character's identified items; consider at most 100 candidates, ordered by total observed outcomes and then item ID, before fetching keyed histories. Export one band per item only if at least one band has ten matched outcomes and a positive observed sell-through. Prefer a higher observed rate, then a larger sample, then the near-market band, then below-market.
- Reuse the local scoped writer and opt-in sync refresh from [ADR 0145](0145-connector-cache-refresh.md). `Generated/SellHints.lua` is TOC-listed and has a schema-only release fallback. Connector checks the configured workspace, account alias, character key, build and `sell-hints` scope discriminator. The addon rechecks live identity, build and freshness. The six-hour lifetime starts at export time and is not extended by copying the file. See the [wire contract](../integrations/addon-generated-data-v1.md#sell-hints-cache).
- Show band, observed rate, sample and as-of time in the existing Sell tab and item tooltips. No posting, pricing, bag, protected-button or other game actions consume this cache. Missing or inadequate evidence stays unknown, never zero or a default band.

## Consequences

The cache is a manually exported snapshot, not a current ask or a prediction. Capping candidates also caps history reads but may skip lower-volume items with usable evidence. Scope, expiry and the cap can all leave an item unknown. Players still make and execute their own decisions. The existing Keep/Post/Vendor cache is unchanged.
