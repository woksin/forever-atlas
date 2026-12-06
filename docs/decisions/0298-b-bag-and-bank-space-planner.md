# ADR 0298: Derive a per-character bag and bank space plan

- **Status:** Implemented, unverified
- **Scope:** B-496, Inventory → Storage and character overview

## Decision

Reuse dated B-448 capacity observations, B-409 bag-stack vendor prices, Market Selling decisions and protections, and the transfer checklist's stock floors and scope checks. The planner is an in-app, workspace-scoped query for one character. It reads Chronicle read models at refresh time; the character header's smaller pressure query observes capacity live. No command, event, persistence, contract version, addon, or external export is added. Demo workspaces reuse their existing labeled observations; fixture auction quotes do not become sale recommendations.

Capacity and stock have separate observation times. Show free and total counts by family and for the bank. Mark known pieces of incomplete coverage as observed subtotals; absent or unclassifiable evidence cannot imply zero free slots or unrestricted space. Only fresh, known general-purpose bag totals support the pressure badge. Do not include the keyring in ordinary bag capacity.

Rank consolidation first, then mail for a confirmed need, then vendor or auction sale, then bank or a player-designated banker. Within a category prefer more slots freed, then the higher observed or estimated value. Consolidation requires recognizable stacks with known maximum size, no suffix and matching known binding. Other suggestions count only whole, identifiable stacks; a partial transfer does not clear a slot. Later observed sends make affected old stack rows unreliable. Protect kept and claimed stock from sale; need-based mail must respect the donor's own targets, shared floors and pending mail, with known same-scope characters, unbound stacks and recipient bag room. Bank moves use observed unrestricted free positions. A bank alt also needs room in their bags to collect a shipment. Prefer a single use for each item so the same stacks are not recommended for different actions. Each row is a standalone estimate, not an instruction to execute or a claim that several actions fit together.

## Limitations and verification

No mailbox capacity, automatic moves or in-game verification. The client may reject an apparently compatible item or stack. Aggregate-only observations do not support slot-saving actions. Capacity and vendor observations can be stale, and auction proceeds are estimates, not realized sales. No build, proxy generation, test or app run was performed on this track.
