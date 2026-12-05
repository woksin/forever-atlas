# Accessibility audit (B-214, MASTER_SPEC §15.5)

The audit was static. [B-027's Playwright suite](../../e2e/README.md) adds keyboard and axe checks for the core routes in both themes and at three widths; it has not been run. Manual screen-reader, reduced-motion and zoom checks remain before release.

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
| Settings | Tables named, accessibility page exists; sections are landmarks labelled by their heading; coverage and addon tables have row headers (character / add-on / source) | Addon table has no row actions; import panels (Accounts/Market) not re-audited |
| Farming | Tables named, first column is a row header; route, gather, session loot/cash/list tables scroll; existing status regions and labelled buttons kept | No charts exist; add/remove buttons in loot lines already carry item names |
| Progression | Body rows now have row headers (name/level/slot); tables, progress bars and status regions were already named | Chart/graph alternatives: none present; dialogs not audited |
| Inventory | Clickable holdings/totals rows replaced with a real toggle button (`aria-pressed`) in the item cell; first column is a row header | Item quality colour is paired with item name text (not sole indicator); not browser-verified |
| Notifications | Alert history list named; acknowledge success announced via `role=status`; existing alerts and fieldset legends kept | Browser permission flow not exercised |
| Diagnostics | Loading and info messages are `role=status`; preview `pre` blocks are focusable named regions | None found statically |
| Workspaces | Selector has an accessible name; deletion uses labelled field and alert/success alerts | None found statically |
| Market | Tables named, with row headers on the first column (screener, positions, sources, depth, deals, own auctions, sell advice, scenario outcomes); filter groups labelled; keep-list chips use visible text labels | Not re-audited in a browser or with a screen reader; clickable screener rows remain keyboard-activated rows; import panels' file pickers not re-audited |
| Content | Timeline rows no longer clickable `tr`s: the assertion is a real button; impact edge table has row headers; success messages `role=status`; evidence/subject remove icon buttons already named | Remove buttons share one name per row (no row number in catalog); Advisor not in scope |
| Advisor | Not in scope | Not audited |

## Charts and sparklines: text alternatives and zoom (B-455)

Every chart (market price history, forecast band, inflation index) is wrapped in the shared `Design/ChartAlternative`. It gives the chart a group label, an always visible text summary (latest value and age, range, direction in words; "no data" or "too few points" instead of a trend when history is thin) and a keyboard-reachable "Show as table" toggle that lists the points drawn. Gaps are shown as "not published" or "nothing listed", never as zero. A new chart must use the same component and `summarizeSeries`; no chart may be added as a bare SVG.

### Manual 400% zoom and 320 px reflow checklist

Run on each change to a page that holds a chart, and on Progression → Shared quests. Use a 1280 px wide window at 400% browser zoom (equivalent to 320 CSS px), in light and dark themes and in English and Norwegian Bokmål.

1. The page scrolls in one direction only (vertical). No horizontal page scrollbar.
2. No label, figure, button or select is cut off or overlaps another; selects fill the width.
3. Tables stack as cards (`CardTable`); every cell keeps its column label.
4. Tab to each chart: the range buttons and "Show as table" are reachable, show a focus ring and operate with Enter/Space. The table container is focusable and scrolls with the arrow keys.
5. A screen reader reads the chart group label and summary; the table has column headers.
6. With a chart that has gaps, the summary and table state the gap instead of a trend through it.
7. Record the date, browser and result in the pull request. This manual checklist is not covered by the B-027 smoke suite.
