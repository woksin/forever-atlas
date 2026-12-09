# ADR 0316: A passive market scan checklist

Status: Implemented, unverified (B-519)

## Context

The most useful next manual scan is not always the oldest. Prioritize watched items and held stock where updated evidence could matter most, without confusing a seller's ask with realized value or a file date with a scan time.

## Decision

- Market → Scan coach shows one workspace and one auction house. It unions watchlist entries and observed bags and bank from active characters linked to that house. It counts a linked character once, subtracts observed outgoing sends, and excludes equipment, mail and own listings from stock.
- Only dated own-scan snapshots imported into the selected workspace count toward cadence. Provider or market histories are not blended. File-time bounds, future observations and third-party prices do not make an item current. Auctionator supplies an assumed scan day, not a time; allow a day of uncertainty before declaring it old. A candidate without dated evidence shows an unknown age on the checklist rather than claiming it was never scanned. Demo houses can substitute explicitly labelled synthetic observations.
- Rank supported values first, high to low, then older dated scans before unknown ages when values tie. A gross estimate uses only explicitly unbound, suffix-free units in complete, dated, non-stale stock observations and the typical ask at the last dated scan. Use dated positive price points in that source's trailing seven-day window and the B-454 depth rule (three priced scans on three distinct UTC days). If the last scan has no price or stock or price evidence is insufficient, the estimate is unknown. Compute whole copper on the server; omit values too large for safe integer transport. An estimate is historical price evidence applied to supported stock, not a current quote, sale forecast or net revenue.
- Cadence is a view filter, defaulting to one day, held only for the current visit to Market. It is not a workspace setting: no event, journal entry or backup change. The read-only query updates from retained observations and time passing while the tab is open. The checklist never triggers scans, file watches, source refreshes or game actions.

## Verification

Build, proxy generation, and browser behavior have not been verified. Auctionator day mapping remains an unverified provider assumption.
