# ADR 0126: Route items to alts with workspace rules and a mail plan computed on read

**Status:** Accepted; not built, proxies not generated, replay and client behaviour not verified. Amended by [ADR 0128](0128-observed-item-binding.md): the addon can now record binding per bag and bank stack, so the statements below that nothing records binding, that every line is "binding unknown" and that the addon is unchanged describe the state before that change. A matched item is now one line per observed binding of its stacks. Amended again by the [rule editing, plan cap and keep amounts](#amendment-rule-editing-plan-cap-and-keep-amounts) note below, which replaces the statements that a rule is not edited, that a plan-reagent rule is not capped, that reserves are not applied, that there is no cap on rules and that demo names fall back to `Item #id`.

## Context

Players with several characters keep mailing materials to a crafter, a bank character or an auction character. Atlas already observes bags and bank per character, knows the reagents of saved production plans, and keeps gear-set items out of the Sell advisor ([ADR 0122](0122-gear-sets-from-itemrack-and-outfitter.md)). The single-item transfer planner in Inventory answers "who can send me this item", not "what should each character send away".

No inventory source records binding. An observed item is an item id, a location and a quantity, and the observed item catalog has no bind type. Postage, mail delay and attachment limits are not observed either.

## Decision

A **mail routing rule** is a user-defined stream (`Inventory/MailRouting`) with a match, a destination character, an amount each source keeps and a priority. The match is one item id, a list of item ids the player entered, or the reagents of a saved production plan. Atlas ships no item categories and no item ids. A rule is added and removed; it is not edited.

The plan-reagent match is read from the plan's current snapshot, so a recomputed plan changes what the rule matches. An archived or deleted plan, or a destination that is no longer in the workspace, makes the rule route nothing and the screen says why.

The **mail plan** is not stored. It is computed on read from the rules, the character details, the saved plans and the imported gear sets:

- An item has one destination in the workspace: that of the highest-priority rule matching it, the oldest rule on a tie. A lower rule never moves the item away from that destination again.
- Sources are observed bags and bank of every other character. Mail, auction listings and equipped items are never sources. The quantity is what both containers show, less the amount the rule keeps; bags are used first, and the bank part is marked as needing a withdrawal.
- Every line carries a status, and only `Ready` is a routing. An item in any imported gear set is never routed, by the same rule the Sell advisor uses (`SellStock.GearSetItems` and `GearSetOf` are shared). A line whose binding is unknown is never routed and reads "binding unknown – check in game". A soulbound line is never routed. A line between characters whose faction, account alias, region or ruleset differ or are unknown is not routed.
- Because nothing records binding today, **every matched line that is not kept for a gear set is "binding unknown"**. The plan is a checklist of candidates, and no line is marked ready. The `Ready` and `Soulbound` states exist so that a source which records binding changes one lookup, not the screen or the model.
- Each source shows the age of its bag and bank observations separately. A container that was never observed is unknown, not empty, and such a character stays in the list even with no matched line. An observation without a date keeps an unknown age. A partial container is marked as a lower bound.
- Postage is not shown.

The workspace export gains an optional `mailRoutingRules` list with the rules as entered; importing does not read it. Workspace deletion removes rule streams through the projected-ID list.

Today shows an optional hint when a saved, unarchived production plan has transfer steps that are not ticked off and whose material is still observed on the other character. The steps and quantities are those of the plan's snapshot, and the hint states the snapshot age. A step is dropped when the holder's bags and bank are both observed and no longer show the item. The hint does not depend on routing rules.

The original decision did not change the addon. After [ADR 0128](0128-observed-item-binding.md) added optional binding evidence, a [scoped mail cache](../integrations/addon-mail-v1.md) lets the player download one source character's plan and install it with the guarded Connector. The off-by-default mailbox panel displays ready, bound and binding-unknown rows, can highlight a live bag slot and offers a copyable recipient for ready rows. It does not fill the mailbox, attach items, set COD, or send. Outgoing observation is a separate follow-up in [ADR 0132](0132-addon-outgoing-mail.md).

## Consequences

Until a source records binding, the plan cannot tell a tradeable material from a soulbound one, so the player checks each line in game. The alternative, a player-entered "I checked, this item can be mailed" mark per item, was left out: it is a new kind of user-entered fact and needs its own decision.

A rule moves the whole observed quantity above the kept amount. A plan-reagent rule does not cap the quantity at what the plan needs, and it does not subtract what the destination already holds. Workspace item reserves are not applied, because mailing keeps the item in the workspace. A rule with a missing destination is skipped, so a lower-priority rule for the same item takes effect; the problem is shown on the rule.

Stale observations still produce lines, marked stale. The plan reads four live observations per workspace and evaluates every rule on each change; there is no cap on rules per workspace. The exported rules are not imported back yet. Item names in a demo workspace fall back to `Item #id`, because the plan carries ids only. Sharing the gear-set lookup makes `Inventory` depend on `Market.Selling.Advisor`.

## Amendment: rule editing, plan cap and keep amounts

Not built, proxies not generated, replay and client behaviour not verified.

- **Editing.** `UpdateMailRoutingRule` appends `mail-routing-rule-updated`, which carries the whole rule as entered and has the same validation as adding one. The rule keeps its id, its workspace and the time it was added, so its place among rules of equal priority does not change. Saving an unchanged rule still appends an event.
- **Plan cap.** For an unarchived plan, `PlanNeeds` in Workshop returns the full snapshot reagent totals while any step is unticked and nothing once all are ticked. The Sell advisor uses the same unfinished check but reads the snapshot's reagent IDs directly. Exact [open-step reagent need](#open-step-reagent-need-blocked) cannot in general be derived from the saved data. From the totals the mail plan subtracts what the destination's observed bags and bank hold; an unobserved destination container counts as holding nothing. The rest is handed out to source characters in the listed order (name, then id). Only a line that is ready to mail uses up the need; a binding-unknown or scope-unconfirmed line shows at most the need that is left but does not reduce it for later characters, and a bound line is shown in full. Each line of a plan rule reads "needed by plan <name>: N", where N is the need after the destination's holdings, before any source. A rule whose plan is fully ticked off routes nothing and says so.
- **Keep amounts.** A source keeps the largest of the rule's keep amount, the workspace item reserve (`ItemReserve`) and its own restock target for the item (`Inventory/Restock`). The line names which one decided (`MailKeepReason`), the rule first on a tie, then the reserve. The reserve is a workspace-wide quantity but is applied to each source in full, as specified; with several holders more than the reserve stays behind in total. The destination's own reserve and restock target are not considered: it sends nothing.
- **Names.** The mail plan carries names for routed items the observed item catalog may lack: the names players entered on restock targets, and in a demo workspace the synthetic catalog's names. The observed item catalog wins when it has the item.
- **Cap.** A workspace holds at most 500 rules. Adding one more is refused. The count is read unguarded, so two simultaneous additions can exceed the cap by one.
- **Demo.** The Workshop demo workspace defines one rule (cloth to the tailor). The demo records no binding, so its lines are all "binding unknown".
- **Addon mail cache.** The [contract](../integrations/addon-mail-v1.md) is unchanged: same fields, same three statuses. The exported quantity now follows the plan cap and the larger keep amount. The cache has no field for the keep reason or the plan need; adding one is a follow-up that needs a schema decision and addon changes. The export's item names still come from the observed item catalog only.

### Open-step reagent need: blocked

`PlanSaved` and `PlanRecomputed` persist a `PlanSnapshot` with `Reagents` summed by item ID across all crafts. A `CraftStep` records the recipe ID, craft count and catalog source, but not the inputs for that recipe. Ticks identify a revision and an index (purchases, transfers, then crafts). Purchase and transfer rows describe how stock is sourced, not which craft consumes it. If two craft steps use the same item, the total does not say how much to subtract when either step is ticked. The saved synthetic catalog version is a label, not the recipe definitions; looking up the current catalog would not recover the inputs of a historical or observed recipe revision.

To share exact remaining need between mail routing and Sell protection, new save and recompute events must carry the item IDs and quantities consumed by each saved craft step, captured from the recipe actually used at planning time. `PlanNeeds` can then sum the inputs of unticked craft steps; ticking a purchase or transfer does not consume reagents. Existing snapshots lack that attribution and cannot in general be backfilled from their plan events alone. Until the event payload changes, both consumers retain the conservative full-snapshot fallback for partly ticked plans; archived plans remain excluded.
