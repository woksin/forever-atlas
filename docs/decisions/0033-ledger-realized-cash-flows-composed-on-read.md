# ADR 0033: The ledger composes realized cash flows on read

**Status:** Accepted for M4. Not yet verified by a build or a run.

## Context

Spec §12.1 separates realized ledger events from estimates. Farm sessions already record realized cash (raw gold, sales, costs). Copying those into separate ledger events would create two sources of truth that could disagree.

## Decision

- Manual entries are their own event sources (`LedgerEntryRecorded`, `LedgerEntryVoided`). The amount is a positive magnitude with a direction and a category.
- The ledger statement is built on read from manual entries and the cash lines of farm sessions (`LedgerMath.Build`). Farm cash is not duplicated into ledger events.
- Totals per character and for the account contain realized cash only. The estimate of unsold farm loot is a separate nullable field, shown beside the totals and never added to a net. Unpriced loot is counted, not valued.
- A voided entry stays in history and leaves every total.
- The statement lists the newest 500 lines; totals cover all lines.

## Consequences

The Ledger module depends on the Farming read model. Other tracks (auction sales, crafting costs) can add their realized flows as further inputs to the same composition. The ledger is not a reconciliation against observed character gold: unexplained balance changes are not detected yet.
