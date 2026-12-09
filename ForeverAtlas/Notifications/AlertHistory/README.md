# Alert history

`AlertHistoryPage` keys the history by selected workspace. The kind filter belongs to the existing `kind` search parameter; character and acknowledgement status are local to that workspace view. The generated `AlertsInWorkspace` live query owns filtering and ordering, and the character directory only supplies the filter choices and labels. The acknowledgement button submits through its generated command and leaves row updates to the live query.

## Components 4.82.0 compatibility

The history is a named newest-first list at every width: each item has a heading, prose, date and scope metadata, and either an acknowledgement time or a button. `DataTableCore` and `DataTableForObservableQuery` offer tables or breakpoint-driven cards still composed from columns. Neither offers this list presentation at all widths. Keep the semantic list with a Components `Surface` per entry to preserve heading navigation and row action focus order without adding columns or changing the order.

The view uses Components `Dropdown`, `Message` and `ProgressSpinner`, keeping the existing query-state precedence and translations. Warning messages use an alert wrapper and `live={false}` because the pinned `Message` gives a warning polite status semantics by default; this preserves the existing alert announcement without two live regions. The action uses a Components `Button` with a separate success announcement and retryable inline failure, not a command form: it has no editable fields.

## Deferred verification

The co-located `Listing` and `Acknowledging` modules are generated and absent in this checkout. The Arc 25.20.1 templates and the owning C# declarations supply the expected observable `FiredAlert[]` and command value setter shapes; no stand-ins were added. After normal proxy generation, type-check the client and run the alert history specs and focused browser acceptance. Check the deep link and filter combinations, workspace isolation and switches, loading/empty/refused/failed states, and live order and status changes after acknowledgement. Check keyboard and focus behavior of the dropdowns and button, refused or failed acknowledgement and retry, and the existing translations and time format on narrow and wide layouts. No generation, compilation, specs, or browser checks were run in this frontend-only pass.
