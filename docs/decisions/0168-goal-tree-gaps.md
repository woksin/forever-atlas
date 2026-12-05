# 0168 — Goal tree checklists, Agenda deadlines and item names

**Status:** Accepted. Extends [ADR 0143](0143-goal-tree.md) and [ADR 0164](0164-edit-goal-details.md), following [ADR 0160](0160-character-identity-links-and-archive.md) for retired characters.

## Decision

- Include dated account goals in Agenda as read-only deadline entries, in addition to the existing Week view. Group them by the authored deadline even when progress is unknown. A character filter matches any active owner. A goal with no assigned owner remains workspace-wide; a deadline with only retired owners is omitted from Agenda, Week and deadline alerts. Owner IDs on the authored goal are retained; restoring or unlinking an owner restores their eligibility without reassigning goals.
- Add `SubGoals` (7) as an explicit `GoalTarget.Measure` on define and edit. The existing events record the selected measure. Old definitions and edits replay without change; ordinary goal breakdowns never become checklists implicitly. An open checklist reaches when at least one direct sub-goal exists and each is reached or manually marked done, including nested checklists. The player can still mark the parent done. Moving, archiving or reopening children can change the derived result; a checklist without children is open unless marked done. Dependencies still control readiness to work, not completion. Checklist reach is not an observation and does not write an observed milestone.
- Resolve item names from the selected workspace's retained item catalog. Match those names when filtering item goals (keeping the ancestor path) and selecting an item on define/edit. Store only the item ID, and keep manual ID entry for uncatalogued items.

## Consequences

No new event types, streams or read models. Existing account-goal export carries the checklist target, child links and authored completion marks. Import restores those facts via the usual goal definition, link and mark events and recalculates progress; it does not persist a derived completion. Archiving removes a subtree as before; `WorkspaceDeleted` clears the entire goal tree, so no separate checklist state or deadline entry needs deletion. The addon v1 contract is unchanged: unfinished checklists export as manual rows without an observed target, and completed goals remain excluded.

An automatic roll-up for every parent would change the meaning of existing observed and manual goals and could complete a partial breakdown. Storing a separate derived completion event would turn a reversible read result into history and duplicate the information in the tree.
