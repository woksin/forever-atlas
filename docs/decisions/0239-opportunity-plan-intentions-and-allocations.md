# ADR 0239 — Opportunity plan intentions and allocations (MR-M4a / B-463)

**Status:** Accepted; runtime verification pending.

## Decision

A live, non-demo workspace can adopt a current screener candidate once. The server resolves the candidate and requires its expected evidence version and retention rights. The plan freezes the market, strategy, item and evaluation metadata and references the evidence; it stores no prices, listing payloads or inferred outcomes. Adoption, abandonment, completion and evidence expiry are the only plan events. Completion does not establish an economic fact or write to the ledger.

This changes the original M4a reservation design. `SetItemReserve` and `SetCharacterGoldReserve` represent a shared per-item reserve and a protected character floor, not independently releasable plan allocations. Neither is called or changed. Adoption records item claims (quantity, item and optional character) and an intended budget in copper. Active plans contribute to free-stock claims and committed gold; spendability assigns a budget to the plan's market. These are deductions from planning capacity, not holdings, transactions, purchase approval or an exclusive lock on in-game stock. Abandonment, completion and evidence expiry release the claims by removing their contribution. Capacity reads also stop counting claims once the evidence deadline has passed, without depending on a scheduled command or UI visit.

Chronicle uniqueness applies to adoption on the deterministic `(workspace, candidate key)` stream. Repeating the same adoption or a completed transition is a no-op; a different adoption or conflicting close is refused. Expiry can only be recorded against a saved plan with past-due evidence. Workspace ownership is checked for every transition; the installation's loopback boundary applies to the endpoints.

Adoption with a positive allocation requires known free stock and/or spendable gold after existing claims and active plans. The resource views are eventual snapshots: two different candidate streams, a concurrent reserve edit, or a holdings update can race that validation before the append and briefly accept intentions beyond capacity. Candidate uniqueness and guarded lifecycle transitions do not serialize different candidates against shared resources. Do not treat a successful adoption as a capacity guarantee; later reads reflect the commitments and their resulting shortfall. An atomic resource allocator is not part of M4a.

## Workspace portability

Export the intention and state, omitting a reference if any contributing source lacks redistribution rights. Restore missing candidates through Chronicle, remap character claims, and never trust imported evidence or reactivate allocations from a backup. A saved imported plan is restored stale, with preview warning when its claims would otherwise appear active. Merge keeps the target's history for candidates already adopted there. Workspace deletion removes the projection and its planning claims. Ledger links, realized P&L, and watches/alerts are separate work.
