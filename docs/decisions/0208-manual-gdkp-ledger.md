# 0208 — Manual GDKP payments and payouts

**Status:** Implemented for the manual-entry part of B-420. Build, generated proxies, specs and runtime behavior are unverified.

## Decision

A player records only their own payment or payout, with a raid name, calendar date, positive copper magnitude, direction and optional workspace character. The row has its own ledger entry stream: `gdkp-cash-recorded` creates it, `gdkp-cash-revised` updates the authored fields, and the existing `ledger-entry-voided` removes it from current views. `workspace-gdkp-cash-indexed` makes workspace deletion find the entry even before the read model catches up. No other player's bids, names or transactions are collected.

The separate GDKP category and origin count once in the total realized ledger and in ledger-based goal pace. They are not farm-session cash, market proceeds, internal transfers, or reconciliation candidates. The raid date is a calendar date with no known time of day. The ledger's shared timestamp column stores it as midnight UTC; date-based ledger views use the written day without converting it across time zones. Raid-week totals use the character's current region and the regional weekly rule from `ResetScheduleFixture.Rules`, the same unverified schedule as raid attendance (ADR 0205). That starts the week on Tuesday for US and Wednesday for EU. Because there is no time of day, the whole reset date counts in the new week. An entry without a character or without a known regional rule goes into one **Week not placed** bucket, never a guessed region or reset date. Totals show received, paid and net for active entries. Observed-gold recap shows the period's recorded GDKP net as context without attributing the observed swing or changing any balance or valuation.

The optional schema-2 `gdkpCash` export section contains only active rows, capped at 5,000 for import. An import restores entries on destination streams and resolves an optional character through the workspace's existing identity mapping. It reports rows whose owner cannot be restored, including a merge into a roster where that character was archived or linked away. Merge offers skip or add-new; it pairs equal movements before comparing differing amounts, by mapped character, raid date, normalized raid and direction. It preserves the multiplicity of separately recorded movements and replaces or voids no destination rows. If the destination already indexes the deterministic entry ID, the import counts it as skipped even if the entry has since been removed (ADRs 0161/0191/0200).

MCP `get_gdkp_ledger` in Catalog 1.12.0 follows ADR 0196: the bearer grant scopes the read, the browser and tool share the same weekly derivation, and results use deadline/audit handling and 20-row pages. The tool marks player text as untrusted, and raid dates are not observed timestamps. There is no MCP write.

## Deferred

- Gargul file import and confirmations are deferred until B-418 pins the upstream layout, completes the licence review and has a consented fixture.
- Recent changes and undo are deferred. GDKP entry streams are not covered by ADR 0202. Supporting GDKP undo would need guarded compensation for the authored changes and a restore event for removals.
