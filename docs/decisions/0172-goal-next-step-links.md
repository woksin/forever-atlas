# ADR 0172: Goal steps point to existing rows

**Status:** Accepted

B-359 replaces the screen-level pointers in [ADR 0143](0143-goal-tree.md). A goal still has no steps while it is complete, has an open child, or waits on a dependency. An eligible goal without matching evidence shows “No known step.”

- An item goal with a known gap can point to a ready mail row from outside the goal's owner scope into it (with known bag space), or to a positive restock shortfall in scope. Moving items within the scope cannot increase the total.
- An unfinished Workshop plan in scope can supply its first open shopping, transfer or craft checklist row if the plan produces the goal item and still has to craft it. Otherwise, a known matching recipe with an eligible crafter can open Workshop without starting a plan. Synthetic recipe facts are not used for real workspaces.
- A recorded, completed farm session with matching loot or positive realized gold can identify a route for an item or gold goal, respectively. The link reports history, not a yield forecast. The current route catalog is synthetic, so these links are demo-only; real sessions without a non-fixture route row cannot supply them.

The inputs are read from the existing workspace queries; no suggestions are persisted. Archived, linked-away and out-of-workspace characters cannot contribute. Query parameters name the row and workspace. A checklist link includes the saved revision so it cannot select another step after recompute. All destinations remain manual, and the addon goals cache still contains only bounded text hints.
