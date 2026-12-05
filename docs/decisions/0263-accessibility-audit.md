# ADR 0263: Accessibility audit (B-214)

**Status:** Accepted

## Context

B-214 asks for an audit of keyboard use, screen readers, contrast and motion (spec §15.5). An earlier pass is recorded in [accessibility notes](../design/accessibility.md) and STATUS. This pass re-reads every screen (`ForeverAtlas/**/*.tsx`) statically, checking: icon-only buttons, clickable non-button elements, input labels, table names and headers, colour-only status, dialog and drawer naming and focus handling, skip link, live regions and toasts, reduced motion and heading order. It reuses the existing display preferences (reduced motion, high contrast, text scale, chip icons; ADR 0250) and adds no preference.

## Decision: fixed in this pass

- Keyboard (clickable rows): character directory table rows and stacked cards, and Market screener rows, now open with Space as well as Enter. They act only when the row itself has focus, so Enter or Space on a control inside the row no longer navigates too. Space no longer scrolls the page.
- Dialog naming: the Players met confirmation dialog is labelled by its title (`aria-labelledby`).
- Drawer naming: the compact-shell navigation drawer carries an accessible name, reusing the existing "Primary navigation" string. No new strings, so nb and en stay in parity.

## Found already compliant (no change)

- Icon-only buttons: every `IconButton` has a name (the glossary "?" hint also sets `aria-haspopup`, `aria-expanded`, `aria-controls`).
- Inputs: every text field, select, autocomplete, switch and checkbox has a label or `aria-label`; bulk-select checkboxes name their row.
- Tables: all tables are named and have header cells; `CardTable` forwards the name and copies header text to cells.
- Colour only: status chips carry text labels; charts use `ChartAlternative` (summary and table view).
- Focus: MUI `Dialog`, `Drawer` and `Popover` trap and return focus; the command palette and shortcut map are titled dialogs.
- Skip link to `#main-content`, landmarks, `aria-current` on navigation, `role=status` and `role=alert` in `QueryState`, MUI `Snackbar` toasts (alert role) for undo.
- Motion: the theme drops transitions and ripples with the reduced-motion preference and `atlas.css` honours `prefers-reduced-motion`; no screen defines its own animation.
- Contrast: tokens were computed against all surfaces in the earlier pass and pass AA; unchanged.

## Remaining

- Clickable rows are still `tr` and `li` elements with `tabIndex=0` and no role; a real link in the name cell would give screen readers a proper "link" cue.
- The Gear acquisition drawer and the Advisor evidence drawer name their content with `role=dialog` or a paper label but were not checked for focus return on close.
- Heading order was only sampled (36 screens declare an `h1`); no automated check exists.
- Nothing was run: no browser, screen reader, axe or Playwright pass (B-027). Contrast and the 400% zoom checklist in the accessibility notes still need a manual run.

## Consequences

No events, commands or data change. The edits are small and behaviour-preserving; they are not compiled or tested here.
