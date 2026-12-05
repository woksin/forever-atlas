# ADR 0126: Route items to alts with workspace rules and a mail plan computed on read

**Status:** Accepted; not built, proxies not generated, replay and client behaviour not verified. Amended by [ADR 0128](0128-observed-item-binding.md): the addon can now record binding per bag and bank stack, so the statements below that nothing records binding, that every line is "binding unknown" and that the addon is unchanged describe the state before that change. A matched item is now one line per observed binding of its stacks.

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

The original decision did not change the addon. After [ADR 0128](0128-observed-item-binding.md) added optional binding evidence, a [scoped mail cache](../integrations/addon-mail-v1.md) lets the player download one source character's plan and install it with the guarded Connector. The off-by-default mailbox panel displays ready, bound and binding-unknown rows, can highlight a live bag slot and offers a copyable recipient for ready rows. It does not fill the mailbox, attach items, set COD, or send. No outgoing mail is observed; that remains a follow-up pending reliable pre-send evidence and success correlation.

## Consequences

Until a source records binding, the plan cannot tell a tradeable material from a soulbound one, so the player checks each line in game. The alternative, a player-entered "I checked, this item can be mailed" mark per item, was left out: it is a new kind of user-entered fact and needs its own decision.

A rule moves the whole observed quantity above the kept amount. A plan-reagent rule does not cap the quantity at what the plan needs, and it does not subtract what the destination already holds. Workspace item reserves are not applied, because mailing keeps the item in the workspace. A rule with a missing destination is skipped, so a lower-priority rule for the same item takes effect; the problem is shown on the rule.

Stale observations still produce lines, marked stale. The plan reads four live observations per workspace and evaluates every rule on each change; there is no cap on rules per workspace. The exported rules are not imported back yet. Item names in a demo workspace fall back to `Item #id`, because the plan carries ids only. Sharing the gear-set lookup makes `Inventory` depend on `Market.Selling.Advisor`.
