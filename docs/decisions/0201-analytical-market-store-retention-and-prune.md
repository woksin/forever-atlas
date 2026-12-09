# ADR 0201: Analytical market store, downsampling, retention and prune

Status: Accepted (B-010, and the retention, dry-run and prune parts of B-382). Unverified: no build, test or runtime check was run.

## Context

Market observations arrive as `MarketSnapshotsObserved` events. The only derived history was the `ItemPriceHistory` read model, capped at the 1,500 newest points per item. Forecasts, backtests and price bands read it, so a busy item lost its older history silently, and nothing could be thinned or removed on purpose. Spec §6.2 asks for an analytical SQLite store with a raw window, hourly and daily aggregates and retention per source. B-382 asks for per-source retention settings, a dry run and a prune that never touches goals or ledger rows. ADR 0188 delivered the read-only storage view and left this open.

Chronicle events are immutable and are the source of truth.

## Decision

### What is and is not retained

- Retention, downsampling and pruning apply to **derived analytical data only**: the new SQLite file `market.db`.
- **No Chronicle event is changed or removed, by anything in this ADR.** The `MarketSnapshotsObserved` events that the observations came from stay in the event log after a prune. A prune therefore shrinks `market.db` only; it does not free the disk space the events use, and it is not a way to erase data. The interface says this next to the prune button.
- Read models (the read-model SQLite database) are not touched either. `ItemPriceHistory` stays a bounded read model of the 1,500 newest points per item and still backs the item chart.

### Store

- `MarketAnalyticsStore` (`Market/Analytics`) owns `market.db`. Path: `ConnectionStrings:Market` when set, otherwise `market.db` beside the read-model database. Compose and the Aspire host set it explicitly. The store is unavailable (no file, no prune) when the path is not a separate local file: it refuses the read-model database path and any name of the Chronicle cluster's databases.
- Two data tables. `observations`: one row per market key, item, source, fixture flag and observation instant, with minimum ask, median ask, listings and quantity. `aggregates`: one row per the same series, resolution (one hour or one UTC day) and bucket start, with sample count, priced count, lowest, median and highest minimum ask, and the first and last observation instant, and the first and last instant that had an ask.
- Two bookkeeping tables, which a prune never deletes from. `processed`: the last event sequence number stored per market key and item. `pruned_through`: per source, the highest raw cutoff a prune has applied (the watermark).
- The reactor `project-market-analytics` writes observations from `MarketSnapshotsObserved`. It is not once-only, so it fills the store from existing events. Each event is stored once: the store remembers the last sequence number per item stream (market key and item, the partition in which Chronicle keeps order) and skips an event at or below it, in the same transaction that writes the rows. A replay of the reactor therefore changes nothing and brings no pruned raw rows back, whether or not their buckets still exist.
- Only `Record` (the reactor) and `Prune` create the file and its schema. A preview or a read opens it read-only and returns nothing when the file or its tables are missing.
- A read takes raw observations and buckets in one SQLite transaction, so a concurrent prune is seen entirely or not at all.

### Downsampling

- Downsampling happens at prune time, never on read and never in the background. Until the first prune the store holds only raw observations.
- A prune turns the raw observations before the raw cutoff into buckets: per source, market, item and fixture flag, one bucket per UTC day and one per hour. A bucket keeps **minimum, median, maximum and count**, plus how many observations had an ask and the first and last instant. An observation without an ask counts as a sample and never as a price of zero. Cutoffs are starts of UTC days, so a day is aggregated once, from all of its observations.
- **Late data.** A new event can carry an observation older than the watermark (a late import, or a correction). It is stored raw like any other and stays raw until the next prune, which folds it into the bucket that already exists: sample count, priced count, lowest, highest and the first and last instants stay exact. The median cannot be recomputed without the pruned observations, so it is set to NULL when both the bucket and the late observations had prices; readers treat that bucket as a missing price rather than use a stale median. A correction of an instant that was already pruned counts as one more sample, because the original observation can no longer be found. If the day's buckets are past their own cutoffs, the late observation is removed without a bucket.
- No single value stands in for a bucket as if it had been observed. Readers get the range and the counts:
  - **Forecasts and backtests** (`MarketPriceHistorySource`) read raw observations and, beyond the raw window, hourly buckets, then daily buckets. A bucket enters the series as its median at its last observation instant (so a cutoff never sees a later price), marked with `PriceObservation.Aggregate` (resolution, sample count, low, high). A period is never read at two resolutions. The source label states how many entries are medians of how many pruned observations, and a forecast whose data window contains any gets the new confidence reason `AggregatedHistory`, which lowers confidence one step. A backtest never scores a bucket median as a realized price: a cutoff whose target falls on an aggregated entry counts as missing its realized price, and each item result reports how many of its observations were aggregated. If the store has nothing for a series, the bounded read model is used as before.
  - **Price bands** (panel, relist worklist, sell-through value, sell hints) still decide from the recent observations in `ItemPriceHistory`. Only when no recent observation is within the market staleness limit of a listing do they look at the bucket covering it. The bucket must be fully as-of the listing: its last observation is at or before the listing, had an ask, and is within the staleness limit. Then a band is given only if the listing falls in the same band against both the lowest and the highest ask of the bucket. In practice hourly buckets qualify and daily buckets rarely do. Otherwise the listing counts as "no market value", as before.
