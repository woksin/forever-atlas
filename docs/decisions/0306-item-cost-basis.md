# ADR 0306: Recorded acquisition cost per item

Status: Implemented, unverified (B-505).

## Decision

Inventory detail and item cards show the workspace's quantity-weighted cost per item, broken down by acquisition source. This is an estimate across the recorded acquisition history, not FIFO, a match to the stacks still held, or a change to the cash ledger. It does not subtract sales or count quantities from holding observations. Stock claims still answer separately how much can be sold.

- Purchases use counted auction purchase mail, Journalator purchases and journaled buys (with recorded fees). Reuse Ledger reconciliation and duplicate exclusions. A record with an item ID but no reliable quantity or spend is unpriced. Free-text cash entries without structured item evidence cannot identify acquisitions.
- Ended manual and addon farm sessions contribute the reported loot quantities. A single loot item can use the counted session expenses. Mixed loot splits those expenses by recorded loot valuation only when every item has a positive, non-fixture weight. Neither lack of recorded expense nor provisional loot value supplies an acquisition cost. LootAppraiser session summaries do not provide itemized loot.
- Completed craft steps in the current saved revision use the observed recipe output and per-step reagent quantities. Price each reagent using counted workspace purchase history as of the saved snapshot, not a market opportunity quote. Missing inputs, prices or output evidence cannot provide a craft price. Restored snapshots and synthetic recipes do not contribute. Recomputing a plan resets its available completion evidence; crafts outside saved Workshop plans and reagent purchases after the snapshot are not covered.
- A recorded unpriced acquisition keeps the full item average unknown. Other source summaries remain visible when independently priced. Quantity weighting and estimated allocations round up to whole copper; amounts outside the exact JSON integer range are not displayed.
- Use the exact selected market's latest eligible ask snapshot, with workspace provider ordering and age limits where configured. Label its provider, fact type, time and demo/freshness status. The before-fees margin compares acquisition cost to the snapshot minimum and median asks, not to a sale or liquidation value. With no median only the minimum scenario is shown. Outside the market freshness window or on fixture data no margin is calculated. Demo workspaces do not contribute acquisition history.

No events, stored read model, workspace backup format, or change-journal entries are added. The live workspace query reads existing models and returns no acquisition evidence for missing/deleted workspaces.

## Verification still due

Regenerate Arc proxies, build, and check both languages and all three detail/card entry points. Verify counted/reconciled purchases, unknown/partial evidence, weighted farm and craft costs, absence of fixtures in real workspaces, expiry and market changes, negative margins, and workspace isolation and erasure. Performance on large histories is unmeasured.
