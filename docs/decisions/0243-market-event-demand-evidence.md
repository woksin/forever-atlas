# ADR 0243 — Market event demand evidence (MR-M6a / B-465)

**Status:** Implemented for integration; verification pending.

## Decision

Use existing calendar and player preparation records to attach advisory item-event windows to M2b market features. Show the relationship, its basis and confidence in the existing opportunity evidence drawer. It affects neither price references nor refill, candidate generation/ranking, executable quantities, forecasts, or advice to buy or sell. A timing signal is not proof of demand, a sale, or a causal price move.

- **Content releases:** require a verified or verified-and-rescheduled non-fixture release and its source announcement, with exact region/ruleset matching. Do not use a revision before its audit/verification/announcement evidence was known. Only a canonical numeric item subject gives a direct link (at most medium confidence); an indirect link must come from a non-fixture content impact catalog (low confidence, with catalog source). The installed synthetic catalog contributes nothing to live opportunities. The window is up to seven days before the effective instant, starting no earlier than the evidence. The drawer shows the announcement's publication time when known.
- **Raids and lockouts:** a current raid checklist assignment links its actual item IDs to its uncancelled raid plan (medium confidence, 48-hour preparation window). Add a separate low-confidence pre-reset window only when an assigned character has a dated, positive lockout matching the raid by name, the observed reset is upcoming, and the raid is planned within 48 hours after it. No regional placeholder schedule, inferred cadence, or reset for an unrelated raid. A known incompatible market build excludes the raid link.
- **World events:** player-saved event prep provides the declared item IDs and lead time (medium confidence for the relationship, not the event). A linked calendar sighting gives a low-confidence link during its reported interval only; it is not a recurrence or an official schedule. Workspace-only windows are limited to workspaces with one unambiguous active roster market; raid evidence is scoped per assigned character. Untagged sightings, templates alone and broad category matches supply no item relationships.
- **Ask co-movement:** only for an independently evidenced release link with a publication time. Compare the median observed lowest ask on each side of publication over up to seven days each way. Use the latest priced book per UTC day, omitting publication day, with at least three days on each side in the same compatible, persistable source/build/coverage series. Report the actual sampled range, counts and percent change as low-confidence descriptive context, never as attribution. Do not extrapolate from sparse history.

Compute on the current read models, with one evaluation instant and at most eight upcoming/current relationships per item. Store instants in UTC and render in the device's local time. Rescheduling, cancellation, prep edits and expiry remove or replace evidence on the next refresh; a relationship change invalidates the old candidate version. Current prep records are not historical as-of material; this slice does not add seasonality, macros, model training or replay.

## Storage and rights

`MarketFeatures` supplies the windows to `market_feature.lineage_json.demandWindows` only on the latest feature, not regime history. M2b's `FeatureStore` uses `MarketAnalyticsStore.Open` and the same `DerivedPersistence` check for every contributing price source. No new DDL, store, history table, event, backup schema, or external access. The existing latest-feature/candidate workspace deletion guards apply to the bounded projection. Candidate demand evidence stays local and blocks AI disclosure; player notes are not copied. The projection is recomputed, not used as a stale fallback.

## Verification

Build, generated proxy parity and runtime verification are pending integration. Check release cancellation/rescheduling, reset scope, sparse co-movement, workspace deletion and source rights when integrating.
