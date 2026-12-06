# 0345 — Degraded mode and market refresh retries

## Decision

Show one app-shell map when browser connectivity is down or the last refresh of an enabled live market feed failed. Local workspace features still depend on the local app being reachable. The banner does not promise a cached app shell, offline editing of a remote instance, or the ability to check whether a third party is reachable from the browser.

Use the existing `SourceHealth` projection for outage scope, the last observation time and pending retries. A discovery failure affects that provider across markets until a subsequent discovery reaches scoped requests. A failed request for one market does not make the provider's other markets unavailable. Stored observations remain readable in Market; Today leaves quotes from the failed feed out of new recommendations. Independent local scans and deterministic local planning remain usable. Advisor's existing disclosure policy still excludes shared market data from chat evidence; the banner warns that earlier replies are not current advice.

An enabled, terms-reviewed AuctionHouse.tk.gg adapter retries transient transport and rate-limit failures while the local app is running. A retry redoes discovery and asks for the failed scopes (all configured scopes after a discovery failure). Delay is 1, 2, 4 or 8 hours based on consecutive failures, measured from the latest provider attempt. Manual retry can skip the extra backoff but shares the one-hour floor and one-in-flight limit. Authorization, missing data, unsupported responses and schema failures require manual follow-up. The retry delay uses local health history; it does not use HTTP `Retry-After` headers. Disabled sources, local imports and fixtures do not generate background traffic.

## Consequences

The retry queue is a derived view of existing refresh facts; there are no new event IDs, job payloads, backups or erasure rules. Restart can reconstruct the schedule without replaying requests on every launch. It does not run while the local process is stopped. The market provider still has to be explicitly configured and permitted. Browser connectivity is independent of the local app's ability to reach a provider; browser offline status does not control server-side retries.
