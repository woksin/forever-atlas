# Accessibility audit (B-214, MASTER_SPEC §15.5)

Static code audit only; no browser, screen-reader or automated (axe) run was performed. Verify with Playwright + axe and a manual pass before release.

## Checklist

- [ ] Keyboard: every action reachable and operable; no traps; palette/drawers return focus.
- [ ] Screen reader: landmarks, names, live regions for async state.
- [ ] Contrast: text ≥ 4.5:1, UI/focus ≥ 3:1 (WCAG 2.1 AA).
- [ ] Motion: `prefers-reduced-motion` and the workspace preference both honoured.
- [ ] Status never conveyed by colour alone.
- [ ] Forms labelled, tables named with header cells, dialogs titled.

## Shell and design components

Already in place (verified by reading): skip link to `#main-content` (`main` is focusable); `header`, `nav aria-label=Primary`, `main` landmarks; `NavLink` sets `aria-current="page"` on the active item; global `:focus-visible` outline plus MUI `Mui-focusVisible` override (3px in high contrast); theme `reduceMotion` removes transitions/ripples; labelled icon buttons (menu, theme toggle, search); `CompletenessChip` shows a text label (Complete/Partial/Unknown); command palette is a titled dialog with focus return; text scale/high-contrast/reduced-motion settings.

Fixed in this change:
- `QueryState`: loading is wrapped in `role=status` (polite live region); empty message is `role=status`. Errors already used MUI `Alert` (`role=alert`).
- `atlas.css`: added a `@media (prefers-reduced-motion: reduce)` fallback so the OS preference applies before `data-motion` is set.
- Journalator evidence table now has an accessible name.
- Today evidence drawer is labelled by its title (`aria-labelledby`).

Contrast (computed against canvas/panel/elevated, standard palettes, dark and light): all text tokens (text, secondary, muted, primary, positive, negative, information) pass ≥ 4.5:1 on every surface; `onPrimary` on `primary` is 8.73 (dark) / 6.63 (light); focus colour (`information`) on panel is 7.18 / 6.60. No token values changed. `border` on panel is ~1.4:1: decorative separators only; form control borders use `muted` in the Cratis token mapping.

## Modules

| Module | Done / observed | Remaining |
| --- | --- | --- |
| Today | Tables named; fields labelled; drawer now titled | Confirm the drawer returns focus to the row; `GoalsPanel` filter table needs header scope check |
| Characters | Directory table named | Row click affordance needs keyboard check |
| Agenda | Resets table named | Week view not audited in depth |
| Economy | Only `VendorFloorEvidence` (plain text); no controls or charts | None found |
| Ledger | Tables named; record form announces success (`role=status`); reconcile/unlink/transfer buttons named with their row; errors `role=alert` | Account totals chips rely on signed text (fine); no chart exists |
| Workshop | Tables named; alerts/status regions already present; recipe row now Space-operable with `aria-current` | Recipe/Detail copy in `WorkshopPage` still hardcoded English ("Select a recipe…", "Makes …"); recipe row is a clickable `tr`, a real button/link in the name cell would be more robust |
| Professions | Matrix cells Space-operable with `aria-current`; character names are row headers; recipe/cooldown row buttons named; new labels in `professionsText` (en + nb) | Rest of the module copy is hardcoded English (no catalog existed); recipe/chip status text is present but untranslated |
| Forecasting | Chart `describedby` its price/band summary; index chart has the per-day table; icon button named; fields labelled | None found statically |
| Settings | Tables named, accessibility page exists | Addon table row actions not audited |
| Farming, Progression, Market | Not touched (parallel tracks) | Full audit: labels, table names, charts' text alternatives, dialogs |
| Content, Advisor | Not in scope | Icon-only `IconButton`s in `ProposeCorrectionForm`, `ProposeFactForm` need accessible-name check (`PriceBasketForm` remove button is named) |
