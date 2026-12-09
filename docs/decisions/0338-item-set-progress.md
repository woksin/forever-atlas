# ADR 0338: Track item sets from the character's own tooltip

Status: Accepted, unverified (B-538).

## Evidence

Addon 0.2.22 scans equipment and carried bag slots with a private, invisible `GameTooltip`, outside combat. It reads at most 64 distinct item tooltips per capture, prefers equipment, and checks the tooltip item ID against the slot snapshot. It recognizes a `name (n/m)` header only with the following `m` member lines including the inspected item's display name. Bonus lines are retained verbatim when they match the client's localized active or inactive bonus format. Missing or unfamiliar layouts and unavailable tooltips do not report zero sets. No protected action or bundled catalog is involved.

The optional `itemSetProgress` v1 section is always partial and uses the existing SavedVariables v1 storage budget. A nonempty capture replaces the addon section. The app preserves the latest tooltip per set, retaining confirmed piece IDs from earlier readings with the same member list. A name from the member list is not an item ID and is never matched to an inventory item by name. No set membership is inferred from another alt's tooltip.

## App and ownership

`item-set-progress-observed` is character-scoped and workspace-owned. Import takes exact-source Forever Atlas addon and workspace backup evidence; confirmed character aliases are combined at read time. Workspace backup retains each set's observation time. Deletion and erasure own the separate observation stream. The Progression tab shows the client's last ratio and bonus lines, separately from equipment, bag, bank and mail snapshots matched by confirmed item ID. Every match carries its own age; a missing match is unknown, not proof that a piece is missing.

“Make gear target” uses B-434's existing command once for each identified item with an observed slot or a single slot from its client-reported equip type. Unknown pieces and ambiguous slots are skipped, already tracked items are not added again, and prior successful writes remain if a later command fails. There is no set-level edit event or generated addon output.

## Verification

No build, tests, app run or live client inspection was performed. Verify Forever tooltip layout and localized bonus formats, guarded equipment/bag reads and scanning cost, addon import preview/confirmation, generated Arc proxies, backup and erasure, and the gear target flow.
