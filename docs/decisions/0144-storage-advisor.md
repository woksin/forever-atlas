# 0144 — Read-only Storage advisor

## Status

Accepted. Not yet built or run (see [STATUS](../STATUS.md)).

## Context

The player wants to see character storage pressure, low-value stock that is not needed elsewhere, and stacks split across storage. `MASTER_SPEC` makes Atlas advisory: it must not sell, delete, move, or mail items in game. Observations can be partial, undated, or stale.

## Decision

- Inventory → Storage uses one derived live `IReadModels` query, scoped to an existing workspace and its demo mode. It observes the roster, outgoing mail, item catalog, reserves, saved production plans, restock profiles, gear sets and mail rules. There are no new events, persisted read models, write operations, or addon changes. The existing bag/bank stock helper subtracts recorded sends after the bag observation; mailbox contents, equipment and auction listings are not storage stock for this advisor.
- Show freshness and completeness separately for bags and bank. Current imports do not give the query capacity or free slots. The Forever Atlas addon calls `GetContainerNumSlots` to drive the scan and exports only occupied rows; a complete section is not a slot map. DataStore uses main-bank `freeslots` to recognize a scan and does not retain that value, and the other normalized formats do not retain totals. Highest occupied slot, presence of empty item lists, and stack counts are not capacity or free-slot evidence.
- Suggest vendor sales only for observed poor-quality items with a positive observed vendor sell price. Price alone (or the lack of a market quote) is not evidence of vendor-only status. For otherwise unprotected items, missing catalog fields produce unknown rows, not candidates. Character totals value only confirmed observed candidates, using the existing copper formatter; unknown or incomplete evidence is not assumed to be a complete zero. Values outside the supported exact client range stay unknown.
- Protect the entire item ID across the workspace if any amount is reserved, if `PlanNeeds` reports unfinished reagent need, if any character has a restock target, if a gear set references it, or if an explicit mail rule matches it. Plan-based mail rules are covered by the associated unfinished reagent need. Protect explicit matches even when the current mail plan cannot send them. This keeps the screen from having to allocate a reserved stack or choose a route.
- Calculate workspace surplus as observed bag/bank units minus the sum of remaining production need and character restock targets, floored at zero. It is a comparison to those two needs, not a recommendation to dispose of otherwise protected items. Partial stack hints require an observed catalog limit and at least two distinct character/container locations with individual rows below that limit. Recognize addon, BagSync, Syndicator and DataStore stack locations; do not infer stacks from aggregate rows or try to locate a stack after recorded outgoing mail changes its section count. Matching item IDs do not prove mergeability or transfer scope. Link to Market Selling and the existing mail plan instead of repeating their rules.

## Consequences

- Existing demo holdings are labeled sample data. No demo-only catalog or holdings were added.
- Follow up by capturing and retaining observed bag and bank capacity/free slots per container, explicitly distinguishing unknown, partial and complete totals. Vendor-only advice would require an authoritative fact about alternate uses or saleability; an absent quote is not sufficient. Imported aggregate rows still cannot support partial-stack hints without slot-level evidence.

## Addendum — Observed capacity

- Own-addon `bags` and `bank` section version 2 adds a bounded list of container IDs, total slots, free slots and equipped bag item IDs/subclasses where reported. The root schema remains version 1. It reuses occupied-slot counts for stack hints; it does not duplicate them or infer stacks from aggregate rows. Keyring capacity can be observed without adding keyring items to holdings. No game action is performed.
- The import records a separate `storage-container-capacity-observed` event on the character stream with workspace, batch, section and section observation time. Existing inventory events are unchanged. `CharacterStorageCapacity` keeps the latest observation for bags and bank separately, and workspace deletion removes the model. Older or undated item-only imports do not overwrite dated capacity.
- The live advisor shows exact section totals only with full container coverage and a free total only when every free count is known. It shows detected special containers separately because their free slots may accept only some items. Item freshness remains distinct from capacity freshness. Bank capacity stays unknown until observed; stale free counts are not adjusted by later mail or item observations.
- Follow-up: workspace export does not round-trip capacity. Syndicator, BagSync and Alts Forever do not already normalize capacity. DataStore recognizes main-bank `freeslots` only as a scan marker and has different bag IDs and undated snapshots. All four need verified format and provenance mappings before they can contribute capacity. Live Forever APIs are unverified.
