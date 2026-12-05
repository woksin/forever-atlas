# 0222 — Player-owned event prep windows

Status: Implemented, unverified (B-435).

## Decision

- A real workspace can save up to 100 windows, each with a title, short place note, absolute start/end instants, a lead of 0–720 whole hours, up to 50 distinct wanted item IDs, and an optional player note. Neither a recurrence rule nor a shipped schedule is implied. A copied B-428 sighting starts at the minute it was **seen active**, not its true start, and ends at the **reported** end. The app labels this provenance as unverified. The command verifies it against a held sighting (or this window's existing copy). Editing copied dates switches to player-entered dates; the saved window does not move as new sightings arrive.
- Agenda and Today show upcoming and active windows until the end. Agenda keeps ended windows in a separate editing/removal control. The reminder is derived on read from start minus lead; after it falls due it can be delivered once per due instant by the existing opt-in Agenda browser notification policy. There is no clock-driven append or push while the app is closed. The window has no effect on timers, verified content, or forecasts. “Prices may rise” is not supplied; such text can only be the player’s labelled note.
- Wanted item IDs are selections, not mutations to Wanted. Existing selections can be kept if Wanted changes; live rows report removed entries, missing active owners or observed holdings. The selected non-fixture market is labelled and matched to an open wanted owner before using price observations. The range is the lowest and highest observed minimum unit ask in the existing seven-day series ending at the latest observation (not necessarily today); each endpoint keeps its own age. An equal range shows one price, and a missing ask remains unknown. No estimate of the cost to fill a quantity is implied. Copy and print reuse the card's evidence labels and ages.
- `PrepWindowCreated`, `PrepWindowEdited`, and `PrepWindowRemoved` fold into a workspace-keyed reducer. `WorkspaceDeleted` clears the live book. Portable workspace JSON includes only saved windows and their copied provenance; restore validates the section and merge adds new IDs only under a protected read. A differing live window is not overwritten. Chronicle/SQLite offline backups include the full state without any separate backup format. No addon payload or MCP catalog changes.

## Verification outstanding

Generated Arc proxies, build/specs and browser verification remain pending. Verify date entry and calendar precision, owner and market changes, empty/stale prices, notification delivery, and export/restore/merge in the app.
