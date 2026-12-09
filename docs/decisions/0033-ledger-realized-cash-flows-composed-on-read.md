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

## Addendum: reconciliation (A16)

- Manual market trades (`PositionCashFlows`) are a third input: a purchase is an expense including fees, a sale is its net proceeds.
- Duplicates are never merged on their own. The ledger suggests pairs from different sources with the same direction and amount, a compatible character and a 48 hour window; the user links a pair (`CashFlowsLinked`), dismisses it, or unlinks it later. The secondary line stays listed with its provenance and is in no total. If the primary line is voided the secondary counts again.
- A line can be marked an internal transfer between owned characters (`InternalTransferMarked`); it is listed and left out of income and expenses.
- Decisions are one stream per workspace, addressed by `ReconciliationId`, and keys that match no line of the workspace have no effect.
- Not done: importing sales or purchases from in-game mail. Mail has not been observed yet; it is the next step and would add a source to the same candidate matching.

## Addendum: auction mail

Not yet verified by a build, a run or the live client.

- The addon logs auction house invoices from the open mailbox (`auctionMail`). Each record becomes `PersonalAuctionSaleObserved` or `PersonalAuctionPurchaseObserved` on its own event source, derived from workspace, character and record id. A record seen again in a later import lands on the same source and the read model keeps the first, so it is one line.
- They are a fourth input (`LedgerOrigin.AuctionMail`). A sale counts as what the mail delivered: price plus returned deposit minus the auction house cut. The deposit paid when posting is not observed and is not an expense line. A purchase counts as the price paid.
- A pending sale notice is listed with status `Pending`, is in no total and is not a reconciliation candidate. It is dropped once an invoice with the same character, item and amounts has been imported.
- The line is dated when the addon first saw the mail, not when the sale happened. Candidate matching is unchanged, so a manual entry for the same sale is suggested when it is within the window of that date.
- Not done: expired and cancelled auction mail (no invoice to verify it by), deposits lost on expiry, and the Today advice, which still builds the ledger without market trades and auction mail.
