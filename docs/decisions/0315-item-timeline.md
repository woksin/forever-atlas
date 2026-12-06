# ADR 0315: Separate observed item counts from possible explanations

- **Status:** Implemented, unverified
- **Scope:** B-507, item entity card and Inventory item detail

## Decision

Derive a workspace-scoped character history from existing character, inventory section and own-auction observations. Use the dated bag, bank, mailbox and active-auction counts by base item ID, before current-stock deductions. Do not add them together: locations may have been observed at different times. Store up to 16 timestamps per original character, location and provider, and up to four origin/provider combinations per location per stream. Don't infer counts from undated or unidentified sources. Cache repeats at the same time do not create new samples; the more complete sample takes precedence and conflicting samples of equal completeness are unknown.

Like B-371, use the section's observation time, not the import time, and keep missing or partial coverage distinct from a complete empty observation. Only adjacent complete counts from the same observation identity, provider and location yield a delta. Reuse the B-506 base-item count aggregation and priced listing sighting log. Use B-332's linked-character roster to label aliases together, keeping their original observation identities separate even after imports are routed to the kept stream. The reducer follows `WorkspaceItemRemoved`; no new events or backup format are needed for this view.

For a nonzero delta, read same-item, same-origin evidence dated after the prior observation and no later than the new one. Use Ledger records (Journalator activity, recorded farm sales and auction invoices), outgoing and completed own-mail records, and retained auction listing sightings and return mail. Use exact item IDs rather than matching display names. A single signed movement for that location of the right direction and quantity is a **possible match**, not an explanation established as fact; competing signed records, different quantities or contextual evidence alone leave the change **unexplained**. Listing first seen is not the posting time, an invoice is not the pickup time, and a listing disappearing is not proof of a sale. Do not sum potentially overlapping evidence into a purported explanation.

## Limitations and verification

This is a retained observations view, not a movement log or reconciliation engine. Dated unknown and partial sections interrupt comparison. Equipment without a per-section provider and unobserved locations are outside this view. Only series that show the item at least once in their retained window appear. Demo renders sample inventory counts without real evidence. No addon changes, page route, manual HTTP endpoint or events. Arc exposes one live query, `ItemTimelineForItem`. Build, generated proxies, tests, replay and UI behavior have not been verified.
