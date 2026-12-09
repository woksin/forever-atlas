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
- Both addon and adapter imports use `storage-container-capacity-observed` on the character stream, with workspace, batch, section, optional observation time and source. The event type ID and existing inventory events are unchanged. Earlier capacity events without a source came from the Forever Atlas addon. Workspace deletion removes the model.
- `CharacterStorageCapacity` keeps one observation per character and storage section (bags and bank), without joining counts across observations. The newer dated observation wins, including a newer own-addon observation; for equal dates the later event wins. Undated evidence can fill a missing observation or refresh undated evidence from the same source in import order, but cannot replace dated evidence or undated evidence from another source. Exact import retries do not append again. Item-only imports do not overwrite capacity.
- The advisor shows the source and age independently of item freshness. It shows section totals only with full container coverage and known totals, and a section free total only when every free count is known. It shows detected special containers separately because their free slots may accept only some items. Later mail or item observations do not adjust capacity counts.
- [DataStore / Altoholic Forever](../integrations/datastore.md) contributes only the verified main-bank `freeslots`, bounded by its slot parser. This is partial and undated, shown separately from the bank-wide free total; neither capture time nor total slots are inferred. Capacity is not available from the verified [Syndicator](../integrations/syndicator.md), [BagSync](../integrations/bagsync.md) or [Alts Forever](../integrations/alts-forever.md) layouts. Live Forever APIs are unverified.
- Workspace export/import does not round-trip capacity. The next SavedVariables import can restore it when the source reports it.
