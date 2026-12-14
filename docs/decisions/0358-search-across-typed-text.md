# ADR 0358: Search across typed text on this device

**Status:** Accepted and delivered (B-570; local build, lint and focused specs passed).

## Context

Search scopes (ADR 0320) find catalog and workspace entities by name. Authored text needs a separate opt-in so it does not become evidence for an Advisor or MCP request.

## Decision

- `note:` and `notat:` search the selected workspace from the command palette. The server accepts the scope only from a same-origin owner browser on direct loopback and does not cache the answer. The palette does not put note queries or results in search history, recents or pins.
- Search journal text, gold and account goal names, active reminder titles, encounter prep notes, place notes and wanted-item notes. Saved-view names are matched from the browser's existing workspace views, not by the server. Group results by kind and open the owning screen. For non-private notes show up to 80 characters around a body match and the owner and date when known. Wanted and encounter dates use retained edit history; saved views and encounters have no character or goal owner, and saved views have no note date.
- Journal notes, setup vault entries and browser-only saved views show titles only in this scope. For an untitled journal note use its activity if set, otherwise a generic title. The vault matches its name, addon, tags and notes; opaque import strings and profile names are not searched (ADR 0340). Skip completed reminders, catalog-named collection, reputation and gear goals (no player-authored title), and other free-text fields outside the listed sources.
- Keep existing browser search scopes unchanged. Advisor and MCP continue to receive legacy hits but no longer match encounter prep bodies: the boss, instance and build still match. The note result path does not feed any provider, MCP response or support bundle. No new index, event or export format is needed.
