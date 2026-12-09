# ADR 0290: Mobile cards and goal step links

**Status:** Accepted (B-217, B-346). Implemented, unverified: no build, test or browser run on this track.

## Context

`CardTable` (ADR 0260) already collapses header-labelled tables to cards below `sm`. Today, the Market screener and Inventory already used it; Agenda lockouts, the Workshop shopping list and the Progression raid-prep, gear and reputation tabs still scrolled sideways or were only re-padded. Goal steps already linked to exact rows (B-359); `docs/STATUS.md` was stale on that. A reputation import refreshed the goal overview only on a character change or the five-minute tick.

## Decisions

- **One shared pattern, extended.** `Design/CardTable.tsx` stays the only table-to-card component. `cardTableSx` now hides empty cells in card mode, so spacer cells (gear candidate rows) leave no blank lines. New `stackedRowsSx` (Design/responsive.ts) is for tables with no header row: each row becomes a block and cells stack full width, left aligned, with 44 px buttons. Desktop (`sm` and up) is unchanged; semantics, focus and theme tokens are untouched, and no text changed.
- **Applied to:** Agenda lockout matrix and raid attendance, Workshop production plan steps, transfers and shopping list, Progression raid-prep checklist (`stackedRowsSx`), raid journal and gear table (`CardTable`). Reputation was already stacked cards; its header wraps and the goal controls get a full-width select and 44 px buttons on `xs`. The lockout matrix keeps its sticky first column from `sm` up only.
- **Goal step links:** row links already exist for every step kind, so no new link scheme. Added a per-goal "Open the shopping list" link (`shoppingListLink` in `goalTreeModel.ts`), shown only when a shopping-need or production-plan step already carries the plan and revision. It opens the saved plan; nothing is computed per goal. New key `step.shoppingList` in English and Norwegian Bokmål.
- **Goal refresh:** `GoalTreeInWorkspace` now also observes `ReputationState` (no workspace on it, so unfiltered; `Load` narrows to the workspace's characters). Any reputation change, including a goal set or close, re-evaluates. This costs an occasional extra evaluation and avoids a new event or filter field.
- **No new Chronicle events.**

## Consequences

A manual browser check at 390 px should check the converted tables, especially the lockout matrix header labels (character name plus roles are copied as labels) and the gear card rows. Not covered: other `scrollTableSx` tables keep horizontal scroll.
