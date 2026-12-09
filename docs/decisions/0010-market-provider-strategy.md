# ADR 0010: Market providers behind a registry, offline fixture first

**Status:** Accepted for M2. Third-party ingestion is not enabled.

## Context

Spec §9 asks for market data from permitted sources, with provenance and a per-source policy, and for the application to stay useful when a source is missing. §9.2 names a candidate API (AuctionHouse.tk.gg) and describes it from documentation. Nobody on this project has read that provider's terms or captured a permitted response sample. This track was also built without network access and without running the application.

## Decision

- A market source is an `IMarketProvider` with a `SourceDescriptor`: evidence type, schema version, capabilities and a policy (enabled, terms status and review date, authorization, rate limit, update interval, retention, attribution, remediation). Capabilities are separate interfaces (`IMarketDiscovery`, `IMarketSnapshots`), so a source implements only what it can do. `MarketProviderRegistry` lists every source, including those with no adapter.
- `RefreshMarketData` is the only way provider-fetched data enters (a local scan import is the one exception, below). It refuses an unknown, disabled or incapable source without calling it. A provider failure is classified (`unavailable`, `rate-limited`, `unauthorized`, `schema-changed`, `no-data`, `not-supported`) and recorded as a `MarketRefreshFailed` fact for the source health view.
- Provider output is untrusted. `MarketBatchValidation` drops rows with implausible ids, prices, quantities or timestamps and counts them. A dropped or missing value is never replaced with a default.
- **Offline fixture** (`fixture`): a built-in synthetic provider with 57 items across materials, consumables, gear and recipes, two houses in a ruleset named `Demo`, and eight days of two-hourly snapshots with an ask book on the latest one. It includes coverage gaps and snapshots with nothing listed on purpose. It is deterministic per item, market and time slot. Every event and read model carries `IsFixture`, and every screen labels it.
- **AuctionHouse.tk.gg** (`auctionhouse-tk`): an adapter skeleton exists behind `Market:Providers:AuctionHouseTk`. It is off unless `Enabled` is true **and** `TermsReviewedOn` holds the date a person reviewed the terms. No market is fetched unless its provider key is listed in `Markets`.
- Blizzard's developer API is listed in the registry as a planned source with no adapter.
- **Amended for B-311.** The Auctionator scan (`auctionator-scan`) is a registered, enabled local source with no discovery or fetch capability. Its data enters through `ImportAuctionatorScan`, a second entry point beside `RefreshMarketData`, because a refresh has no file and no user mapping to work from. It reuses the same validation, translation and events. The file layout is unverified; see [Auctionator scan import](../integrations/auctionator-scan.md).

## What is not verified

- The AuctionHouse.tk.gg adapter was written from the specification's description only. The paths (`/api/markets`, `/api/m/{key}`), the `f`/`rows`/`ts` envelope, the market fields (`key`, `grp`, `region`, `house`) and the column names in `AuctionHouseTkColumns` are **assumptions**. It has never been run against the service. Its schema version is `unverified-0` for that reason.
- The provider's terms, rate limits, authorization and redistribution rights are unknown. The registry shows them as unreviewed.
- The adapter has no retry, backoff, conditional request, rate limiter or scheduler. A refresh is a manual command.
- Fixture item names and ids are illustrative and were not checked against a game catalog. Fixture prices are invented.

## Consequences

Everything in the Market module works with no network. Enabling the real adapter needs a terms review, a recorded permitted sample to pin the schema, contract tests against that sample, and rate limiting, before the configuration flag is set. Raw third-party payloads are not stored, so there is nothing to purge yet; retention must be decided in that review.
