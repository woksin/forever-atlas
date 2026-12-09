# ADR 0011: Market observations as events, prices as reducers, one scope at a time

**Status:** Accepted for M2.

## Context

Spec §12.1 and §18.1 require that unlike markets are never joined, that missing data is never shown as zero, and that an ask is never presented as a sale. ADR 0004 requires live screens to read through Chronicle `IReadModels`.

## Decision

- **Market scope key.** `MarketKey` is `region/ruleset/house`, lower-cased, built only by `MarketKey.For`. The provider's own market key is kept for provenance and is never used as identity. The ruleset comes from the provider's grouping field, never from a number inside a market key.
- **Streams.** One event source per item per market scope (`MarketItemId`, a deterministic UUID). One per provider per market scope for feed health (`MarketSourceId`). Nothing reads across market keys.
- **Events.** `MarketSnapshotsObserved` holds one retrieval for one item: provider, provider market key, schema version, evidence type, retrieval time, the fixture flag and one or more timestamped snapshots (min ask, median ask, listings, quantity and optionally the ask book). `MarketBatchIngested` and `MarketRefreshFailed` record the outcome per feed. A null field means not reported or not listed.
- **Read models (reducers).**
  - `ItemPrice`: latest ask, reference price, depth within 5% of the ask, listings, spread, 24h and 7d change, volatility, sample count, confidence, observation and retrieval time, source. It keeps a rolling 7-day window so the statistics need no cross-stream read.
  - `ItemPriceHistory`: up to 1500 observations, the latest ask book as cumulative steps with its own timestamp, and coverage per provider.
  - `SourceHealth`: last attempt, success, data time, counts, last failure and consecutive failures.
- **Statistics (§12.5, robust statistics only).** The reference is the median of snapshot medians over 7 days and needs at least 3 priced snapshots; its method label is stored. Change compares against the observation nearest 24h (±6h) or 7d (±24h) earlier and is unknown when none is close enough. Volatility is the scaled median absolute deviation of log returns and needs 8 returns. Confidence rates the amount of evidence only. No forecast is produced.
- **Age and staleness are derived when read.** Reducers must be pure, so they store `ObservedAt`; the screens compute freshness (fresh up to 4h, stale after 24h).
- **Fixture isolation.** For a given item and market, a real observation replaces fixture state and a fixture observation never overwrites real state. The two are never blended into one series.
- **Shared contract.** `IItemPriceLookup` (`ForeverAtlas.Economy.Pricing`) is implemented by `ItemPriceLookup` over `ItemPrice`. An item with no observation in the market is absent from the result. `Source` is the provider id.

## Consequences

- `Observe<T>` filters in the application and does not page. The screener sends every price of a market to the browser. That is acceptable for dozens to a few thousand items; a full house needs a paged query or the analytics database the spec plans for M2.
- Loading the same fixture slot twice appends duplicate observation events. Reducers merge by observation instant, so read models do not change, but the event log grows. An idempotency key per provider, market and retrieval would stop that.
- `ItemPriceLookup` reads one instance per item. A bulk read is needed before Workshop prices large recipe trees.
- The quantity-aware acquisition cost of §12.1 is only shown as the cumulative book on the item page. It is not yet offered through the lookup contract.
- Depth is known only when a provider reports the book. The fixture reports it for the latest snapshot only.
