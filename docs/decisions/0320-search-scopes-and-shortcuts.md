# 0320. Workspace search scopes and device-local shortcuts

Status: accepted (B-516). Implemented, unverified.

## Context

The search button and the keyboard command palette open the same workspace search. Large workspaces need a way to narrow it by entity type and return to the entities the player uses without logging their searches on the server.

## Decision

- Recognize `item:` / `gjenstand:`, `char:` (`character:`) / `karakter:`, `goal:` / `mål:`, and `place:` / `sted:` in either language, regardless of case. Unrecognized prefixes remain literal search text. Scoped results exclude pages, actions, saved views and other categories.
- Character search uses the selected workspace's existing live directory. The existing `SearchWorkspace` read accepts `item`, `goal` or `place` as an optional scope; its legacy unscoped groups (including the MCP search) are unchanged. Scoped goal results include gold and account goals; scoped place results match the zone or text of player-authored place notes. There are no inferred map locations. Server responses carry workspace and scope so a late response cannot enter another workspace's palette or history.
- Empty search shows pins, recent searches and recently opened entities. Record a search when the player opens a result, runs a palette action, or presses Enter without a result; don't record unfinished typing. Pin management works with the same keyboard and pointer result list, and item results still open the item evidence card outside pin mode.
- Store up to eight entries in each list in browser storage, keyed by workspace. Only save the entered term or a bounded entity key, display label and sample marker; omit result details, related characters and place-note bodies. Rebuild destinations from recognized entity keys rather than storing URLs. Clear history without clearing pins; remove pins in Manage pins. Storage is not synchronized, included in backups, or written to events.

## Consequences

Shortcuts are conveniences, not live evidence: cached labels may lag edits and shortcuts may outlive their entity until removed or cleared. Opening uses existing owning screens; place notes link to the specific row, while goal links use the existing Goals/Ledger screens without a selected-row view. Build, generated proxy, keyboard behavior and workspace switching in the browser are unverified.