- The default raw window is 90 days, the forecast data window, so forecasts change only when the user shortens it.

### Retention settings

- Installation-scoped, per source. Market observations belong to a market scope, not to a workspace, and several workspaces share them, so a per-workspace setting would let one workspace prune another's evidence.
- `SetMarketRetention(UseDefault, Sources[])` appends `MarketRetentionChanged` to one fixed stream (`MarketRetentionId.Installation`), following the pattern of `SetPriceSourcePreference` (a `Provide` that validates, restore-default flag, whole-list replacement). A rule is raw days (7 to 3,650), hourly days (at least raw), daily days (at least hourly) or none to keep daily buckets. Default: 90 / 365 / kept. Saving removes nothing.
- Read models: `MarketRetention` (saved rules, last prune) and the computed `MarketRetentionOptions` (every registered source with the rule that applies).

### Dry run and prune

- `PreviewMarketPrune` is a query: per source, the rows stored at each resolution with oldest and newest instant, the cutoff, and the rows before the cutoff. It writes nothing and does not create the store. Its `RowsToRemove` is the total a prune would delete. Its `Token` is an HMAC-SHA-256, keyed with a random key that exists only in the running process, over one line per source: the retention rule, the three cutoffs, the watermark, and for each set of rows to delete (raw, hourly, daily) the row count, oldest and newest instant and a checksum over the instants and items.
- `PruneMarketAnalytics(Confirmation, PreviewToken)` requires the exact word `PRUNE` (as workspace deletion requires `DELETE`) and the `Token` of the preview. Inside its write transaction (`BEGIN IMMEDIATE`, so nothing else writes meanwhile) the prune measures the same sets again and recomputes the token; if it differs it rolls back and asks for a new preview. What is deleted is therefore what was shown, not merely the same number of rows. A token is void when the stored rows, the retention or the watermark changed, after midnight UTC (the cutoffs move) and after a restart (the key is gone); the user previews again. Otherwise, per source: write or extend the buckets for raw rows before the raw cutoff, delete those raw rows, delete hourly buckets before the hourly cutoff, delete daily buckets before the daily cutoff (if any), and move the watermark to the raw cutoff. It then appends `MarketAnalyticsPruned` with the counts per source, as an audit record.
- **A prune deletes rows of `observations` and `aggregates` in `market.db`, and nothing else.**

### Why a prune cannot touch goals or ledger rows

Enforced in code, not by convention:

1. The prune lives in `MarketAnalyticsStore`, which opens exactly one file. The path is rejected at start-up if it is the read-model database or a Chronicle database.
2. Every counting and delete statement takes its table name through `Own()`, which accepts only `observations` and `aggregates`.
3. Before deleting, the prune lists the tables of the open database and aborts if any table is not one of the store's four.
4. The command has no event-store or read-model write access; goals and ledger entries exist only as Chronicle events and their read models.

## Consequences

- Forecast and backtest history is no longer cut at 1,500 points per item.
- After a prune the single observations of the pruned period are gone from `market.db`. They still exist as events, but nothing rebuilds them automatically; deleting `market.db` while the application is stopped and replaying the reactor would.
- A replay of the reactor does not change `market.db`. To rebuild it, stop the application, delete `market.db` and replay; `processed` is then empty and every event is stored again. If the event store is ever reset so that sequence numbers start over, `market.db` must be deleted with it, or new events are skipped until they pass the remembered numbers.
- A bucket that late observations were merged into has no median. Forecasts skip it as a missing price; price bands still use its range.
- A late observation is read as a raw point next to the bucket of its period until the next prune.
- If the event append fails after the SQLite transaction committed, the prune has happened without its audit event. The command then reports a failure; the next preview shows the real state.
- Hourly buckets add nothing over raw for a source that reports once an hour; they matter for denser sources and local scans.
- Median ask, listings and quantity are stored raw but not aggregated. Depth is not stored.
- The Storage view lists `market.db` with its size. Event counts are unchanged by a prune, which the page states.
- `market.db` is derived and can be rebuilt from events by deleting it; pruned periods then come back as raw observations.

## Not done

- No automatic or scheduled prune.
- No backfill tooling beyond the reactor's own catch-up; whether the reactor replays from the first event on an existing installation is unverified.
- The item chart (`HistoryForItem`) does not show buckets.
- No specs were added and nothing was built or run. Generated Arc proxies (`Retention.ts`, `Pruning.ts`, and the changed `Overview.ts`, `Viewing.ts`, `ConfidenceReason.ts`) come from the next build; the frontend is written against them.
