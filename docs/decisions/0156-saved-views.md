# 0156 — Store saved views in the browser

## Status

Accepted for B-336. Not built, tested, or run on this track.

## Context

Players want one-click access to a workspace-specific filter set, for example a character's Progression gear view. These are navigation preferences, not workspace observations or game state.

## Decision

Use a versioned `localStorage` key per workspace. **Save current view** stores the user-entered name, supported page, and allowlisted URL filters. Every saved view is pinned in the sidebar and searchable by name in the command palette. Rename changes only the name; delete requires confirmation.

| Page | Saved query parameters |
|---|---|
| Today | `character`, `kind`, `eligibility`, `frontier`, `market` |
| Agenda | `character` |
| Inventory | `character`, `tab` |
| Progression | `character`, `tab` |

On restore, validate those parameters again and add the active workspace ID rather than trusting stored scope. Check any character against the live workspace directory; a missing or unverified character leaves the view listed but unavailable. Today also accepts an unambiguous legacy character name. Today continues to use its existing market selection rules if the saved market no longer has data. Inventory writes the active tab to the URL so the link can restore it even when the page is already mounted. The evidence drawer, selected inventory item and controls without URL filters are not captured.

## Consequences

Saved views do not sync to other browsers or devices and are not part of workspace export/import. Clearing this site's browser data removes them. No server writes, events or fixtures are needed.
