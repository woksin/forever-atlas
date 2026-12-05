# Observed auction outcomes

`Outcomes.cs` owns the rolling-window counts and minimum for expiry estimates; it reads the existing workspace roster and Journalator log, without writing anything. See [ADR 0142](../../../../docs/decisions/0142-sell-through.md) for the source and pricing limits.

Selling reuses one query result for its outcome table and advisor evidence. Selling owns the character filter and passes its item search to the table. Market item detail requests just the route's item ID. Both use the Selling text catalog and show no estimates in demo workspaces.
