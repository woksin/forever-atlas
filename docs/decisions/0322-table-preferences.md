# 0322 — Keep table preferences on this device

## Status

Accepted for B-515. Implementation is unverified.

## Context

Players want a different table layout in each workspace and on different devices. B-336 already saves views in the browser (ADR 0159); B-384 display settings are workspace settings. Table layout is neither shared display policy nor gameplay evidence.

## Decision

Store visible columns, default sort and initial row limit in versioned browser storage scoped by workspace and table ID. Validate each value against the table's IDs and supported limits; missing or invalid settings fall back to defaults. Keep identity, evidence and action columns available where hiding them would obscure the meaning of a row or remove its actions. Reset removes that table's preference record and restores its original layout, sort and row limit.

- Inventory holdings and totals have separate layouts. Holdings tabs share a layout. The existing Inventory query accepts optional sort parameters so filtering and sorting happen before server paging.
- Ledger preferences apply to the realized-flow table. Sorting and showing more operate on the existing latest 500 returned lines; neither the statement cutoff nor the accounting totals change.
- The Market screener retains interactive column sorting and persists it as the default. Market and Ledger apply the limit to rows initially drawn and keep **Show more** available.

Saved views optionally carry a validated copy of the current table preferences. Existing views without a snapshot use device defaults. Opening a saved snapshot overlays the defaults without rewriting them; editing or resetting detaches the overlay and changes only the device defaults, not the saved snapshot. Saved links identify the view in the same workspace and browser, not its serialized layout. Ledger saves its character filter and Market saves its market scope and opens the screener; transient filters that aren't supported URL state are not captured.

## Consequences

Layouts and snapshots do not sync, are not in workspace backups, and are cleared with browser data. No new server events, HTTP routes or addon changes. Evidence, report calculations and demo labelling are unchanged.
