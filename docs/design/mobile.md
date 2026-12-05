# Mobile and small-screen views (B-217)

Target width 390px (MASTER_SPEC §15.5). Approach: MUI breakpoints (`xs` < 600, `sm`, `md` = 900) and `useMediaQuery(theme.breakpoints.down(...))`; no per-device code, no new copy (existing catalog keys only).

## Done
- **Shell** (`Layout/`): navigation is a temporary drawer with a menu button below `md` (already present; drawer capped at 85vw); topbar is 56px below `md` with tighter gaps/padding; main content padding reduced below `md`; command palette dialog is full-screen below `sm`.
- **Today**: metric cards shrink padding; empty-state actions go full width on `xs`.
- **Agenda**: rows put the state chip, then the full-width description, then actions (wrapping); panel padding reduced.
- **Characters**: below `sm` the directory renders stacked cards (name, level/class/faction, region, last observed, bank/stale chips) instead of the 8-column table; whole card is the navigation target.

## Pattern for remaining modules
Below `sm` render stacked cards for tables that are read-oriented; otherwise wrap tables in `TableContainer` with horizontal scroll and a sticky first column; hide secondary columns; keep primary actions reachable (wrap, don't clip).

## Remaining (not yet adapted)
Agenda forms (timer/reminder/instances/world buffs/resets), Week view, Character hub sections and detail, Ledger, Economy, Market, Workshop, Goals, Professions, Progression, Collections, Inventory, Recap, Settings, Onboarding. Layout was not verified in a browser (no builds/runs this round).
