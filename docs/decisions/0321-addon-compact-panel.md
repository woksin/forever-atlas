# ADR 0321: Show cached Agenda and Shopping in a compact addon panel

**Status:** Implemented, unverified (B-523)

## Context

Players want to check upcoming chores and shopping needs while playing without opening the full Atlas window or switching to the companion. Existing exports already provide the evidence. The compact panel must not turn those exports into game actions or imply that cached plans are current.

## Decision

- Open or close the panel explicitly with `/fatlas panel`. Store its position and scale preference in `ForeverAtlasDB.settings.compactPanel`; do not persist visibility or change existing export schemas. Create and show the panel only outside combat lockdown. Hide it on `PLAYER_REGEN_DISABLED` and leave it closed on `PLAYER_REGEN_ENABLED`.
- Reuse the validated Agenda reader ([ADR 0204](0204-addon-agenda-cache-v2.md)). Sort upcoming non-stale dates across the exported alts and workspace by due time, showing the export age and per-row evidence age. An Agenda v1 export supplies the paired character's dates only. Expired exports show their age without their rows; a mismatched scope is not displayed.
- Show separate Shopping sections for Targets restock, Shopping purchases, Craft Queue and Route. Label exported quantities separately from current-character bags. Use the existing guarded `GetItemCount` reader for visible item rows only; do not include bank holdings, subtract stock from an already computed shortfall, or infer craft progress. An unavailable reading is unknown, not zero. Coalesce `BAG_UPDATE` events to at most one automatic refresh per 350 ms for visible item pages; update ages and expiration while the panel is open.
- The [vendor run export](0303-vendor-shopping-run.md) reuses Route v1, which only carries ordered, workspace-scoped map stops and labels. Show the installed route in order without trying to attribute shopping items to stops. Per-vendor items, quantities and bag counts require a separate export change. The compact panel does not add waypoints, buy, craft, or write progress back.

## Verification and limits

No demo data is added. The panel uses only installed caches and supported client readings. Lua syntax and ZIP packaging, layout and SavedVariables restoration, bag API behavior and refresh timing, and combat hide/block behavior in a live Forever client are unverified.
