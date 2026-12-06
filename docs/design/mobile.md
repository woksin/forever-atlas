# Mobile and small-screen views (B-217)

Target width 390px (MASTER_SPEC §15.5). Approach: MUI breakpoints (`xs` < 600, `sm`, `md` = 900) and `useMediaQuery(theme.breakpoints.down(...))`; no per-device code, no new copy (existing catalog keys only).

## Done
- **Shell** (`Layout/`): navigation is a temporary drawer with a menu button below `md` (already present; drawer capped at 85vw); topbar is 56px below `md` with tighter gaps/padding; main content padding reduced below `md`; command palette dialog is full-screen below `sm`.
- **Today**: metric cards shrink padding; empty-state actions go full width on `xs`.
- **Agenda**: rows put the state chip, then the full-width description, then actions (wrapping); panel padding reduced.
- **Characters**: below `sm` the directory renders stacked cards (name, level/class/faction, region, last observed, bank/stale chips) instead of the 8-column table; whole card is the navigation target.

## Pattern for remaining modules
Below `sm` render stacked cards for tables that are read-oriented; otherwise wrap tables in `TableContainer` with horizontal scroll and a sticky first column; hide secondary columns; keep primary actions reachable (wrap, don't clip).

## Round 2 (structural, unverified in a browser)
Shared helpers in `Design/responsive.ts`: `panelPadding` (1.5 below `sm`), `scrollTableSx` (min width below `sm` plus sticky first column; tables sit in a horizontally scrolling `TableContainer`), `stackedFormSx` (text fields/buttons full width on `xs`).
- **Agenda**: timer/reminder forms, instance tracker, world buffs, regional resets (scroll + sticky first column), Week view (form fields stack, rows wrap).
- **Characters**: hub sections and detail cards (tighter padding, full-width cards on `xs`), journey panel, character filter select full width on `xs`.
- **Ledger**: all tables scroll with sticky first column, panels and record form stack on `xs`.
- **Economy**: only an evidence caption lives in this module; nothing to adapt.
- **Workshop, Professions, Goals, Progression, Collections, Recap, Onboarding**: tables scroll with sticky first column, panel padding, forms/filters stack on `xs`; Progression hub grid no longer forces 320px columns; welcome source select full width on `xs`.
- Tabs on Progression already scroll. The archive confirmation dialog comes from `@cratis/arc.react` and was not changed.

## Remaining (not yet adapted)
Tables were not converted to stacked cards (horizontal scroll used); Progression raid-prep, gear and reputation tabs and the Goals opportunity planner were only given padding/form fixes. Layout was not verified in a browser. [B-027's Playwright suite](../../e2e/README.md) adds page-overflow and primary-action keyboard checks on the core routes at 390 px; it has not been run and does not cover every tab or dialog.

## Round 3 (structural, unverified in a browser)
Same helpers (`panelPadding`, `scrollTableSx`, `stackedFormSx`):
- **Market**: screener, positions, trade performance, sources, depth, deals, own auction, sell advice and scenario tables scroll; market selectors, filter rows and trade, alert, source, import, deal and sell settings forms stack on `xs`.
- **Inventory**: holdings, totals, sources, currencies, restock, mail plan/rules and in-transit tables scroll with a sticky first column; filters, reserve editor, mail-rule fields and transfer planner stack on `xs`.
- **Settings**: coverage matrix, third-party sources and add-on tables scroll; sections and accessibility form fields stack on `xs`.
- **Farming**: route ranking, gather ranking, session list and session detail tables scroll; panels, drop target and log/active session rows tighten and stack.
- **Content**: timeline table scrolls, filters and facts/corrections/announcement forms stack, impact cards tighten.
- **Progression**: already adapted (round 2); only accessibility changes this round.
- **Notifications, Diagnostics, Workspaces**: filter fields, delivery settings, bundle buttons and workspace deletion stack on `xs`; preview blocks wrap.
No dialogs exist in these modules (confirmations come from `@cratis/arc.react`, not changed).

## Round 4 (ADR 0290, unverified in a browser)
`CardTable` now also hides empty cells in card mode; `stackedRowsSx` (Design/responsive.ts) stacks rows of header-less tables. Converted: Agenda lockout matrix and raid attendance, Workshop plan steps/transfers/shopping list, Progression raid-prep checklist, raid journal and gear table. Reputation controls fill the width with 44 px buttons. Remaining `scrollTableSx` tables keep horizontal scroll.
