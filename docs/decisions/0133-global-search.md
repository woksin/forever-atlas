# 0133. Global search within one workspace

## Status

Accepted. Not yet built or tested (see STATUS).

## Context

The command palette (B-110) matched pages and character names in the browser. B-113 extends it to items, recipes,
goals, quests, reputation, content timeline entries and watchlist items. A search must never show data of another
workspace.

## Decision

- **One server-side query, not a browser fan-out.** `WorkspaceSearch.SearchWorkspace(workspaceId, term)` in
  `ForeverAtlas/Workspaces/Search/Finding` computes the answer on read from existing read models. A fan-out would
  subscribe the palette to seven or more live queries and ship whole inventories, recipe books and the timeline to the
  browser on every open, and each caller would have to repeat the workspace filter. One query puts the boundary and
  the bounds in one place.
- **No new events and no stored index.** Chronicle read-model filters run in the client and there is no paging
  (framework fact F10), so the query reads the workspace's models once and matches in memory.
- **Workspace boundary on the server.** The workspace must exist. Workspace-scoped models (`CharacterDetail`,
  `ItemInfo`, `KnownRecipeObservation`, `GoldGoalBook`, `WatchlistEntry`) are filtered by workspace. Per-character
  models without a workspace column (`QuestJournal`, `ReputationState`) are kept only for characters of that workspace.
  The content timeline and the fixture catalogs are shared reference data and belong to no workspace.
- **Bounds.** Term trimmed, at least 2 and at most 64 characters; case-insensitive contains on the name, prefix
  matches first; at most 8 hits per category with the total reported; at most 5 character names per hit with the count
  reported. A term of digits also matches that item ID.
- **Pages and characters stay in the browser.** Page labels are localized there, and the palette already holds the
  workspace-scoped live character directory, so both work for a blank query and without a round trip. The server query
  does not return characters, to avoid two sources for one category.
- **Names are never invented.** An item uses its observed name, else the synthetic catalog name (marked as sample),
  else `Item #<id>`. Quest names come from the addon's active-quest export or the fixture catalog. Faction names come
  from the client's reputation rows or the fixture catalog. Collection goals and reputation goals carry only IDs and
  are not searched by a name of their own.
- **Sample labelling.** A hit is a sample when the workspace is a demo workspace or the name comes from a fixture
  catalog or a fixture timeline fact. The palette shows the same "Sample data" chip as Ledger and Farming.
- **Results link to existing routes.** No new detail pages. `Context` (profession, zone, market scope) is data as
  stored and is not translated; all other text is in the `layoutText` catalog (English, opt-in nb).

## Consequences

- Each search reads the workspace's character details and several whole read models. That is acceptable for a local,
  single-player data set; the palette waits 250 ms after typing before it asks.
- Fixture catalog quests, recipes and factions appear in every workspace, as they already do on the Progression and
  Professions screens, always labelled as sample data.
- A result opens the screen, not the row: Inventory, Professions, Ledger and Progression do not yet take a
  selection from the address.
- The query takes any workspace ID, like every other workspace query. The application has no per-user authorization;
  the boundary here is that one answer never mixes workspaces.
