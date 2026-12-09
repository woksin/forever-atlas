# Observed auction outcomes

`Outcomes.cs` owns the rolling-window counts and minimum for expiry estimates; the live query reads the workspace roster, Journalator log, Atlas sale invoices and the separate return read model. It uses only one source per character in the window and reports the contributing sources per item. See [ADR 0142](../../../../docs/decisions/0142-sell-through.md) for the source and pricing limits.

Selling reuses one query result for its outcome table and advisor evidence. Selling owns the character filter and passes its item search to the table. Market item detail requests just the route's item ID. Both use the Selling text catalog and show no estimates in demo workspaces.

`../PriceBands` reuses this slice's outcome selection (`Select`) and adds the listing match for price bands; see [ADR 0146](../../../../docs/decisions/0146-price-band-sell-through.md).
