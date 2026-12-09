# ADR 0260: Narrow-screen shell

**Status:** Accepted

## Context

B-346 asks for a phone-friendly shell so timers and the shopping list can be checked beside the game. Partial work from B-217 already exists: a bottom tab bar (`Layout/BottomNavigation.tsx`, Today, Agenda, Inventory, Market, More), a drawer for the rest of the navigation, and `CardTable` (`Design/CardTable.tsx`).

## Decision

- The breakpoint is MUI `sm` (about 600 px; the brief's ~640 px is met by the existing theme breakpoint, not a new one). From `sm` up the layout is unchanged.
- Below `sm` the tab bar is shown and More opens the existing sidebar drawer. No new strings, so nb and en stay in parity.
- Wide data tables use the shared `CardTable`, which collapses body rows to labelled cards. The main Market (screener, positions, my auctions, relist worklist) and Inventory (restock, mail plan, in transit) tables now use it instead of horizontal scroll. Other tables keep `scrollTableSx` until converted. Rows with spanning cells are left as they are.
- `StickyPrimaryAction` pins a screen's primary action above the tab bar below `sm`. It is applied to the Agenda reminder form; other screens adopt it by wrapping their primary button.
- Focus styles come from the global `:focus-visible` rule, nothing animates (reduced motion needs no extra rule), and keyboard navigation is untouched.

## Consequences

No events, commands or data change. The layout is not verified in a browser; a manual browser check at 390 px should check the converted tables and the sticky action against the tab bar.
