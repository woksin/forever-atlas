# Layout

App shell: `AppShell` (layout route) composes `Sidebar` and `Topbar` around the routed `<Outlet />`.

- `navigation.ts` is the single source for sidebar routes, labels, groups, icons, milestones and page shortcut letters. `App.tsx` builds the planned routes from it.
- A page with a `parent` is left out of the sidebar and reached from that parent instead: the group pages through the section bar in `Groups/Navigation`, and Storage through a link on Inventory. The palette still lists it.
- The top bar hosts the [command palette](Search/README.md), which owns the search and [shortcut map](Shortcuts/README.md) dialogs.
- State ownership: the drawer's open state lives in `AppShell`; the colour mode lives in `Design/AtlasThemeProvider`.
- Extension points: `AppShell` takes `workspaceSelector`, `workspaceContext` and `demoBadge` slots, bound by the Workspaces slice.
- `PlannedPage` is the honest placeholder for screens on the roadmap; it shows no data.
