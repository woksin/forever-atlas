# ADR 0289: Scheduled price-history retention and item charts

Status: Accepted (B-010). Implementation reviewed by inspection only.

## Context

[ADR 0201](0201-analytical-market-store-retention-and-prune.md) established per-source UTC retention for analytical price history, but required a confirmed manual prune and did not expose buckets on the item chart. It did not change the event log or workspace erasure.

## Decision

- Run retention after host startup and every 24 hours, outside request handling. Read the installation's saved rules from Chronicle on each pass; a missing rule uses 90 days raw, 365 days hourly, and daily kept. A settings read failure aborts the pass rather than applying defaults over unknown settings. Cutoffs are UTC day boundaries, fixed for the pass.
- Reuse `market.db`'s guarded compaction. A write transaction handles at most 2,000 expired raw rows and removes at most 2,000 expired buckets at each resolution, for one source. The same raw rows are selected for compaction and deletion in the transaction, using a source/day index added on the first write to an existing store. Do not create buckets beyond their own cutoffs. Keep each item/source/fixture UTC day together when it fits in the batch. If one series/day exceeds the whole batch (or late priced observations are added to an existing priced bucket), the merged range and counts are exact, but the median becomes unknown rather than guessed. The loop yields between batches, stops after 256 batches per source per pass and picks up remaining eligible rows on the next pass. A failed or interrupted transaction can be retried; a committed batch cannot aggregate the same stored raw row again.
- Require `SourceRights.CanPersist(source, DerivedPersistence)` to write a bucket, including on the confirmed manual path. If the grant is absent, the scheduled pass removes expired raw rows without compaction and removes previously stored buckets. It does not change ingestion or permission to show existing recent observations. No new Chronicle event: this is derived maintenance, not a user action. The existing manual audit event and its last-prune fields still describe confirmed manual prunes only; scheduled failures are logged.
- The chart retains the 24h, 7d and All views. Keep raw asks and snapshot medians as observations; represent older hourly/UTC-day buckets as separate minimum–maximum ask markers, not observations or sales. Show the bucket's time interval, size (1 or 24 hours), price range and age since its last observation in the marker tooltip and chart data table. Use the daily bucket instead of partial hourly coverage during batched deletion. Read data and prune cutoffs in one SQLite snapshot; only fall back to read-model points that haven't crossed the recorded cutoff. Keep fixture and real data separate and keep the existing depth and coverage panels.
- Analytics price history is keyed by shared market, not by workspace. This change adds no workspace data or new tables. It does not change the workspace deletion/erasure reactor or the workspace-scoped opportunity tables it purges. Pruning is not erasure of Chronicle or its backups.

## Verification still needed

Verify the first scheduled pass on an existing store, including legacy projector catch-up, interrupted writes and retries, and exercise the chart across raw/hourly/daily boundaries. Arc generates the chart query proxy on the next build; no generated file was edited.
