# ADR 0333: Use bag-slot evidence for binding and group-loot trade windows

Status: Accepted, unverified (B-533).

The addon reads only its character's bag slots. It uses the slot's `isBound` flag when available and, outside combat, matches the supported `C_TooltipInfo.GetBagItem` text against client-provided localized labels and duration formats. It doesn't infer a binding kind from a boolean, an item template, or the item's quality. A recognized group-loot trade line is restriction evidence even if its duration is unreadable. Missing or unsupported evidence stays unknown. No tooltip lines, item links, party names, or eligibility lists are saved. There are no trade, mail or listing actions.

Binding kind and the optional two-field window are additive fields on the existing bag stack, covered by the slot and storage byte limits. The normalized account export and `inventory-section-observed` event keep both fields with that snapshot. Backup and erasure follow the same character inventory path; there is no separate timer event, journal or persisted timer to reconcile. The Agenda derives the approximate end from `readAt + remainingSeconds` on the selected bag snapshot only and stops showing it after expiry or replacement. A timer never makes stock eligible for ordinary sale or transfer.

Inventory shows the reported kind and restricted quantity without removing it from the owner's holdings. Mail routing still requires positive unbound evidence. Direct transfers and Workshop donors subtract known bound quantities; they keep their existing treatment of unknown quantities. Sell advice and its export omit restricted stacks; the vendor-capture evidence view can still report an observed price, not a recommendation.

No builds or tests were run. Verify Forever tooltip API availability, localized duration formats and observation cost, and exercise import/backup/erasure, proxy generation and the Inventory/Agenda flows with client snapshots.
