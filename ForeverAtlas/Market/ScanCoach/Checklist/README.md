# Market scan coach

`ScanChecklistInMarket` joins the scoped watchlist, observed bags and bank, and imported own-scan evidence. The browser shows the server-ranked page as a manual checklist; it never starts a scan. Fixture observations are available only in a labelled demo market.

`MarketPage` owns the current visit's cadence. Switching Market tabs preserves it; leaving Market or reloading resets it. `ScanCoachPanel` owns paging, reset when cadence or scope changes. There is no save, command, or backup contract. See [ADR 0316](../../../../docs/decisions/0316-market-scan-coach.md) for evidence rules.
