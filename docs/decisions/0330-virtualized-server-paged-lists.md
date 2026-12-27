# ADR 0330: Virtualized and server-paged lists

Status: Accepted; implemented, unverified (B-517)

## Context

[B-390](0197-large-workspace-performance-budget.md) sets a 200-row DOM budget and response-time and size targets on the full synthetic stress workspace. API and browser measurements are manual. [B-515](0322-table-preferences.md) provides workspace-local column, sort and row-limit preferences, including saved-view snapshots. Inventory already paged on the server; Ledger could only sort the latest 500 returned lines, and the Market screener filtered and sorted the whole collection in the browser.

## Decision

- Treat the saved row limit as the server page size, not the number of mounted rows. Filter and order on the server before taking a page. Reuse `Design/RowWindow` for measured row heights, overscan and the focused row or active search option. Spacers keep the scroll extent, and height changes keep the first visible stable row anchored. An explicit page or filter change starts a new viewport; the pager stays mounted and retains focus while that page is requested. Search keeps focus in the combobox for arrow-key navigation.
- Inventory retains the existing `offset`, `limit`, `orderBy` and `descending` arguments and 200-row cap. Holdings use stable character/location/item/auction tie-breakers and expose the observed auction ID for row identity where available. Inventory totals keep their existing bounded pages.
- `StatementForWorkspace` accepts optional `offset`, `limit` (1–500), `orderBy`, `descending`, `characterId`, `categoryOrder` and `locale`. The character filter affects only the lines and their count. The line key breaks ties. Account, category and character totals and Journalator evidence are built independently of the page. Calls without a limit retain the legacy latest-500 statement.
- `ScreenerPricesInWorkspace` accepts optional `offset`, `limit` (1–200), `sortBy`, `descending`, `category`, `term`, `onlyListed`, `staleHours`, `useCatalogNames` and `locale`. Item ID breaks ties; missing values remain last in either direction. The first row reports whether there is another page, preserving the existing collection response and unpaged behavior when limit is omitted. Demo fixture filtering still happens before paging.
- `SearchWorkspace` accepts optional `offset`, `limit` (1–200), `orderBy` and `descending`. The palette requests 50 server hits per page in its existing category and relevance order. Name sort is available within each category; entity key breaks ties. Results include the offset and full match count. Calls without a limit retain the category caps. Local actions, roster suggestions and shortcuts are not part of server paging.

## Consequences and verification

The render window has an implementation cap of 80 ordinary rows plus one retained row and at most three spacer rows, not an observed stress-workspace result. Queries still order existing read-model results in memory on the server; this bounds the transfer and DOM, not the work of recomputing a statement or searching all candidates. Live inserts and removals can shift the contents of later offset pages. No new events, replay rules, routes or addon changes.

At integration, follow the [performance budget procedure](../architecture/performance-budget.md) on the full synthetic workspace. For each paged screen, record the maximum mounted `tbody tr` (or palette `[role="option"]`) count at first render, while scrolling and after paging forward/back. Check the saved sort, row limit and columns, stable page boundaries, preserved scroll on same-page updates, focus on the pager during loading and keyboard navigation at desktop and narrow widths. Time the paged query shapes and their response sizes separately from legacy CI shapes. Leave measured values pending until the reference run.

## Amendment, 27 December 2026

The order argument of the Inventory, Ledger and Search queries was named `sortBy`. Arc reserves `page`, `pageSize`, `sortBy` and `sortDirection` in the query string for its own paging and never binds them to a query's own arguments, so the chosen order did not reach these queries over HTTP. The argument is now `orderBy`, and `when_naming_query_arguments` fails if a query takes a reserved name again.
