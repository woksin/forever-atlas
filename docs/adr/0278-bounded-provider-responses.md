# 0278. Bound and validate outbound provider responses

Status: Accepted; implemented in source. Build, specs, live-provider samples, and deployment checks are pending.

## Context

[B-481](../product/BACKLOG.md) follows [B-009 / ADR 0010](../decisions/0010-market-provider-strategy.md) and the [B-026 threat review](../security/threat-review.md). Terms review and a permitted sample are still required before enabling AuctionHouse.tk.gg. Validation limits exposure to bad data; it cannot establish that a plausible quote is true.

## Decision

Use one bounded body reader for application-owned outbound HTTP parsers. Request headers first, reject unexpected media types and non-UTF-8 charsets, check declared size, and stop reading at the byte limit (plus one byte to detect overflow), including when no length is declared. Give the body reader the same cancellation deadline as the request. JSON rejects duplicate object properties and limits nesting before normalization. Never store or report the raw rejected provider body.

| Client | Response policy |
| --- | --- |
| AuctionHouse.tk.gg market discovery (`/api/markets`) | 20 seconds, 8 MiB, JSON depth 16, no redirects. Accept the declared list shape and at most 256 markets with bounded metadata, unique keys, and unambiguous configured scopes. Only configured market keys can be fetched. Reject a malformed list as a provider error. |
| AuctionHouse.tk.gg screener (`/api/m/{key}`) | Same transport limits. Require a timestamp, unique declared columns (maximum 64), item and ask columns, and a row list of at most 25,000 rows. Reject malformed row types and duplicate accepted item IDs. Preserve nullable values without inventing zeros. Validate decimal asks before rounding to whole copper (ties to even). Reject observations more than 10 minutes ahead of retrieval or older than 48 hours; clamp accepted future times to retrieval time. Drop entire rows with impossible items, asks outside 1–100 billion copper, median below minimum, counts outside 0–10 million, or prices or positive quantity on an explicitly empty market row. Count dropped rows in source health; if none are plausible, surface a provider error and emit no market facts. |
| Connector to local Forever Atlas | Keep requests on the configured local origin, with no redirects. Read JSON under 32 MiB/depth 32 for commands and 1 MiB/depth 16 for listings, with a 30-second command/listing deadline (3 seconds for optional notices). Validate command outcomes and fields used to authorize workspace selection, import continuation or reporting; the app still validates the full account export before import. Status-only routes do not read a body. The connector does not persist response bodies as provider facts. |
| Private Chronicle readiness listener | Keep the existing 3-second health check deadline. Accept a UTF-8 `text/plain` `Healthy` status within 256 bytes, or report unhealthy. No JSON or data persistence. |

The inventory found no other implemented third-party market, community, or price HTTP adapter. Blizzard, AuctionHouse.fyi and AH Ledger are registry entries only. The offline fixture and SavedVariables price sources (including Auctionator) do not use HTTP. Same-origin browser calls, Chronicle framework transport, status-only deployment probes, and CurseForge release automation (B-478) are not runtime provider parsers. Advisor/AI provider transport is outside B-481.

## Consequences

Accepted facts carry the source ID, market key, retrieval time (after the complete body has been read), and the registered provider schema version. `unverified-0` identifies the adapter's assumed mapping, not a verified upstream release. Chronicle event schemas are unchanged. Raw `market.db` observations also keep the source ID, retrieval time and schema version; an existing store adds the two missing columns on first write. Old raw rows remain readable with unknown provenance fields. Retention buckets are derived statistics, not individual retrievals; original provenance stays on the Chronicle observations.

Synthetic specs cover declared and streamed oversize bodies, wrong media type, deep JSON, invalid discovery and screener schemas, stale or future observations, row quarantine, and preservation of provenance in events and an existing SQLite store. Revisit the limits and compatibility with a permitted recorded sample before enabling the source.
