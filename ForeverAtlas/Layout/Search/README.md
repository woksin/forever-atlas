# Command palette and workspace search

Open **Search** in the top bar or press Ctrl+K / Cmd+K (or `/` with character-key shortcuts enabled) when not typing in a field or using a dialog. Use the arrow keys (or Home / End) to move through results, Enter to open the highlighted result, and Escape to close. The dialog focuses the search field and returns focus on close. Expand **Keyboard shortcuts** below the results to see the [shortcut map](../Shortcuts/README.md).

Results are grouped by category. These categories are matched in the browser and are available at once, also for a blank query:

- **Actions**: add a reminder or gold goal, log a completed farm session, record a ledger entry, switch the character filter, or copy a recap. Enter opens the form or controls in the palette dialog; it does not save or copy anything. Forms can prefill a character from the current filter or character detail page. Unavailable actions are shown with a reason and cannot be activated.
- **Saved views**: named filters pinned in navigation for this workspace, stored in this browser. Unavailable character views are listed with a reason and cannot be opened.
- **Pages**: labels and paths of shipped screens in `navigation.ts`, including those not in the sidebar, plus Welcome. Once something is typed, the views inside Inventory, Progression, Goals, Market and Professions are listed too, with the page as the second line (`searchableViews.ts`). From three characters, other common words also work, such as `gdkp` for Group splits (`searchWords.ts`, English and Norwegian).
- **Characters**: names from the selected workspace's live `CharactersInWorkspace` directory. A result opens the character's detail page.

From two typed characters the palette also asks the server, once per pause in typing, through `SearchWorkspace` (`ForeverAtlas/Workspaces/Search/Finding`, [ADR 0133](../../../docs/decisions/0133-global-search.md)):

| Category | What is matched | Opens |
|---|---|---|
| Items | Names in the observed item catalog and of held items, or an exact item ID. Shows which characters hold it and the observed quantity. | Inventory, or the market item page when no character holds it |
| Recipes | Recipes a character is recorded as knowing, with who knows them, and the synthetic fixture catalog's recipes | Professions |
| Goals | Gold goal names | Ledger |
| Quests | Quest names the addon exported for active quests, and the fixture catalog's quests | Progression → Quests |
| Reputation | Faction names as the client showed them, and the fixture catalog's factions | Progression → Reputation |
| Content timeline | The assertion text of timeline facts that are not rejected | Content |
| Watchlist | Names of watched items, with the market scope | The market item page in that market scope |

Matching is case-insensitive "contains" on the name. Names that start with the term come first. Each category shows at most 8 results and says how many matched. The term is cut to 64 characters.

The search covers the selected workspace only. The server filters every workspace-scoped read by the workspace and reads per-character data only for that workspace's characters; an unknown or deleted workspace returns nothing. The content timeline and the fixture catalogs are shared reference data and are the same for every workspace.

A result carries a **Sample data** chip when the workspace is a demo workspace or the name comes from a fixture catalog (every catalog quest, catalog recipe and catalog faction today). Navigation carries the selected workspace in `?workspace=`, without copying filters from the previous page. Saved views restore their own validated filters.

Not searched: collection goals and reputation goals by their own name (they carry only IDs), gear, raid plans, alerts, ledger entries, and other workspaces. Search hits that navigate open the screen that shows the entity; they do not yet select or filter it there.
